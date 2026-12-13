using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WorkdayController : MonoBehaviour
{
    private enum WorkdayState { Tutorial, OpeningStory, Working, Closing, Settled }

    [SerializeField] private WorkdayData workday;
    [SerializeField] private VisitorSpawner spawner;
    [SerializeField] private InspectionController inspection;
    [SerializeField] private ScoreTracker scoreTracker;
    [SerializeField] private SettlementUI settlement;
    [SerializeField] private RectTransform hourHand;
    [SerializeField] private RectTransform minuteHand;
    [SerializeField] private TMP_Text dateText;
    [SerializeField] private DialogueTrigger tutorial;
    [SerializeField] private bool settleWhenQueueEmptyForTesting;

    [SerializeField] private WorkdayData secondWorkday;
    [Tooltip("直接试玩第二关，包括第二天的督察教学。")]
    [SerializeField] private bool testSecondWorkday;
    [SerializeField] private RulebookUI rulebook;
    [SerializeField] private Button waitForClosing;
    [SerializeField] private VisitorCounter visitorCounter;

    private bool isSecondDay;
    private float openedAt;
    private float openingProgress;
    private bool changingScene;

    private WorkdayState state;
    private float endTime;
    private int displayedMinute = -1;
    private int lastMinute;

    private void Start()
    {
        isSecondDay = (WorkdayProgress.IsSecondDay || testSecondWorkday) && secondWorkday != null;
        if (isSecondDay) workday = secondWorkday;
        settlement.Configure(isSecondDay);
        settlement.RestartButton.onClick.AddListener(Restart);
        settlement.MenuButton.onClick.AddListener(ReturnToMenu);
        settlement.HomeButton.onClick.AddListener(GoHome);
        waitForClosing.gameObject.SetActive(false);
        waitForClosing.onClick.AddListener(WaitForClosing);
        inspection.Configure(workday.rules, tutorial);
        if (rulebook != null) rulebook.Configure(workday.rules);
        inspection.DecisionSubmitted += RecordDecision;
        inspection.VisitorLeft += CallNextVisitor;
        lastMinute = Mathf.Max(workday.startHour + 1, workday.endHour) * 60;
        openedAt = Time.unscaledTime;
        settlement.Hide();
        inspection.PrepareWindow();
        UpdateClock(0f);

        // 日期和证件核验读取同一份规则，整班只需显示一次。
        if (dateText != null && workday.rules != null)
            dateText.text = workday.rules.currentDate ?? string.Empty;

        visitorCounter.TurnOff();
        inspection.PlayTutorial(StartWorkday);
    }

    private void OnDestroy()
    {
        inspection.DecisionSubmitted -= RecordDecision;
        inspection.VisitorLeft -= CallNextVisitor;
        waitForClosing.onClick.RemoveListener(WaitForClosing);
        settlement.RestartButton.onClick.RemoveListener(Restart);
        settlement.MenuButton.onClick.RemoveListener(ReturnToMenu);
        settlement.HomeButton.onClick.RemoveListener(GoHome);
    }

    private void StartWorkday()
    {
        if (state != WorkdayState.Tutorial) return;
        scoreTracker.ClearRecords();
        spawner.StartDay(workday);
        visitorCounter.ShowRemaining(spawner.Count);
        state = WorkdayState.OpeningStory;
        CallNextVisitor();
    }

    private void StartTimedShift()
    {
        // 第一位普通访客到场时才开始扣除办理时间，接着当前钟面走到下班。
        endTime = Time.unscaledTime + Mathf.Max(1f, workday.durationSeconds);
        state = WorkdayState.Working;
    }

    private void Update()
    {
        if (state == WorkdayState.Tutorial || state == WorkdayState.OpeningStory)
        {
            if (isSecondDay) return;
            // 第一天从开场就走时。最初约一秒走一分钟，久读时逐渐放慢，
            // 让进度始终小于 1，避免玩家还在读剧情就提前收班。
            float elapsed = Time.unscaledTime - openedAt;
            int shiftMinutes = lastMinute - workday.startHour * 60;
            openingProgress = elapsed / (elapsed + shiftMinutes);
            UpdateClock(openingProgress);
            return;
        }
        if (state != WorkdayState.Working) return;
        float remaining = endTime - Time.unscaledTime;
        float progress = 1f - Mathf.Clamp01(remaining / Mathf.Max(1f, workday.durationSeconds));
        UpdateClock(Mathf.Lerp(openingProgress, 1f, progress));
        if (remaining <= 0f) BeginClosing();
    }

    private void UpdateClock(float progress)
    {
        int minute = Mathf.FloorToInt(Mathf.Lerp(workday.startHour * 60, lastMinute, progress));
        if (minute == displayedMinute) return;
        displayedMinute = minute;
        // 两根指针都以正上方为零点，顺时针旋转用负角度。
        // 分针每分钟转 6 度，时针每分钟转半度，所以半点时正好指向两数中间。
        minuteHand.localRotation = Quaternion.Euler(0f, 0f, -6f * (minute % 60));
        hourHand.localRotation = Quaternion.Euler(0f, 0f, -0.5f * (minute % 720));
    }

    private void CallNextVisitor()
    {
        // 离场协程可能先于本帧的计时检查恢复，叫号前也检查截止时间。
        if (state == WorkdayState.Working && Time.unscaledTime >= endTime)
            BeginClosing();

        if (state == WorkdayState.Closing)
        {
            if (!inspection.HasVisitor) SettleWorkday();
            return;
        }

        if (inspection.HasVisitor) return;
        if (state != WorkdayState.OpeningStory && state != WorkdayState.Working) return;
        bool hasNext = spawner.TryGetNextVisitor(out VisitorData visitor);
        if (state == WorkdayState.OpeningStory && (!hasNext || string.IsNullOrEmpty(visitor.storyGroup)))
            StartTimedShift();
        if (!hasNext)
        {
            if (settleWhenQueueEmptyForTesting) SettleWorkday();
            else waitForClosing.gameObject.SetActive(true);
            return;
        }

        try
        {
            inspection.BeginInspection(visitor, workday.rules);
        }
        catch (ArgumentException exception)
        {
            Debug.LogError(exception.Message, this);
            BeginClosing();
        }
    }

    private void BeginClosing()
    {
        state = WorkdayState.Closing;
        UpdateClock(1f);
        if (!inspection.HasVisitor) SettleWorkday();
    }

    private void RecordDecision(VisitorData visitor, InspectionDecision decision, InspectionResult standard)
    {
        scoreTracker.RecordDecision(workday.workdayId, visitor, decision, standard);
        // 叫号时仍算待办，只有正式记账后才扣除当前访客。
        visitorCounter.ShowRemaining(spawner.Count - scoreTracker.Records.Count);
    }

    private void SettleWorkday()
    {
        if (state == WorkdayState.Settled) return;
        state = WorkdayState.Settled;
        waitForClosing.gameObject.SetActive(false);
        if (rulebook != null) rulebook.FinishDay();
        settlement.Show(workday.workdayId, scoreTracker.Records);
    }

    private void WaitForClosing()
    {
        if (state == WorkdayState.Working && !inspection.HasVisitor && waitForClosing.gameObject.activeSelf)
            BeginClosing();
    }

    // 三个入口共用一次锁，防止同一帧重复加载场景。
    private bool CanLeave()
    {
        if (changingScene || state != WorkdayState.Settled) return false;
        changingScene = true;
        return true;
    }

    private void Restart()
    {
        if (!CanLeave()) return;
        if (isSecondDay) WorkdayProgress.StartNextDay();
        SceneManager.LoadScene("CheckPoint");
    }

    private void ReturnToMenu()
    {
        if (!CanLeave()) return;
        WorkdayProgress.NewGame();
        SceneManager.LoadScene("MainMenu");
    }

    private void GoHome()
    {
        if (isSecondDay || !CanLeave()) return;
        WorkdayProgress.GoHome(workday.rules.currentDate, scoreTracker.Records);
        SceneManager.LoadScene("Home");
    }
}
