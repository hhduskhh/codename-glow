using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class SettlementUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailsText;

    public void Hide()
    {
        panel.SetActive(false);
    }

    public void Show(string workdayId, IReadOnlyList<InspectionRecord> records)
    {
        int correctCount = 0;
        int totalScore = 0;
        StringBuilder details = new StringBuilder();
        for (int i = 0; i < records.Count; i++)
        {
            InspectionRecord record = records[i];
            if (record.isCorrect) correctCount++;
            totalScore += record.scoreChange;
            details.Append(i + 1).Append(". ").Append(record.visitorName)
                .Append("  ").Append(record.isCorrect ? "正确" : "错误").AppendLine()
                .Append("你选择").Append(DecisionText(record.decision))
                .Append("，应").Append(DecisionText(record.expectedDecision))
                .Append("。").Append(record.reasons).AppendLine("。");
        }

        titleText.text = $"{workdayId}结算";
        int incorrectCount = records.Count - correctCount;
        details.Insert(0, $"正确 {correctCount}　错误 {incorrectCount}　总分 {totalScore}\n\n");
        if (records.Count == 0) details.Append("今日没有完成核验。");
        detailsText.text = details.ToString();
        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
    }

    private string DecisionText(InspectionDecision decision)
    {
        if (decision == InspectionDecision.Report) return "上报";
        return decision == InspectionDecision.Approve ? "放行" : "拒绝";
    }
}
