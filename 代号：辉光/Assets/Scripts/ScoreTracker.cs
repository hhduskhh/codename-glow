using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InspectionRecord
{
    public string visitorId;
    public string visitorName;
    public string workdayId;
    public bool playerApproved;
    public bool shouldApprove;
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

    public void RecordDecision(string workdayId, VisitorData visitor, bool playerApproved, InspectionResult standard)
    {
        // 记录当时的结论，结算时直接汇总，不重新核验已离场的访客。
        InspectionRecord record = new InspectionRecord();
        record.workdayId = workdayId;
        record.visitorId = visitor.visitorId;
        record.visitorName = visitor.visitorName;
        record.playerApproved = playerApproved;
        record.shouldApprove = standard.shouldApprove;
        record.reasons = standard.reasons.Count > 0 ? string.Join("；", standard.reasons) : "证件符合通行要求";
        record.isCorrect = playerApproved == standard.shouldApprove;
        record.scoreChange = record.isCorrect ? 1 : 0;
        records.Add(record);
    }
}
