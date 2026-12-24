using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LedgerRow : MonoBehaviour
{
    [SerializeField] private TMP_Text visitorName;
    [SerializeField] private TMP_Text decision;
    [SerializeField] private TMP_Text verdict;
    [SerializeField] private TMP_Text reasons;
    [SerializeField] private Image portrait;
    [SerializeField] private RawImage circle;
    [SerializeField] private RawImage stroke;
    [SerializeField] private GameObject correctMark;
    [SerializeField] private GameObject wrongMark;

    public void Show(InspectionRecord record, DialogueTicket ticket)
    {
        visitorName.text = record.visitorName;
        decision.text = record.DecisionSummary();
        reasons.text = record.reasons;
        portrait.enabled = record.portrait != null;
        if (portrait.enabled) ticket.FramePortrait(portrait, record.portrait, 62, 74, 3);

        correctMark.SetActive(record.isCorrect);
        wrongMark.SetActive(!record.isCorrect);
        verdict.rectTransform.pivot = new Vector2(0, 0.5f);
        verdict.rectTransform.anchoredPosition = new Vector2(958, -36.5f);
        verdict.rectTransform.sizeDelta = new Vector2(255, 43);
        verdict.alignment = TextAlignmentOptions.Left;
        verdict.text = record.Outcome() + "  " + (record.scoreChange - record.AuditPenalty) + " 分";
        if (record.IsPolicyChoice && record.decision == InspectionDecision.Report)
            verdict.text = record.Outcome() + "  悬赏 " + record.bounty + " 元";
        if (record.AuditPenalty > 0) reasons.text += " 抽查另扣 " + record.AuditPenalty + " 分。";
        if (record.isCorrect)
        {
            verdict.color = new Color32(146, 204, 180, 255);
            circle.color = new Color32(174, 157, 112, 255);
            stroke.color = new Color32(84, 116, 103, 6);
            reasons.color = new Color32(221, 214, 194, 255);
        }
        else
        {
            verdict.color = new Color32(255, 112, 80, 255);
            circle.color = new Color32(211, 82, 48, 255);
            stroke.color = new Color32(191, 69, 38, 56);
            reasons.color = new Color32(255, 182, 147, 255);
        }
    }
}
