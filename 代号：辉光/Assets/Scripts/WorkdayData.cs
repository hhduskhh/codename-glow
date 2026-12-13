using UnityEngine;

[CreateAssetMenu(fileName = "Workday", menuName = "辉光/工作日")]
public class WorkdayData : ScriptableObject
{
    public string workdayId = "第 1 关";
    public DocumentRules rules;
    [Tooltip("正常开工按案例库抽取。留空时按下面的固定名单逐人复查。")]
    public VisitorCaseLibrary caseLibrary;
    public VisitorData[] visitors;
    [Min(1f)] public float durationSeconds = 60f;
    [Range(0, 23)] public int startHour = 8;
    [Range(1, 24)] public int endHour = 18;
}
