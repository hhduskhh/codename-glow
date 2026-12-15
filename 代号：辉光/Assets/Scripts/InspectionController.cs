using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum InspectionDecision { Reject, Approve, Report }

public class InspectionController : MonoBehaviour
{
    private enum InspectionState { Idle, OpeningDialogue, Inspecting, ResultDialogue, Leaving }

    [SerializeField] private DocumentDesk documentDesk;
    [SerializeField] private VisitorView visitorView;
    [SerializeField] private Button approveButton;
    [SerializeField] private Button rejectButton;
    [SerializeField, Min(0.1f)] private float transitionSeconds = 0.4f;

    [SerializeField] private Button reportButton;
    private bool reportingEnabled;

    private DialogueTrigger conversations;
    private Action supervisorFinished;
    private bool inspectPermits;

    public void Configure(DocumentRules rules, DialogueTrigger trigger)
    {
        conversations = trigger;
        inspectPermits = rules.inspectEntryPermits;
        reportingEnabled = rules.enableReporting;
        visitorView.ConfigureMonitor(reportingEnabled);
        if (reportButton != null) reportButton.interactable = false;
    }

    private InspectionState state;
    private VisitorData currentVisitor;
    private InspectionResult standardResult;

#if UNITY_EDITOR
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
    public event Action<VisitorData, InspectionDecision, InspectionResult> DecisionSubmitted;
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
        if (inspectPermits) group = "D2S";
        else PresentDocuments();
        conversations.PlayOpening(currentVisitor, group, true, PresentDocuments, EnableDecision, Leave);
    }

    // 抽查与教学共用督察的离场流程。全程不发证、不开放处置按钮、不占下一位访客的名额。
    public void PlayAudit(InspectionRecord record, Action finished)
    {
        if (state != InspectionState.Idle) throw new InvalidOperationException("当前访客尚未离场");
        supervisorFinished = finished;
        currentVisitor = conversations.Supervisor;
        state = InspectionState.ResultDialogue;
        SetButtons(false);
        // 已收班，显示督察的背影，但不能再把他当来客核验。重开时 Configure 会按当天规则恢复红外。
        visitorView.ConfigureMonitor(false);
        visitorView.ShowVisitor(currentVisitor);
        conversations.PlayAudit(record, Leave);
    }

    public bool BeginInspection(VisitorData visitor, DocumentRules rules)
    {
        if (state != InspectionState.Idle) return false;
        standardResult = InspectionEvaluator.Evaluate(visitor, rules);
        currentVisitor = visitor;
        state = InspectionState.OpeningDialogue;
        visitorView.ShowVisitor(visitor);
        bool hasDocuments = visitor.identityCard != null || (inspectPermits && visitor.entryPermit != null);
        string opening = visitor.storyGroup;
        if (string.IsNullOrEmpty(opening)) opening = "P";
        conversations.PlayOpening(visitor, opening, hasDocuments, PresentDocuments, EnableDecision, Leave);
        return true;
    }

    private void PresentDocuments()
    {
        if (currentVisitor.storyVisit != null)
            visitorView.ChangePose(currentVisitor.storyVisit.offeringPortrait);
        if (inspectPermits)
            documentDesk.ShowDocuments(new[] { currentVisitor.identityCard, currentVisitor.entryPermit });
        else
            documentDesk.ShowDocument(currentVisitor.identityCard);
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

        // 先锁定，再写记录。同一位访客离场前，任何额外点击都会被忽略。
        state = InspectionState.ResultDialogue;
        SetButtons(false);
        bool isPractice = supervisorFinished != null;
        InspectionReason reason = InspectionReason.None;
        if (!isPractice)
        {
            reason = standardResult.firstReason;
            DecisionSubmitted?.Invoke(currentVisitor, decision, standardResult);
        }
        if (currentVisitor.storyVisit != null)
            visitorView.ChangePose(currentVisitor.storyVisit.responsePortrait);
        conversations.PlayResponse(decision, isPractice, reason);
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
