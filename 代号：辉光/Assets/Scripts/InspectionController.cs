using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum InspectionDecision { Reject, Approve, Report }

public class InspectionController : MonoBehaviour
{
    private enum InspectionState { Idle, Inspecting, Leaving }

    [SerializeField] private DocumentDesk documentDesk;
    [SerializeField] private VisitorView visitorView;
    [SerializeField] private Button approveButton;
    [SerializeField] private Button rejectButton;
    [SerializeField, Min(0.1f)] private float transitionSeconds = 0.4f;

    [SerializeField] private Button reportButton;
    private bool reportingEnabled;

    public void Configure(DocumentRules rules)
    {
        reportingEnabled = rules.enableReporting;
        visitorView.ConfigureMonitor(reportingEnabled);
        if (reportButton != null) reportButton.interactable = false;
    }

    private InspectionState state;
    private VisitorData currentVisitor;
    private InspectionResult standardResult;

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

    public bool BeginInspection(VisitorData visitor, DocumentRules rules)
    {
        if (state != InspectionState.Idle) return false;

        standardResult = InspectionEvaluator.Evaluate(visitor, rules);
        currentVisitor = visitor;
        visitorView.ShowVisitor(visitor);
        if (rules.inspectEntryPermits)
            documentDesk.ShowDocuments(new[] { visitor.identityCard, visitor.entryPermit });
        else
            documentDesk.ShowDocument(visitor.identityCard);
        state = InspectionState.Inspecting;
        SetButtons(true);
        return true;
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
        state = InspectionState.Leaving;
        SetButtons(false);
        DecisionSubmitted?.Invoke(currentVisitor, decision, standardResult);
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
        VisitorLeft?.Invoke();
    }

    private void SetButtons(bool interactable)
    {
        if (reportButton != null) reportButton.interactable = reportingEnabled && interactable;
        approveButton.interactable = interactable;
        rejectButton.interactable = interactable;
    }
}
