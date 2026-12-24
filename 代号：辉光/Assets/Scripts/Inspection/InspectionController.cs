using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class InspectionController : MonoBehaviour
{
    private enum InspectionState { Idle, OpeningDialogue, Inspecting, ResultDialogue, Leaving, Dead }

    [SerializeField] private AttackSettings attack = new AttackSettings();
    public bool IsDead => state == InspectionState.Dead;

    [SerializeField] private DocumentDesk documentDesk;
    [SerializeField] private VisitorView visitorView;
    [SerializeField] private Button approveButton;
    [SerializeField] private Button rejectButton;
    [SerializeField, Min(0.1f)] private float transitionSeconds = 0.4f;

    [SerializeField] private Button reportButton;
    [SerializeField] private MilkFrogBadgeView milkFrogBadge;
    private CollectibleKind pendingCollectible;
    private bool reportingEnabled;

    private DialogueTrigger conversations;
    private Action supervisorFinished;
    private DocumentRules dayRules;

    public void Configure(DocumentRules rules, DialogueTrigger trigger)
    {
        conversations = trigger;
        dayRules = rules;
        reportingEnabled = rules.enableReporting;
        visitorView.ConfigureMonitor(reportingEnabled, rules.inspectArms, rules.inspectCargo);
        if (reportButton != null) reportButton.interactable = false;
    }

    private InspectionState state;
    private VisitorData currentVisitor;
    private InspectionResult standardResult;

#if UNITY_EDITOR
    public bool QuickPlayHasScanned => visitorView.HasScannedVisitor;

    // 试玩工具只能在正式核验时读取当前答案，教学和离场时不沿用上一人的结果。
    public InspectionResult QuickPlayResult
    {
        get
        {
            if (!IsDecisionReady) return null;
            return standardResult;
        }
    }
#endif

    public bool HasVisitor => state != InspectionState.Idle;
    // 只有正式访客的处置阶段计时；督察练习即使能点按钮也不算执勤。
    public bool IsBadgePreviewBusy => milkFrogBadge != null && milkFrogBadge.IsBusy;
    public bool IsDecisionReady => state == InspectionState.Inspecting && supervisorFinished == null && !IsBadgePreviewBusy;
    // 不在开场、回应、离场、督察或攻击期间叠加玩家主动检视。
    public bool CanInspectBadge => supervisorFinished == null && !IsBadgePreviewBusy &&
        (state == InspectionState.Idle || state == InspectionState.Inspecting);
    public event Action<VisitorData, InspectionDecision, InspectionResult, bool> DecisionSubmitted;
    public event Action VisitorLeft;

    private void Awake()
    {
        if (reportButton != null) reportButton.onClick.AddListener(Report);
        approveButton.onClick.AddListener(Approve);
        rejectButton.onClick.AddListener(Reject);
        SetButtons(false);
    }

    private void OnDestroy()
    {
        if (reportButton != null) reportButton.onClick.RemoveListener(Report);
        approveButton.onClick.RemoveListener(Approve);
        rejectButton.onClick.RemoveListener(Reject);
    }

    public void PrepareWindow()
    {
        SetButtons(false);
        visitorView.HideVisitor();
        documentDesk.ShowDocument(null);
    }

    public void PlayTutorial(Action finished)
    {
        // 督察与普通访客共用按钮和离场流程，但不入队、不计分。
        supervisorFinished = finished;
        currentVisitor = conversations.Supervisor;
        state = InspectionState.OpeningDialogue;
        visitorView.ShowVisitor(currentVisitor);
        string group = "D1S";
        if (dayRules.inspectEntryPermits) group = "D2S";
        else PresentDocuments();
        conversations.PlayOpening(currentVisitor, group, true, PresentDocuments, EnableDecision, Leave);
    }

    public void PlayBriefing(string[] instructions, Action finished)
    {
        supervisorFinished = finished;
        currentVisitor = conversations.Supervisor;
        state = InspectionState.OpeningDialogue;
        visitorView.ConfigureMonitor(false);
        visitorView.ShowVisitor(currentVisitor);
        conversations.PlayBriefing(instructions, Leave);
    }

    // 抽查与教学共用督察的离场流程。全程不发证、不开放处置按钮、不占下一位访客的名额。
    public void PlayAudit(InspectionRecord record, bool isFinalAudit, Action finished)
    {
        if (state != InspectionState.Idle) throw new InvalidOperationException("当前访客尚未离场");
        supervisorFinished = finished;
        currentVisitor = conversations.Supervisor;
        state = InspectionState.ResultDialogue;
        SetButtons(false);
        // 已收班，显示督察的背影，但不能再把他当来客核验。重开时 Configure 会按当天规则恢复红外。
        visitorView.ConfigureMonitor(false);
        visitorView.ShowVisitor(currentVisitor);
        conversations.PlayAudit(record, isFinalAudit, Leave);
    }

    public bool BeginInspection(VisitorData visitor, DocumentRules rules)
    {
        if (state != InspectionState.Idle) return false;
        standardResult = InspectionEvaluator.Evaluate(visitor, rules);
        currentVisitor = visitor;
        pendingCollectible = CollectibleKind.None;
        state = InspectionState.OpeningDialogue;
        visitorView.ShowVisitor(visitor);
        bool hasDocuments = false;
        foreach (DocumentData document in visitor.GetPresentedDocuments(rules))
        {
            if (document == null) continue;
            hasDocuments = true;
            break;
        }
        string opening = visitor.storyGroup;
        if (string.IsNullOrEmpty(opening)) opening = "P";
        conversations.PlayOpening(visitor, opening, hasDocuments, PresentDocuments, EnableDecision, Leave, SuspendForToolDialogue);
        return true;
    }

    private void PresentDocuments()
    {
        if (currentVisitor.storyVisit != null)
            visitorView.ChangePose(currentVisitor.storyVisit.offeringPortrait);
        documentDesk.ShowDocuments(currentVisitor.GetPresentedDocuments(dayRules));
        // 洛恩第3天主对白第1句主动留下茶盒，与之后放行/拒绝/上报无关。
        if (supervisorFinished == null && currentVisitor.storyGroup == "Lo2" && milkFrogBadge != null)
            milkFrogBadge.Drop(CollectibleKind.LornTeaGift);
    }

    private void EnableDecision()
    {
        state = InspectionState.Inspecting;
        SetButtons(true);
    }

    private void SuspendForToolDialogue()
    {
        state = InspectionState.OpeningDialogue;
        SetButtons(false);
    }

    public void Approve() { SubmitDecision(InspectionDecision.Approve); }
    public void Reject() { SubmitDecision(InspectionDecision.Reject); }

    public void Report()
    {
        if (reportingEnabled) SubmitDecision(InspectionDecision.Report);
    }

    private void SubmitDecision(InspectionDecision decision)
    {
        if (state != InspectionState.Inspecting || IsBadgePreviewBusy) return;
        GameAudio.PlayDecision(decision);

        // 先锁定，再写记录。同一位访客离场前，任何额外点击都会被忽略。
        state = InspectionState.ResultDialogue;
        SetButtons(false);
        bool isPractice = supervisorFinished != null;
        // 误判仍要听完处置对白。等待期间沿用对话状态，不记账、不离场。
        StoryVisit visit = currentVisitor.storyVisit;
        if (!isPractice && visit != null && visit.AttacksImmediately(decision))
        {
            conversations.PlayAttackResponse(decision, BeginAttack);
            return;
        }

        InspectionReason reason = InspectionReason.None;
        string explanation = null;
        if (!isPractice)
        {
            reason = standardResult.firstReason;
            if (reason >= InspectionReason.MissingCargo) explanation = standardResult.reasons[0];
            DecisionSubmitted?.Invoke(currentVisitor, decision, standardResult, visitorView.HasScannedVisitor);
        }
        // 只有正确处置对应剧情人物，才在回应结束后赠送周边；误判或重复处置不会获得。
        pendingCollectible = CollectibleKind.None;
        if (!isPractice && decision == standardResult.ExpectedDecision)
        {
            if (currentVisitor.storyGroup == "Frog" && decision == InspectionDecision.Report)
                pendingCollectible = CollectibleKind.MilkFrogBadge;
            else if (currentVisitor.storyGroup == "GG" && decision == InspectionDecision.Approve)
                pendingCollectible = CollectibleKind.PenguinSticker;
        }
        if (currentVisitor.storyVisit != null)
            visitorView.ChangePose(currentVisitor.storyVisit.responsePortrait);
        conversations.PlayResponse(decision, isPractice, reason, explanation);
    }

    private void BeginAttack()
    {
        state = InspectionState.Dead;
        Sprite attacker = currentVisitor.storyVisit.attackPortrait;
        Image portrait = visitorView.RevealAttacker(attacker);
        AttackSequence.Play(attack, portrait, currentVisitor.storyVisit, approveButton);
    }

    private void Leave()
    {
        state = InspectionState.Leaving;
        if (pendingCollectible != CollectibleKind.None)
        {
            CollectibleKind kind = pendingCollectible;
            pendingCollectible = CollectibleKind.None;
            if (milkFrogBadge != null) milkFrogBadge.Drop(kind);
        }
        visitorView.HideVisitor();
        documentDesk.ShowDocument(null);
        StartCoroutine(FinishLeaving());
    }

    private IEnumerator FinishLeaving()
    {
        // 窗口短暂留空，让快速连点落在按钮锁定期间。
        yield return new WaitForSecondsRealtime(transitionSeconds);
        // 奶蛙徽章检视是离场的一部分：收起前不推进下一位或结算，执勤计时也不会消耗。
        while (milkFrogBadge != null && milkFrogBadge.IsBusy) yield return null;
        currentVisitor = null;
        standardResult = null;
        state = InspectionState.Idle;
        if (supervisorFinished != null)
        {
            Action finished = supervisorFinished;
            supervisorFinished = null;
            finished();
            yield break;
        }
        VisitorLeft?.Invoke();
    }

    private void SetButtons(bool interactable)
    {
        if (reportButton != null) reportButton.interactable = reportingEnabled && interactable;
        approveButton.interactable = interactable;
        rejectButton.interactable = interactable;
    }
}
