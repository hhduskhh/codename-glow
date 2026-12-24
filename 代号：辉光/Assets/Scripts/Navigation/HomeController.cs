using TMPro;
using UnityEngine;

public class HomeController : MonoBehaviour
{
    [SerializeField] private TMP_Text dateLabel; // 取得原场景的黑体字体，同时隐藏旧账本。
    [SerializeField] private Texture paperTexture;
    [SerializeField] private Texture pinTexture;
    [SerializeField] private Texture portraitBoardTexture;
    [SerializeField] private Texture landscapeBoardTexture;
    [SerializeField, Range(0f, 1f)] private float illnessChance = .25f;
    [SerializeField, Range(1f, 2f)] private float homeSecondsBeforeAttack = 1.5f;

    private HomeLedgerView view;
    private string displayDate;
    private bool attackNight;
    private int attackBalance;
    private bool advancing;
    private int lastPurchaseFrame = -1;

    public bool IsShopOpen => view != null && view.IsShopOpen;

    private void Start()
    {
        attackNight = WorkdayProgress.AttackNightDate != null;
        string date = attackNight ? WorkdayProgress.AttackNightDate : WorkdayProgress.CompletedDate;
        displayDate = date.Replace("-", ".") + " 夜";
        attackBalance = WorkdayProgress.AttackNightBalance;

        view = new HomeLedgerView((RectTransform)transform, dateLabel.font, paperTexture, pinTexture, portraitBoardTexture, landscapeBoardTexture);
        dateLabel.transform.parent.gameObject.SetActive(false);

        if (attackNight)
        {
            Refresh();
            WorkdayProgress.ClearAttackNight();
            // 原有夜间袭击仍正常演出，不发放本班工资、不采购、不换日。
            StartCoroutine(PlayAttackAfterArrival());
            return;
        }

        WorkdayProgress.PrepareNight(illnessChance);
        view.OpenShop.onClick.AddListener(OpenShop);
        view.CloseShop.onClick.AddListener(CloseShop);
        view.BuyButton(FamilySupply.Food).onClick.AddListener(() => Buy(FamilySupply.Food));
        view.BuyButton(FamilySupply.Water).onClick.AddListener(() => Buy(FamilySupply.Water));
        view.BuyButton(FamilySupply.Medicine).onClick.AddListener(() => Buy(FamilySupply.Medicine));
        view.UseMedicine.onClick.AddListener(UseMedicine);
        view.NextDay.onClick.AddListener(Continue);
        Refresh();
    }

    private void OpenShop()
    {
        if (advancing || attackNight || IsShopOpen) return;
        view.SetShopOpen(true);
        Refresh();
    }

    private void CloseShop()
    {
        if (!IsShopOpen || advancing || attackNight) return;
        view.SetShopOpen(false);
        Refresh();
    }

    private void Buy(FamilySupply supply)
    {
        if (!IsShopOpen || advancing || attackNight || lastPurchaseFrame == Time.frameCount) return;
        // 一次有效点击只记一笔；余额不足时底层交易同样会拒绝。
        if (WorkdayProgress.BuySupply(supply)) lastPurchaseFrame = Time.frameCount;
        Refresh();
    }

    private void UseMedicine()
    {
        if (IsShopOpen || advancing || attackNight) return;
        WorkdayProgress.UseMedicine();
        Refresh();
    }

    private void Refresh()
    {
        view.Refresh(displayDate, attackNight ? attackBalance : WorkdayProgress.Balance, !advancing && !attackNight);
    }

    private System.Collections.IEnumerator PlayAttackAfterArrival()
    {
        // 过场黑幕完全退去之后才开始计时，快进不会缩短家中画面。
        while (StoryTransition.Current != null) yield return null;
        if (!FastMode.Enabled) yield return new WaitForSecondsRealtime(homeSecondsBeforeAttack);
        AttackSequence.PlayAtHome(view.NextDay);
    }

    private void Continue()
    {
        // 商店打开时只能通过右上角×关闭，不允许底层换日穿透。
        if (IsShopOpen || advancing || attackNight) return;
        advancing = true;
        Refresh();
        if (!WorkdayProgress.StartNextDay())
        {
            advancing = false;
            Refresh();
            return;
        }
        StoryTransition.Play(true, "CheckPoint");
    }
}
