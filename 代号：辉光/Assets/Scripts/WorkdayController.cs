using System;
using TMPro;
using UnityEngine;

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
    [Tooltip("从 CheckPoint 直接试玩第二关，跳过第一关教程。")]
    [SerializeField] private bool testSecondWorkday;
    [SerializeField] private RulebookUI rulebook;

    private WorkdayState state;
    private float endTime;
    private int displayedMinute = -1;
    private int lastMinute;

    private void Start()
    {
        if (testSecondWorkday && secondWorkday != null) workday = secondWorkday;
        inspection.Configure(workday.rules);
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

        if (tutorial != null && !workday.rules.enableReporting)
            tutorial.PlayTutorial(StartWorkday);
        else
            StartWorkday();
    }

    private void OnDestroy()
    {
        inspection.DecisionSubmitted -= RecordDecision;
        inspection.VisitorLeft -= CallNextVisitor;
    }

    private void StartWorkday()
    {
        if (state != WorkdayState.Tutorial) return;
        scoreTracker.ClearRecords();
        spawner.ResetQueue(workday.visitors);
        endTime = Time.unscaledTime + Mathf.Max(1f, workday.durationSeconds);
        state = WorkdayState.Working;
        CallNextVisitor();
    }

    private void Update()
    {
        if (state != WorkdayState.Working) return;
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
    }

    private void SettleWorkday()
    {
        if (state == WorkdayState.Settled) return;
        state = WorkdayState.Settled;
        settlement.Show(workday.workdayId, scoreTracker.Records);
    }
}
