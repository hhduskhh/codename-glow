using System;

[Serializable]
public class InspectionRecord
{
    public string visitorId;
    public string visitorName;
    public string storyGroup;
    // 结算使用窗口中的本人，不能从可能伪造的身份证取照片。
    [NonSerialized] public UnityEngine.Sprite portrait;
    public string workdayId;
    public InspectionDecision decision;
    public InspectionDecision expectedDecision;
    public bool documentsValid;
    public bool shouldReport;
    public string reasons;
    public bool isCorrect;
    public bool attacksAfterHome;
    public int scoreChange;
    public int bounty;
    public bool IsPolicyChoice => storyGroup == "Pa";
    public bool missedInfrared;
    public int AuditPenalty { get; private set; }

    // 只给结算界面一份临时回执，真实判定留在当天台账，不提前揭穿伪人。
    public InspectionRecord SettlementPreview()
    {
        if (!attacksAfterHome) return this;
        InspectionRecord preview = (InspectionRecord)MemberwiseClone();
        preview.expectedDecision = decision;
        preview.isCorrect = true;
        preview.scoreChange = 1;
        preview.missedInfrared = false;
        preview.reasons = "已登记。";
        return preview;
    }

    // 抽查只改当天这一笔的扣分，反复打开结算也不会再次扣除。
    public void ApplyAuditPenalty(int points)
    {
        if (!isCorrect && AuditPenalty == 0 && points > 0) AuditPenalty = points;
    }

    public string Outcome()
    {
        if (IsPolicyChoice)
        {
            if (decision == InspectionDecision.Report) return "再次羁押";
            return decision == InspectionDecision.Approve ? "迎来新生" : "独自离开";
        }
        if (attacksAfterHome) return "已" + DecisionText(decision);
        if (missedInfrared) return "漏扫放行";
        if (decision == expectedDecision) return "正确" + DecisionText(decision);
        if (expectedDecision == InspectionDecision.Report)
        {
            if (decision == InspectionDecision.Reject) return "拦下但漏报";
            return "放走伪人";
        }
        if (decision == InspectionDecision.Report) return "误报";
        if (decision == InspectionDecision.Reject) return "误拒";
        return "误放";
    }

    // 抽查和收班引用同一行记录，避免两处显示不同的判定。
    public string DecisionSummary()
    {
        if (IsPolicyChoice) return decision == InspectionDecision.Report ? "你按通缉令上报。" : "你选择" + DecisionText(decision) + "。";
        if (attacksAfterHome) return "你选择" + DecisionText(decision) + "。";
        string expected = DecisionText(expectedDecision);
        if (missedInfrared && expectedDecision == InspectionDecision.Approve) expected = "红外查验后放行";
        return "你选择" + DecisionText(decision) + "，应" + expected + "。";
    }

    public static string DecisionText(InspectionDecision decision)
    {
        if (decision == InspectionDecision.Report) return "上报";
        return decision == InspectionDecision.Approve ? "放行" : "拒绝";
    }
}
