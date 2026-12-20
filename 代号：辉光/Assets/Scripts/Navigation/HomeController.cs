using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HomeController : MonoBehaviour
{
    [SerializeField] private TMP_Text dateLabel;
    [SerializeField] private TMP_Text summary;
    [SerializeField] private TMP_Text balance;
    [SerializeField] private Button family;
    [SerializeField] private Button buy;
    [SerializeField] private Button nextDay;

    private bool isFamilyOpen;

    private void Start()
    {
        dateLabel.text = WorkdayProgress.CompletedDate.Replace("-", ".") + "  夜";
        family.onClick.AddListener(ToggleFamily);
        buy.onClick.AddListener(Buy);
        nextDay.onClick.AddListener(Continue);
        Refresh();
    }

    // 查看和收起详情都只切换显示，换日时才会消耗物资。
    private void ToggleFamily()
    {
        isFamilyOpen = !isFamilyOpen;
        Refresh();
    }

    private void Buy()
    {
        if (!nextDay.interactable) return;
        WorkdayProgress.BuySupply();
        Refresh();
    }

    private void Refresh()
    {
        int money = WorkdayProgress.Balance;
        int price = WorkdaySummary.SupplyPrice;
        balance.text = $"余额 <size=140%>{money}</size> 元";
        buy.interactable = money >= price;
        string label = $"购买物资  {price} 元/份";
        if (!buy.interactable) label = $"{price}元/份  还差{price - money}元";
        buy.GetComponentInChildren<TMP_Text>().text = label;

        // 平时只提示今晚够不够。展开后可以结合昨晚的健康状态决定是否补货。
        int stock = WorkdayProgress.Supplies;
        string need = $"库存 {stock} 份    今晚够用";
        if (stock == 0) need = "<color=#FFB38C>今晚还缺 1 份物资</color>";
        TMP_Text familyLabel = family.GetComponentInChildren<TMP_Text>();
        familyLabel.text = "查看家庭情况";
        summary.text = need;
        if (isFamilyOpen)
        {
            familyLabel.text = "收起家庭情况";
            string health = "健康";
            if (!WorkdayProgress.IsHealthy) health = "欠佳";
            summary.text = $"家人{health}    每晚消耗 1 份\n{need}";
        }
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
        family.onClick.RemoveListener(ToggleFamily);
        buy.onClick.RemoveListener(Buy);
        nextDay.onClick.RemoveListener(Continue);
    }
}
