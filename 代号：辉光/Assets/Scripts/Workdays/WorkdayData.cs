using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Workday", menuName = "辉光/工作日")]
public class WorkdayData : ScriptableObject
{
    public string workdayId = "第 1 关";
    public DocumentRules rules;
    [Tooltip("正常开工按案例库抽取。留空时按下面的固定名单逐人复查。")]
    public VisitorCaseLibrary caseLibrary;
    public VisitorData[] visitors;
    [Tooltip("第二天起由这里连接下一班。最后一天留空。")]
    public WorkdayData nextWorkday;
    [Tooltip("开场安排督察教学，并占当天第一个出场名次。")]
    public bool hasSupervisorTutorial = true;
    [Tooltip("收班前抽查本班一条已办记录。空台账直接结算。")]
    public bool auditAtClosing;
    [Tooltip("终章抽查概率。第二天演示固定抽查，沿用 auditAtClosing。")]
    [Range(0, 1)] public float finalAuditChance;
    [Min(0)] public int finalAuditPenalty;
    [Tooltip("本班新增条例。每项是督察说的一句，访客进场前播完。")]
    [TextArea] public string[] briefing;
    [Min(1f)] public float durationSeconds = 60f;
    [Range(0, 23)] public int startHour = 8;
    [Range(1, 24)] public int endHour = 18;

    public bool HasFinalAudit => finalAuditChance > 0;

    public InspectionRecord DrawAudit(IReadOnlyList<InspectionRecord> records, float roll, int index)
    {
        if (index < 0 || index >= records.Count) return null;
        if (!auditAtClosing && (!HasFinalAudit || (finalAuditChance < 1f && roll >= finalAuditChance)))
            return null;
        return records[index];
    }
}
