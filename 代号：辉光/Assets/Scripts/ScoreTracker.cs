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
        record.reasons = standard.reasons.Count > 0 ? string.Join("；", standard.reasons) : "证件符合通行要求";
        if (record.shouldReport) record.reasons += "；红外观察到身体异常";
        record.isCorrect = decision == record.expectedDecision;
        record.scoreChange = record.isCorrect ? 1 : 0;
        records.Add(record);
    }
}
