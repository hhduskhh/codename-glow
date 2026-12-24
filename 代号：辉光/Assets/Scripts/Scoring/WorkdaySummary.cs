using System.Collections.Generic;

public enum FamilySupply { Food, Water, Medicine }

// 从本班台账生成一次统计。回家和结算共用算法，各自决定文字排版。
public class WorkdaySummary
{
    // 暂用一分一元，工资只从已办理的记录计算。
    public const int PayPerPoint = 1;
    public const int FoodPrice = 2;
    public const int WaterPrice = 1;
    public const int MedicinePrice = 4;

    public static int PriceFor(FamilySupply supply)
    {
        switch (supply)
        {
            case FamilySupply.Food: return FoodPrice;
            case FamilySupply.Water: return WaterPrice;
            case FamilySupply.Medicine: return MedicinePrice;
            default: throw new System.ArgumentOutOfRangeException(nameof(supply));
        }
    }
    public int OpeningBalance { get; }
    public int Wages => System.Math.Max(0, TotalScore) * PayPerPoint;
    public int Bounty { get; }
    public int Income => Wages + Bounty;
    public int Spending { get; private set; }
    public int Balance => OpeningBalance + Income - Spending;

    public bool TryBuySupply(FamilySupply supply)
    {
        int price = PriceFor(supply);
        if (Balance < price) return false;
        Spending += price;
        return true;
    }

    public int Count { get; }
    public int Correct { get; }
    public int Incorrect => Count - Correct;
    public int TotalScore { get; }
    public int AuditPenalty { get; }

    public WorkdaySummary(IReadOnlyList<InspectionRecord> records, int openingBalance = 0)
    {
        OpeningBalance = openingBalance;
        Count = records.Count;
        foreach (InspectionRecord record in records)
        {
            if (record.isCorrect) Correct++;
            TotalScore += record.scoreChange;
            Bounty += record.bounty;
            AuditPenalty += record.AuditPenalty;
        }
        TotalScore -= AuditPenalty;
    }
}
