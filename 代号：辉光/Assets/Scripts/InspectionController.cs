using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class InspectionController : MonoBehaviour
{
    private enum InspectionState { Idle, Inspecting, Leaving }

    [SerializeField] private DocumentDesk documentDesk;
    [SerializeField] private VisitorView visitorView;
    [SerializeField] private Button approveButton;
    [SerializeField] private Button rejectButton;
    [SerializeField, Min(0.1f)] private float transitionSeconds = 0.4f;

    private InspectionState state;
    private VisitorData currentVisitor;
    private InspectionResult standardResult;

    public bool HasVisitor => state != InspectionState.Idle;
    public event Action<VisitorData, bool, InspectionResult> DecisionSubmitted;
    public event Action VisitorLeft;

    private void Awake()
    {
        approveButton.onClick.AddListener(Approve);
        rejectButton.onClick.AddListener(Reject);
        SetButtons(false);
    }

    private void OnDestroy()
    {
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
        documentDesk.ShowDocument(visitor.identityCard);
        state = InspectionState.Inspecting;
        SetButtons(true);
        return true;
    }

    public void Approve() { SubmitDecision(true); }
    public void Reject() { SubmitDecision(false); }

    private void SubmitDecision(bool playerApproved)
    {
        if (state != InspectionState.Inspecting) return;

        // 先锁定，再写记录。同一位访客离场前，任何额外点击都会被忽略。
        state = InspectionState.Leaving;
        SetButtons(false);
        DecisionSubmitted?.Invoke(currentVisitor, playerApproved, standardResult);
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
        approveButton.interactable = interactable;
        rejectButton.interactable = interactable;
    }
}
