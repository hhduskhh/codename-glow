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
        if (record.isCorrect)
        {
            verdict.text = "正确";
            verdict.color = new Color32(146, 204, 180, 255);
            circle.color = new Color32(174, 157, 112, 255);
            stroke.color = new Color32(84, 116, 103, 6);
            reasons.color = new Color32(221, 214, 194, 255);
        }
        else
        {
            verdict.text = "错误";
            verdict.color = new Color32(255, 112, 80, 255);
            circle.color = new Color32(211, 82, 48, 255);
            stroke.color = new Color32(191, 69, 38, 56);
            reasons.color = new Color32(255, 182, 147, 255);
        }
    }
}
