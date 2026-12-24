using System.Collections.Generic;
using UnityEngine;

public enum CollectibleKind { None, MilkFrogBadge, PenguinSticker, LornTeaGift }
public enum PenguinStickerVariant { None = -1, Cyan, Yellow, Pink }

// 场景切换时只保存这一局已经办完的记录，不保留游戏物体或临时证件。
public static class WorkdayProgress
{
    // 每天只在回家时保存一次。当天预览随检查站场景一起销毁。
    private static readonly Dictionary<int, InspectionRecord[]> history = new Dictionary<int, InspectionRecord[]>();
    private static readonly Dictionary<int, WorkdaySummary> bills = new Dictionary<int, WorkdaySummary>();
    public static int ConfirmedScore { get; private set; }
    public static int Balance { get; private set; }
    public static int FoodStock { get; private set; }
    public static int WaterStock { get; private set; }
    public static int MedicineStock { get; private set; }
    // 0 正常、1 饥饿/口渴、2 饥荒/脱水，食物与饮水各自独立。
    public static int Hunger { get; private set; }
    public static int Thirst { get; private set; }
    public static bool IsSick { get; private set; }
    public static bool IsHealthy => Hunger == 0 && Thirst == 0 && !IsSick;
    public static bool HasLostHealth { get; private set; }
    public static string NightEventText { get; private set; }
    private static int lastCompleted;
    private static int preparedNight;
    private static System.Random nightRandom;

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

    // 周边按首次获得顺序保存，同种周边一局只出现一次；领取与再次检视是分开的状态。
    private static readonly List<CollectibleKind> collectibleOrder = new List<CollectibleKind>();
    private static readonly HashSet<CollectibleKind> collectedItems = new HashSet<CollectibleKind>();
    private static readonly System.Random collectibleRandom = new System.Random();
    public static IReadOnlyList<CollectibleKind> CollectibleOrder => collectibleOrder;
    public static PenguinStickerVariant PenguinStickerStyle { get; private set; } = PenguinStickerVariant.None;

    public static bool IsCollectibleAvailable(CollectibleKind kind) =>
        collectibleOrder.Contains(kind) && !collectedItems.Contains(kind);
    public static bool IsCollectibleCollected(CollectibleKind kind) => collectedItems.Contains(kind);
    // 茶盒使用独立的铁盘，不占据奶蛙和企鹅的桌面取得顺序。
    public static int CollectibleDeskIndex(CollectibleKind kind)
    {
        if (kind == CollectibleKind.LornTeaGift) return -1;
        int index = 0;
        foreach (CollectibleKind item in collectibleOrder)
        {
            if (item == CollectibleKind.LornTeaGift) continue;
            if (item == kind) return index;
            index++;
        }
        return -1;
    }

    public static bool TryDropCollectible(CollectibleKind kind)
    {
        if ((kind != CollectibleKind.MilkFrogBadge && kind != CollectibleKind.PenguinSticker &&
            kind != CollectibleKind.LornTeaGift) || collectibleOrder.Contains(kind)) return false;
        // 仅首次掉落时从三款中抽一款，之后换日与重新查看只使用已经记录的款式。
        if (kind == CollectibleKind.PenguinSticker)
            PenguinStickerStyle = (PenguinStickerVariant)collectibleRandom.Next(3);
        collectibleOrder.Add(kind);
        return true;
    }

    public static bool TryCollectCollectible(CollectibleKind kind)
    {
        if (!IsCollectibleAvailable(kind)) return false;
        return collectedItems.Add(kind);
    }

    // 保留原奶蛙进度接口，既有验收和剧情不需要跟着调整。
    public static bool MilkFrogBadgeAvailable => IsCollectibleAvailable(CollectibleKind.MilkFrogBadge);
    public static bool MilkFrogBadgeCollected => IsCollectibleCollected(CollectibleKind.MilkFrogBadge);
    public static bool TryDropMilkFrogBadge() => TryDropCollectible(CollectibleKind.MilkFrogBadge);
    public static bool TryCollectMilkFrogBadge() => TryCollectCollectible(CollectibleKind.MilkFrogBadge);

    public static bool PenguinStickerAvailable => IsCollectibleAvailable(CollectibleKind.PenguinSticker);
    public static bool PenguinStickerCollected => IsCollectibleCollected(CollectibleKind.PenguinSticker);
    public static bool LornTeaGiftAvailable => IsCollectibleAvailable(CollectibleKind.LornTeaGift);
    public static bool LornTeaGiftCollected => IsCollectibleCollected(CollectibleKind.LornTeaGift);

    public static void NewGame()
    {
        ClearAttackNight();
        history.Clear();
        bills.Clear();
        lastCompleted = ConfirmedScore = Balance = 0;
        FoodStock = WaterStock = MedicineStock = 0;
        Hunger = Thirst = 0;
        IsSick = HasLostHealth = false;
        NightEventText = "";
        preparedNight = 0;
        nightRandom = new System.Random();
        CompletedDate = "";
        DayNumber = 1;
        DaughterEntered = false;
        MotherEntered = false;
        HasMaleLoverEntered = false;
        HasMerchantBlackCard = false;
        collectibleOrder.Clear();
        collectedItems.Clear();
        PenguinStickerStyle = PenguinStickerVariant.None;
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

    public static int StockFor(FamilySupply supply)
    {
        switch (supply)
        {
            case FamilySupply.Food: return FoodStock;
            case FamilySupply.Water: return WaterStock;
            case FamilySupply.Medicine: return MedicineStock;
            default: throw new System.ArgumentOutOfRangeException(nameof(supply));
        }
    }

    // 到家时仅掷一次独立的夜间事件；打开商店、重绘界面或再次加载家中都不会重掷。
    public static void PrepareNight(float illnessChance)
    {
        if (lastCompleted != DayNumber || DayNumber >= 6 || preparedNight == DayNumber) return;
        preparedNight = DayNumber;
        NightEventText = IsSick ? "家人仍不适，可用药。" : "";
        if (DayNumber >= 2 && !IsSick && nightRandom.NextDouble() < Mathf.Clamp01(illnessChance))
        {
            IsSick = true;
            HasLostHealth = true;
            NightEventText = "家人突然发烧，可用药。";
        }
    }

    public static bool BuySupply(FamilySupply supply)
    {
        if (lastCompleted != DayNumber || DayNumber >= 6) return false;
        WorkdaySummary bill = BillFor(DayNumber);
        if (bill == null || !bill.TryBuySupply(supply)) return false;
        Balance = bill.Balance;
        switch (supply)
        {
            case FamilySupply.Food: FoodStock++; break;
            case FamilySupply.Water: WaterStock++; break;
            case FamilySupply.Medicine: MedicineStock++; break;
        }
        return true;
    }

    public static bool UseMedicine()
    {
        if (lastCompleted != DayNumber || DayNumber >= 6 || !IsSick || MedicineStock == 0) return false;
        MedicineStock--;
        IsSick = false;
        NightEventText = "家人服药后好转。";
        return true;
    }

    public static bool StartNextDay()
    {
        // 换日是唯一自动消耗食物和水的时机；重复调用、末日均不会多消耗。
        if (lastCompleted != DayNumber || DayNumber >= 6) return false;
        if (FoodStock > 0)
        {
            FoodStock--;
            Hunger = Mathf.Max(0, Hunger - 1);
        }
        else Hunger = Mathf.Min(2, Hunger + 1);
        if (WaterStock > 0)
        {
            WaterStock--;
            Thirst = Mathf.Max(0, Thirst - 1);
        }
        else Thirst = Mathf.Min(2, Thirst + 1);
        if (!IsHealthy) HasLostHealth = true;
        DayNumber++;
        return true;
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
