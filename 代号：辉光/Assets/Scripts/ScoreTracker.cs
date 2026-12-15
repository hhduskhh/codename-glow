using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InspectionRecord
{
    public string visitorId;
    public string visitorName;
    public string workdayId;
    public InspectionDecision decision;
    public InspectionDecision expectedDecision;
    public bool documentsValid;
    public bool shouldReport;
    public string reasons;
    public bool isCorrect;
    public int scoreChange;

    // 抽查和收班引用同一行记录，避免两处显示不同的判定。
    public string DecisionSummary()
    {
        return "你选择" + DecisionText(decision) + "，应" + DecisionText(expectedDecision) + "。";
    }

    public static string DecisionText(InspectionDecision decision)
    {
        if (decision == InspectionDecision.Report) return "上报";
        return decision == InspectionDecision.Approve ? "放行" : "拒绝";
    }
}

public class ScoreTracker : MonoBehaviour
{
    private readonly List<InspectionRecord> records = new List<InspectionRecord>();
    public IReadOnlyList<InspectionRecord> Records => records;

    public void ClearRecords()
    {
        records.Clear();
    }

    public void RecordDecision(string workdayId, VisitorData visitor, InspectionDecision decision, InspectionResult standard)
    {
        // 记录当时的结论，结算时直接汇总，不重新核验已离场的访客。
        InspectionRecord record = new InspectionRecord();
        record.workdayId = workdayId;
        record.visitorId = visitor.visitorId;
        record.visitorName = visitor.visitorName;
        record.decision = decision;
        record.expectedDecision = standard.ExpectedDecision;
        record.documentsValid = standard.documentsValid;
        record.shouldReport = standard.shouldReport;
        record.reasons = FormatReasons(standard);
        record.isCorrect = decision == record.expectedDecision;
        record.scoreChange = record.isCorrect ? 1 : 0;
        records.Add(record);
    }

    // 台账只在末尾加一次句号，避免把多条完整句直接用分号拼起来。
    public static string FormatReasons(InspectionResult result)
    {
        List<string> parts = new List<string>();
        foreach (string reason in result.reasons)
        {
            parts.Add(reason.TrimEnd('。'));
        }
        if (parts.Count == 0) parts.Add("证件符合通行要求");
        if (result.shouldReport) parts.Add("红外下可见身体异常");
        return string.Join("；", parts) + "。";
    }
}
