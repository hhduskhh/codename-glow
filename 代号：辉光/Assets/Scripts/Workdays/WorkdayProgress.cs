using System.Collections.Generic;
using UnityEngine;

// 场景切换时只保存这一局已经办完的记录，不保留游戏物体或临时证件。
public static class WorkdayProgress
{
    // 每天只在回家时保存一次。当天预览随检查站场景一起销毁。
    private static readonly Dictionary<int, InspectionRecord[]> history = new Dictionary<int, InspectionRecord[]>();
    private static readonly Dictionary<int, WorkdaySummary> bills = new Dictionary<int, WorkdaySummary>();
    public static int ConfirmedScore { get; private set; }
    public static int Balance { get; private set; }
    public static int Supplies { get; private set; }
    public static bool IsHealthy { get; private set; }
    public static bool HasLostHealth { get; private set; }
    private static int lastCompleted;

    // 出事当晚只显示临时结算，不写入历史、余额或下一天进度。
    public static string AttackNightDate { get; private set; }
    public static int AttackNightBalance { get; private set; }

    public static void ClearAttackNight()
    {
        AttackNightDate = null;
        AttackNightBalance = 0;
    }

    public static InspectionRecord[] SettlementRecords(IReadOnlyList<InspectionRecord> records)
    {
        var preview = new InspectionRecord[records.Count];
        for (int i = 0; i < records.Count; i++)
            preview[i] = records[i].SettlementPreview();
        return preview;
    }

    public static IReadOnlyList<InspectionRecord> RecordsFor(int day)
    {
        if (history.TryGetValue(day, out InspectionRecord[] records)) return records;
        return System.Array.Empty<InspectionRecord>();
    }

    public static WorkdaySummary BillFor(int day)
    {
        bills.TryGetValue(day, out WorkdaySummary bill);
        return bill;
    }
    private static readonly Dictionary<string, string> previousNames = new Dictionary<string, string>();
    public static IReadOnlyList<InspectionRecord> CompletedDay => RecordsFor(lastCompleted);
    public static int DayNumber { get; private set; } = 1;
    public static string CompletedDate { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        previousNames.Clear();
        NewGame();
    }

    // 女儿和母亲分两天出现。只有在结算后回家，才把当天的选择带入下一天。
    public static bool DaughterEntered { get; private set; }
    public static bool MotherEntered { get; private set; }

    // 只记录已结算的进城结果，重开第五天仍沿用第四天的选择。
    public static bool HasMaleLoverEntered { get; private set; }
    // 黑卡只有行商放行并成功结束当天后才写入存档进度。
    public static bool HasMerchantBlackCard { get; private set; }

    public static void NewGame()
    {
        ClearAttackNight();
        history.Clear();
        bills.Clear();
        lastCompleted = ConfirmedScore = Balance = Supplies = 0;
        IsHealthy = true;
        HasLostHealth = false;
        CompletedDate = "";
        DayNumber = 1;
        DaughterEntered = false;
        MotherEntered = false;
        HasMaleLoverEntered = false;
        HasMerchantBlackCard = false;
    }

    public static void GoHome(string date, IReadOnlyList<InspectionRecord> records)
    {
        if (history.ContainsKey(DayNumber)) return;
        var saved = new InspectionRecord[records.Count];
        for (int i = 0; i < records.Count; i++) saved[i] = records[i];
        foreach (InspectionRecord record in saved)
        {
            if (!record.attacksAfterHome) continue;
            AttackNightDate = date;
            AttackNightBalance = Preview(SettlementRecords(saved)).Balance;
            return;
        }
        history.Add(DayNumber, saved);
        lastCompleted = DayNumber;
        WorkdaySummary bill = Preview(saved);
        bills.Add(DayNumber, bill);
        Balance = bill.Balance;
        ConfirmedScore += bill.TotalScore;
        foreach (InspectionRecord record in records)
        {
            bool approved = record.decision == InspectionDecision.Approve;
            if (record.storyGroup == "Couple_Male") HasMaleLoverEntered = approved;
            if (record.storyGroup == "WM") HasMerchantBlackCard = approved;
            if (record.storyGroup == "Girl") DaughterEntered = approved;
            // 女儿没进城时，母亲即使被放行也会转身去找她。
            if (record.storyGroup == "Family_Mother") MotherEntered = DaughterEntered && approved;
        }
        CompletedDate = date;
    }

    public static WorkdaySummary Preview(IReadOnlyList<InspectionRecord> records)
    {
        return new WorkdaySummary(records, Balance);
    }

    public static bool BuySupply()
    {
        WorkdaySummary bill = BillFor(DayNumber);
        if (bill == null || !bill.TryBuySupply()) return false;
        Balance = bill.Balance;
        Supplies++;
        return true;
    }

    public static void StartNextDay()
    {
        // 换日是唯一消耗时机，次日重开或连点不会重复扣除。
        if (lastCompleted != DayNumber) return;
        IsHealthy = Supplies > 0;
        if (IsHealthy) Supplies--;
        else HasLostHealth = true;
        DayNumber++;
    }

    public static void SkipToSecondDayForTesting()
    {
        if (DayNumber == 1 && lastCompleted == 0) DayNumber = 2;
    }

    // 最近的首位普通访客只用来避免马上重复，不影响任何局的得分。
    public static string PreviousName(string day)
    {
        previousNames.TryGetValue(day, out string previous);
        return previous;
    }

    public static void RememberName(string day, string name)
    {
        previousNames[day] = name;
    }
}
