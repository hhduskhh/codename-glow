using System.Collections.Generic;
using UnityEngine;

// 场景切换时只保存这一局已经办完的记录，不保留游戏物体或临时证件。
public static class WorkdayProgress
{
    private static readonly List<InspectionRecord> completedDay = new List<InspectionRecord>();
    private static readonly Dictionary<string, string> previousNames = new Dictionary<string, string>();
    public static IReadOnlyList<InspectionRecord> CompletedDay => completedDay;
    public static int DayNumber { get; private set; } = 1;
    public static string CompletedDate { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        previousNames.Clear();
        NewGame();
    }

    public static void NewGame()
    {
        completedDay.Clear();
        CompletedDate = "";
        DayNumber = 1;
    }

    public static void GoHome(string date, IReadOnlyList<InspectionRecord> records)
    {
        completedDay.Clear();
        completedDay.AddRange(records);
        CompletedDate = date;
    }

    public static void StartNextDay()
    {
        DayNumber++;
    }

    // 最近的首位普通访客只用来避免马上重复，不影响任何局的得分。
    public static string PreviousName(string day)
    {
        previousNames.TryGetValue(day, out string previous);
        return previous;
    }

    public static void RememberName(string day, string name)
    {
        previousNames[day] = name;
    }
}
