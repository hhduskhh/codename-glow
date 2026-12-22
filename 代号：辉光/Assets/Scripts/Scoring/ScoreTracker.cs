using System.Collections.Generic;
using UnityEngine;

public class ScoreTracker : MonoBehaviour
{
    private readonly List<InspectionRecord> records = new List<InspectionRecord>();
    public IReadOnlyList<InspectionRecord> Records => records;

    public void ClearRecords()
    {
        records.Clear();
    }

    public void RecordDecision(string workdayId, VisitorData visitor, InspectionDecision decision,
        InspectionResult standard, bool hasScanned = false)
    {
        // 同一班的访客编号唯一。即使重复收到处置事件，也以第一笔为准。
        foreach (InspectionRecord previous in records)
        {
            if (previous.visitorId == visitor.visitorId && !string.IsNullOrEmpty(visitor.visitorId)) return;
        }

        // 记录当时的结论，结算时直接汇总，不重新核验已离场的访客。
        InspectionRecord record = new InspectionRecord();
        record.workdayId = workdayId;
        record.visitorId = visitor.visitorId;
        record.visitorName = visitor.visitorName;
        record.storyGroup = visitor.storyGroup;
        record.attacksAfterHome = standard.shouldReport && visitor.storyVisit?.AttacksAtHome(decision) == true;
        record.portrait = visitor.frontPortrait;
        if (record.portrait == null) record.portrait = visitor.appearance;
        record.decision = decision;
        record.expectedDecision = standard.ExpectedDecision;
        record.documentsValid = standard.documentsValid;
        record.shouldReport = standard.shouldReport;
        record.reasons = FormatReasons(standard);
        record.missedInfrared = standard.needsInfraredScan && !hasScanned && decision == InspectionDecision.Approve;
        record.isCorrect = decision == record.expectedDecision && !record.missedInfrared;
        record.scoreChange = record.isCorrect ? 1 : 0;
        if (record.missedInfrared)
        {
            record.scoreChange = -1;
            record.reasons = record.reasons.TrimEnd('。') + "；未用红外扫描夹层就放行。";
        }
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
        if (result.shouldReport && !string.IsNullOrEmpty(result.reportReason))
            parts.Add(result.reportReason);
        return string.Join("；", parts) + "。";
    }
}
