using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettlementUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailsText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Button homeButton;

    [SerializeField] private SettlementLedger ledger;

    public void Configure(bool lastDay)
    {
        homeButton.gameObject.SetActive(!lastDay);
        if (ledger != null)
        {
            ledger.Configure(lastDay);
            return;
        }
        if (lastDay)
        {
            menuButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(-164, -285);
            restartButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(164, -285);
        }
    }

    public void Hide()
    {
        panel.SetActive(false);
    }

    public Button RestartButton => restartButton;
    public Button MenuButton => menuButton;
    public Button HomeButton => homeButton;

    public void Show(string workdayId, IReadOnlyList<InspectionRecord> records)
    {
        WorkdaySummary result = WorkdayProgress.Preview(records);
        StringBuilder details = new StringBuilder();
        for (int i = 0; i < records.Count; i++)
        {
            InspectionRecord record = records[i];
            details.Append(i + 1).Append(". ").Append(record.visitorName)
                .Append("  ").Append(record.Outcome()).Append("  ").Append(record.scoreChange + " 分").AppendLine()
                .Append(record.DecisionSummary()).AppendLine(record.reasons);
        }

        titleText.text = $"{workdayId}结算";
        details.Insert(0, $"正确 {result.Correct}　错误 {result.Incorrect}　总分 {result.TotalScore}\n\n");
        if (records.Count == 0) details.Append("今日没有完成核验。");
        detailsText.text = details.ToString();
        if (ledger != null) ledger.Show(result, records);
        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
        PanelFade.Play(panel);
    }
}
