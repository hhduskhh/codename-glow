using System.Collections.Generic;

// 从本班台账生成一次统计。回家和结算共用算法，各自决定文字排版。
public class WorkdaySummary
{
    public int Count { get; }
    public int Correct { get; }
    public int Incorrect => Count - Correct;
    public int TotalScore { get; }

    public WorkdaySummary(IReadOnlyList<InspectionRecord> records)
    {
        Count = records.Count;
        foreach (InspectionRecord record in records)
        {
            if (record.isCorrect) Correct++;
            TotalScore += record.scoreChange;
        }
    }
}
