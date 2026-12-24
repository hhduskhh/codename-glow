using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 使用场景中做好的单行样板。收班才生成行，平时不扫描界面。
public class SettlementLedger : MonoBehaviour
{
    [SerializeField] private TMP_Text clockDate;
    [SerializeField] private TMP_Text date;
    [SerializeField] private TMP_Text score;
    [SerializeField] private TMP_Text totals;
    [SerializeField] private DialogueTicket ticket;
    [SerializeField] private LedgerRow template;
    [SerializeField] private RectTransform menu;
    [SerializeField] private RectTransform restart;
    [SerializeField] private GameObject restartArrow;
    [SerializeField] private GameObject emptyMessage;
    private readonly List<LedgerRow> rows = new List<LedgerRow>();

    public void Configure(bool lastDay)
    {
        // 最后一天没有回家按钮，重开成为主操作。
        menu.anchoredPosition = new Vector2(lastDay ? 1236 : 926, -976.5f);
        restart.anchoredPosition = new Vector2(lastDay ? 1605 : 1235, -976.5f);
        restart.sizeDelta = new Vector2(lastDay ? 380 : 260, 87);
        restartArrow.SetActive(lastDay);
        var label = restart.GetComponentInChildren<TMP_Text>(true);
        label.color = lastDay ? new Color32(32, 26, 22, 255) : new Color32(250, 239, 210, 255);
        label.fontSize = lastDay ? 35 : 28;
        restart.GetComponent<UnityEngine.UI.Button>().targetGraphic.color = lastDay
            ? new Color32(255, 174, 96, 255) : new Color32(66, 97, 87, 14);
    }

    public void Show(WorkdaySummary summary, IReadOnlyList<InspectionRecord> records)
    {
        date.text = clockDate.text.Replace("-", " . ");
        score.text = summary.TotalScore.ToString();
        int cumulative = WorkdayProgress.ConfirmedScore + summary.TotalScore;
        totals.rectTransform.sizeDelta = new Vector2(470, 112);
        score.rectTransform.anchoredPosition = new Vector2(362, -330);
        totals.rectTransform.anchoredPosition = new Vector2(368, -478);
        // 这里只说明当天得分换来的工资，余额和采购留到家中再看。
        totals.fontSize = 24;
        totals.text = $"<size=35>今日工资  {summary.Wages} 元</size>\n"
            + $"正确 {summary.Correct}    错误 {summary.Incorrect}    累计 {cumulative} 分";
        if (summary.Bounty > 0) totals.text += $"\n政策悬赏  {summary.Bounty} 元";
        if (summary.AuditPenalty > 0) totals.text += $"\n其中抽查扣 {summary.AuditPenalty} 分";
        emptyMessage.SetActive(records.Count == 0);
        while (rows.Count < records.Count)
        {
            rows.Add(Instantiate(template, template.transform.parent));
        }
        // 样板预留六行，超过六人时等比缩小行，避免覆盖下方按钮。
        float scale = 6f / Mathf.Max(6, records.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            LedgerRow row = rows[i];
            row.gameObject.SetActive(i < records.Count);
            if (i >= records.Count) continue;
            RectTransform rect = (RectTransform)row.transform;
            rect.localScale = Vector3.one * scale;
            rect.anchoredPosition = new Vector2(753, -168 - i * 123 * scale);
            row.Show(records[i], ticket);
        }
    }
}
