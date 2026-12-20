using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HomeController : MonoBehaviour
{
    [SerializeField] private TMP_Text dateLabel;
    [SerializeField] private TMP_Text summary;
    [SerializeField] private Button nextDay;

    private Button buy;

    private void Start()
    {
        dateLabel.text = WorkdayProgress.CompletedDate.Replace("-", ".") + "    夜";
        // 沿用场景中的按钮样式，在绑定下一天事件之前复制。
        buy = Instantiate(nextDay, nextDay.transform.parent);
        buy.name = "BuySupplyButton";
        buy.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -102);
        buy.onClick.AddListener(Buy);
        summary.rectTransform.sizeDelta = new Vector2(444, 185);
        summary.rectTransform.anchoredPosition = new Vector2(0, 28);
        summary.fontSize = 23;
        Refresh();
        nextDay.onClick.AddListener(Continue);
    }

    private void Buy()
    {
        if (!nextDay.interactable) return;
        WorkdayProgress.BuySupply();
        Refresh();
    }

    private void Refresh()
    {
        WorkdaySummary bill = WorkdayProgress.BillFor(WorkdayProgress.DayNumber);
        if (bill == null) bill = new WorkdaySummary(WorkdayProgress.CompletedDay);
        string health = "健康";
        if (!WorkdayProgress.IsHealthy) health = "欠佳";
        string need = "今晚够用";
        if (WorkdayProgress.Supplies == 0) need = "今晚缺 1 份";
        summary.text = $"办理 {bill.Count} 人  正确 {bill.Correct}  失误 {bill.Incorrect}  得分 {bill.TotalScore}\n"
            + $"昨日 {bill.OpeningBalance} 元  收入 {bill.Income} 元  支出 {bill.Spending} 元\n"
            + $"<color=#E8AD71>余额 {bill.Balance} 元</color>    家人{health}\n"
            + $"物资 {WorkdayProgress.Supplies} 份  每晚用 1 份  {need}";
        int price = WorkdaySummary.SupplyPrice;
        buy.interactable = bill.Balance >= price;
        string label = $"买 1 份物资    {price} 元";
        if (!buy.interactable) label = $"物资 {price} 元    还差 {price - bill.Balance} 元";
        buy.GetComponentInChildren<TMP_Text>().text = label;
    }

    private void Continue()
    {
        if (!nextDay.interactable) return;
        nextDay.interactable = false;
        WorkdayProgress.StartNextDay();
        SceneManager.LoadScene("CheckPoint");
    }

    private void OnDestroy()
    {
        if (buy != null) buy.onClick.RemoveListener(Buy);
        nextDay.onClick.RemoveListener(Continue);
    }
}
