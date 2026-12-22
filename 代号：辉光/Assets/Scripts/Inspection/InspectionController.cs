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
            if (state != InspectionState.Inspecting || supervisorFinished != null) return null;
            return standardResult;
        }
    }
#endif

    public bool HasVisitor => state != InspectionState.Idle;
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
        conversations.PlayOpening(visitor, opening, hasDocuments, PresentDocuments, EnableDecision, Leave);
        return true;
    }

    private void PresentDocuments()
    {
        if (currentVisitor.storyVisit != null)
            visitorView.ChangePose(currentVisitor.storyVisit.offeringPortrait);
        documentDesk.ShowDocuments(currentVisitor.GetPresentedDocuments(dayRules));
    }

    private void EnableDecision()
    {
        state = InspectionState.Inspecting;
        SetButtons(true);
    }

    public void Approve() { SubmitDecision(InspectionDecision.Approve); }
    public void Reject() { SubmitDecision(InspectionDecision.Reject); }

    public void Report()
    {
        if (reportingEnabled) SubmitDecision(InspectionDecision.Report);
    }

    private void SubmitDecision(InspectionDecision decision)
    {
        if (state != InspectionState.Inspecting) return;
        GameAudio.PlayDecision(decision);

        // 先锁定，再写记录。同一位访客离场前，任何额外点击都会被忽略。
        state = InspectionState.ResultDialogue;
        SetButtons(false);
        bool isPractice = supervisorFinished != null;
        // 误判仍要听完处置对白。等待期间沿用对话状态，不记账、不离场。
        StoryVisit visit = currentVisitor.storyVisit;
        if (!isPractice && visit != null && visit.attacksOnMistake &&
            standardResult.shouldReport && decision != InspectionDecision.Report && !visit.AttacksAtHome(decision))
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
        visitorView.HideVisitor();
        documentDesk.ShowDocument(null);
        StartCoroutine(FinishLeaving());
    }

    private IEnumerator FinishLeaving()
    {
        // 窗口短暂留空，让快速连点落在按钮锁定期间。
        yield return new WaitForSecondsRealtime(transitionSeconds);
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
