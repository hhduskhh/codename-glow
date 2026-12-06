using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InspectionController : MonoBehaviour
{
    [SerializeField] private VisitorData fixedVisitor;
    [SerializeField] private DocumentRules rules;
    [SerializeField] private DocumentDesk documentDesk;
    [SerializeField] private Image visitorImage;
    [SerializeField] private TMP_Text visitorNameText;
    [SerializeField] private Button approveButton;
    [SerializeField] private Button rejectButton;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultReasonText;

    private InspectionResult standardResult;
    private bool isDecisionSubmitted;
    private bool canSubmit;

    private void Awake()
    {
        if (approveButton != null) approveButton.onClick.AddListener(Approve);
        if (rejectButton != null) rejectButton.onClick.AddListener(Reject);
    }

    private void Start() { BeginInspection(); }

    private void OnDestroy()
    {
        if (approveButton != null) approveButton.onClick.RemoveListener(Approve);
        if (rejectButton != null) rejectButton.onClick.RemoveListener(Reject);
    }

    public void BeginInspection()
    {
        canSubmit = false;
        isDecisionSubmitted = false;
        standardResult = null;
        SetButtons(false);
        if (resultPanel != null) resultPanel.SetActive(false);
        if (fixedVisitor == null || rules == null || documentDesk == null || visitorImage == null
            || visitorNameText == null || approveButton == null || rejectButton == null
            || resultPanel == null || resultTitleText == null || resultReasonText == null)
        {
            Debug.LogError("固定访客核验缺少 Inspector 引用。", this);
            return;
        }

        visitorImage.sprite = fixedVisitor.appearance;
        visitorImage.enabled = fixedVisitor.appearance != null;
        visitorImage.preserveAspect = true;
        visitorNameText.text = fixedVisitor.visitorName;
        documentDesk.ShowDocument(fixedVisitor.identityCard);
        try
        {
            // 只在开始检查时计算；拖拽、放大与玩家选择都不改变标准答案。
            standardResult = InspectionEvaluator.Evaluate(fixedVisitor, rules);
            canSubmit = true;
            SetButtons(true);
        }
        catch (ArgumentException exception)
        {
            resultTitleText.text = "配置错误";
            resultReasonText.text = exception.Message;
            resultPanel.SetActive(true);
        }
    }

    public void Approve() { SubmitDecision(true); }
    public void Reject() { SubmitDecision(false); }

    private void SubmitDecision(bool playerApproved)
    {
        if (!canSubmit || isDecisionSubmitted || standardResult == null) return;
        // 先锁定，再显示结果，防止连续点击产生第二次判定。
        isDecisionSubmitted = true;
        canSubmit = false;
        SetButtons(false);
        ShowResult(playerApproved);
    }

    private void ShowResult(bool playerApproved)
    {
        bool isCorrect = playerApproved == standardResult.shouldApprove;
        resultTitleText.text = isCorrect ? "判定正确" : "判定错误";
        string expected = "应当拒绝通行。";
        if (standardResult.shouldApprove) expected = "应当放行。";
        string explanation = "证件符合当前通行要求。";
        if (standardResult.reasons.Count > 0)
            explanation = string.Join("\n", standardResult.reasons.ToArray());
        resultReasonText.text = expected + "\n" + explanation;
        resultPanel.SetActive(true);
        resultPanel.transform.SetAsLastSibling();
    }

    private void SetButtons(bool interactable)
    {
        if (approveButton != null) approveButton.interactable = interactable;
        if (rejectButton != null) rejectButton.interactable = interactable;
    }
}
