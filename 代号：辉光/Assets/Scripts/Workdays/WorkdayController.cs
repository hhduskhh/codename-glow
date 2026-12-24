using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WorkdayController : MonoBehaviour
{
    private enum WorkdayState { Tutorial, Paused, Working, Closing, Auditing, Settled }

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

    private bool isLastDay;
    private bool changingScene;

    private WorkdayState state;
    private float endTime;
    // 暂停时保存剩余秒数，下次进入正式核验时按原进度继续。
    private float pausedSecondsLeft;
    private int lastMinute;

    private void Start()
    {
        SelectWorkday();
        settlement.Configure(isLastDay);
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
            dateText.text = workday.rules.currentDate ?? string.Empty;

        visitorCounter.TurnOff();
        if (workday.hasSupervisorTutorial) inspection.PlayTutorial(StartWorkday);
        else if (workday.briefing != null && workday.briefing.Length > 0)
            inspection.PlayBriefing(workday.briefing, StartWorkday);
        else StartWorkday();
    }

    private void SelectWorkday()
    {
        // 第二天继续使用场景中的绑定，之后沿工作日配置找到本班和下一班。
        if (testSecondWorkday && WorkdayProgress.DayNumber == 1 && secondWorkday != null)
            WorkdayProgress.SkipToSecondDayForTesting();

        WorkdayData next = secondWorkday;
        for (int day = 1; day < WorkdayProgress.DayNumber && next != null; day++)
        {
            workday = next;
            next = workday.nextWorkday;
        }
        isLastDay = next == null;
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
        inspection.Configure(workday.rules, tutorial);
        scoreTracker.ClearRecords();
        spawner.StartDay(workday);
        visitorCounter.ShowRemaining(spawner.Count);
        pausedSecondsLeft = Mathf.Max(1f, workday.durationSeconds);
        state = WorkdayState.Paused;
        CallNextVisitor();
    }

    private void SetClockPaused(bool paused)
    {
        // 只暂停工作日计时，不冻结对话、拖证件和离场协程。
        if (paused && state == WorkdayState.Working)
        {
            pausedSecondsLeft = endTime - Time.unscaledTime;
            state = WorkdayState.Paused;
        }
        else if (!paused && state == WorkdayState.Paused)
        {
            endTime = Time.unscaledTime + pausedSecondsLeft;
            state = WorkdayState.Working;
        }
    }

    // 玩家主动检视时立即暂停当前剩余秒数；若已到收班时间不再打开检视。
    public bool TryPauseForBadgeInspection()
    {
        if (changingScene || !inspection.CanInspectBadge ||
            (state != WorkdayState.Working && state != WorkdayState.Paused)) return false;
        if (state == WorkdayState.Working && Time.unscaledTime >= endTime) return false;
        SetClockPaused(true);
        return true;
    }

    private void Update()
    {
        if (inspection.IsDead || (state != WorkdayState.Working && state != WorkdayState.Paused)) return;
        // 先处理到点收班，不能因为正好提交处置而延后已达到的截止时间。
        if (state == WorkdayState.Working && Time.unscaledTime >= endTime)
        {
            BeginClosing();
            return;
        }

        // 普通与剧情访客同一规则：只有正式处置按钮开放的核验阶段走时。
        SetClockPaused(!inspection.IsDecisionReady);
        if (state != WorkdayState.Working) return;
        float remaining = endTime - Time.unscaledTime;
        if (remaining <= 0f)
        {
            BeginClosing();
            return;
        }

        float progress = 1f - remaining / Mathf.Max(1f, workday.durationSeconds);
        UpdateClock(progress);
    }

    private void UpdateClock(float progress)
    {
        // 保留不足一分钟的部分，让指针逐帧移动。直接按进度定位，收班时不会滞后。
        float minutes = Mathf.Lerp(workday.startHour * 60, lastMinute, progress);
        // 从正上方顺时针旋转，分针每游戏分钟走 6 度，时针走半度。
        minuteHand.localRotation = Quaternion.Euler(0f, 0f, -6f * (minutes % 60f));
        hourHand.localRotation = Quaternion.Euler(0f, 0f, -0.5f * (minutes % 720f));
    }

    private void CallNextVisitor()
    {
        // 离场协程可能先于本帧的计时检查恢复，叫号前也检查截止时间。
        if (state == WorkdayState.Working && Time.unscaledTime >= endTime)
        {
            BeginClosing();
            return;
        }

        if (state == WorkdayState.Closing)
        {
            FinishScheduledVisits();
            return;
        }

        if (inspection.HasVisitor) return;
        if (state != WorkdayState.Paused && state != WorkdayState.Working) return;
        // 窗口空闲和下一位的开场对白都不计时。
        SetClockPaused(true);
        bool hasNext = spawner.TryGetNextVisitor(out VisitorData visitor);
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
        spawner.KeepRemainingStories();
        visitorCounter.ShowRemaining(spawner.Count - scoreTracker.Records.Count);
        FinishScheduledVisits();
    }

    private void FinishScheduledVisits()
    {
        if (inspection.HasVisitor) return;
        if (spawner.TryGetNextVisitor(out VisitorData visitor))
            inspection.BeginInspection(visitor, workday.rules);
        else SettleWorkday();
    }

    private void RecordDecision(VisitorData visitor, InspectionDecision decision, InspectionResult standard,
        bool hasScanned)
    {
        scoreTracker.RecordDecision(workday.workdayId, visitor, decision, standard, hasScanned);
        // 叫号时仍算待办，只有正式记账后才扣除当前访客。
        visitorCounter.ShowRemaining(spawner.Count - scoreTracker.Records.Count);
    }

    private void SettleWorkday()
    {
        if (state == WorkdayState.Settled || state == WorkdayState.Auditing) return;
        waitForClosing.gameObject.SetActive(false);
        if (rulebook != null) rulebook.FinishDay();

        // 从已办记录中抽一次。即使到点时仍有访客，也先等他离场，再让督察进场。
        if (scoreTracker.Records.Count > 0 && (workday.auditAtClosing || workday.HasFinalAudit))
        {
            int index = UnityEngine.Random.Range(0, scoreTracker.Records.Count);
            InspectionRecord record = workday.DrawAudit(scoreTracker.Records, UnityEngine.Random.value, index);
            if (record != null && !record.attacksAfterHome)
            {
                state = WorkdayState.Auditing;
                if (workday.HasFinalAudit) record.ApplyAuditPenalty(workday.finalAuditPenalty);
                inspection.PlayAudit(record, workday.HasFinalAudit, ShowSettlement);
                return;
            }
        }
        ShowSettlement();
    }

    private void ShowSettlement()
    {
        state = WorkdayState.Settled;
        settlement.Show(workday.workdayId, WorkdayProgress.SettlementRecords(scoreTracker.Records));
    }

    private void WaitForClosing()
    {
        // 名单用完时没有可处置的访客，钟表暂停，但仍可以主动结束本班。
        if ((state == WorkdayState.Working || state == WorkdayState.Paused) &&
            !inspection.HasVisitor && !inspection.IsBadgePreviewBusy && waitForClosing.gameObject.activeSelf)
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
        SceneManager.LoadScene("CheckPoint");
    }

    private void ReturnToMenu()
    {
        if (!CanLeave()) return;
        int finishedDay = WorkdayProgress.DayNumber;
        WorkdayProgress.NewGame();
        if (isLastDay)
        {
            // 最后一班没有回家按钮。从结算返回时先读当晚后记，读完再进菜单。
            StoryTransition.Play(false, "MainMenu", finishedDay);
            return;
        }
        SceneManager.LoadScene("MainMenu");
    }

    private void GoHome()
    {
        if (isLastDay || !CanLeave()) return;
        WorkdayProgress.GoHome(workday.rules.currentDate, scoreTracker.Records);
        StoryTransition.Play(false, "Home");
    }
}
