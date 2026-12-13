using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WorkdayController : MonoBehaviour
{
    private enum WorkdayState { Tutorial, Working, Closing, Settled }

    [SerializeField] private WorkdayData workday;
    [SerializeField] private VisitorSpawner spawner;
    [SerializeField] private InspectionController inspection;
    [SerializeField] private ScoreTracker scoreTracker;
    [SerializeField] private SettlementUI settlement;
    [SerializeField] private TMP_Text clockText;
    [SerializeField] private TMP_Text dateText;
    [SerializeField] private DialogueTrigger tutorial;
    [SerializeField] private bool settleWhenQueueEmptyForTesting;

    [SerializeField] private WorkdayData secondWorkday;
    [Tooltip("直接试玩第二关，包括第二天的督察教学。")]
    [SerializeField] private bool testSecondWorkday;
    [SerializeField] private RulebookUI rulebook;
    [SerializeField] private Button waitForClosing;
    [SerializeField] private TMP_Text visitorCount;

    private bool isSecondDay;
    private bool inStory;
    private float storyStarted;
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
        settlement.Hide();
        inspection.PrepareWindow();
        UpdateClock(0f);

        // 日期和证件核验读取同一份规则，整班只需显示一次。
        if (dateText != null && workday.rules != null)
            dateText.text = (workday.rules.currentDate ?? string.Empty).Replace('-', '.');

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
        visitorCount.text = "已办理  0 / " + spawner.Count;
        endTime = Time.unscaledTime + Mathf.Max(1f, workday.durationSeconds);
        state = WorkdayState.Working;
        CallNextVisitor();
    }

    private void Update()
    {
        if (state != WorkdayState.Working || inStory) return;
        float remaining = endTime - Time.unscaledTime;
        float progress = 1f - Mathf.Clamp01(remaining / Mathf.Max(1f, workday.durationSeconds));
        UpdateClock(progress);
        if (remaining <= 0f) BeginClosing();
    }

    private void UpdateClock(float progress)
    {
        int minute = Mathf.FloorToInt(Mathf.Lerp(workday.startHour * 60, lastMinute, progress));
        if (minute == displayedMinute) return;
        displayedMinute = minute;
        clockText.text = $"{minute / 60:00}:{minute % 60:00}";
    }

    private void CallNextVisitor()
    {
        // 长剧情占用阅读时间，不挤掉后面的普通访客。离场时把暂停时长补回。
        if (inStory)
        {
            endTime += Time.unscaledTime - storyStarted;
            inStory = false;
        }
        // 离场协程可能先于本帧的计时检查恢复，叫号前也检查截止时间。
        if (state == WorkdayState.Working && Time.unscaledTime >= endTime)
            BeginClosing();

        if (state == WorkdayState.Closing)
        {
            if (!inspection.HasVisitor) SettleWorkday();
            return;
        }

        if (state != WorkdayState.Working || inspection.HasVisitor) return;
        if (!spawner.TryGetNextVisitor(out VisitorData visitor))
        {
            if (settleWhenQueueEmptyForTesting) SettleWorkday();
            else waitForClosing.gameObject.SetActive(true);
            return;
        }

        try
        {
            inStory = !string.IsNullOrEmpty(visitor.storyGroup);
            if (inStory) storyStarted = Time.unscaledTime;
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
        visitorCount.text = "已办理  " + scoreTracker.Records.Count + " / " + spawner.Count;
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
