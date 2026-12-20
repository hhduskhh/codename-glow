using System.Collections.Generic;

// 从本班台账生成一次统计。回家和结算共用算法，各自决定文字排版。
public class WorkdaySummary
{
    // 暂用一分一元，工资只从已办理的记录计算。
    public const int PayPerPoint = 1;
    public const int SupplyPrice = 3;
    public int OpeningBalance { get; }
    public int Income => System.Math.Max(0, TotalScore) * PayPerPoint;
    public int Spending { get; private set; }
    public int Balance => OpeningBalance + Income - Spending;

    public bool TryBuySupply()
    {
        if (Balance < SupplyPrice) return false;
        Spending += SupplyPrice;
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
            AuditPenalty += record.AuditPenalty;
        }
        TotalScore -= AuditPenalty;
    }
}
