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
