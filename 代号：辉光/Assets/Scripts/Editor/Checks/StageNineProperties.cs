using System;
using UnityEditor;
using UnityEngine;
using static PlayCheckTools;

public static class StageNineProperties
{
    public static void Run()
    {
        DialogueProperties.Run();
        var table = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(ProjectPaths.Dialogue);
        foreach (var line in table.FindLines("D1S"))
        {
            if (line.text.Contains("上报")) Require(line.text.Contains("明天"), "第一天误导玩家立即上报");
        }
        CheckDecisions();
        CheckBills();
        CheckFamily();
        WorkdayProgress.NewGame();
        Debug.Log("NINE PROPERTY PASS");
    }

    private static void CheckDecisions()
    {
        var host = new GameObject("临时计分");
        var tracker = host.AddComponent<ScoreTracker>();
        var visitor = ScriptableObject.CreateInstance<VisitorData>();
        visitor.visitorId = "same";
        var choices = new[] { InspectionDecision.Approve, InspectionDecision.Reject, InspectionDecision.Report };
        string[,] outcomes = {
            { "正确放行", "误拒", "误报" },
            { "误放", "正确拒绝", "误报" },
            { "放走伪人", "拦下但漏报", "正确上报" }
        };
        try
        {
            for (int expected = 0; expected < 3; expected++)
            for (int actual = 0; actual < 3; actual++)
            for (int clicks = 1; clicks <= 12; clicks++)
            {
                tracker.ClearRecords();
                var answer = new InspectionResult { documentsValid = expected == 0, shouldReport = expected == 2 };
                if (expected != 0)
                {
                    answer.AddReason(InspectionReason.WrongStamp, "假章");
                    answer.AddReason(InspectionReason.Expired, "过期");
                }
                for (int i = 0; i < clicks; i++)
                    tracker.RecordDecision("day", visitor, choices[(actual + i) % 3], answer);
                var row = tracker.Records[0];
                Require(tracker.Records.Count == 1 && row.Outcome() == outcomes[expected, actual], "重复处置或分类错误");
                Require(row.scoreChange == (expected == actual ? 1 : 0), "分值错误");
                if (expected != 0) Require(row.reasons.Contains("假章；过期"), "遗漏证件依据");
                Require(row.reasons.Contains("红外") == answer.shouldReport, "红外依据错误");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(visitor);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void CheckBills()
    {
        for (int count = 0; count <= 7; count++)
        for (int correct = 0; correct <= count; correct++)
        for (int clicks = 0; clicks <= 8; clicks++)
        {
            WorkdayProgress.NewGame();
            var rows = new InspectionRecord[count];
            for (int i = 0; i < count; i++)
                rows[i] = new InspectionRecord { isCorrect = i < correct, scoreChange = i < correct ? 1 : 0 };
            for (int i = 0; i <= clicks; i++)
            {
                var preview = WorkdayProgress.Preview(rows);
                Require(preview.Income == correct && WorkdayProgress.Balance == 0, "预览提前发钱");
            }
            WorkdayProgress.GoHome("one", rows);
            for (int i = 0; i < clicks; i++)
            {
                if (WorkdayProgress.Balance >= WorkdaySummary.FoodPrice + WorkdaySummary.WaterPrice)
                {
                    Require(WorkdayProgress.BuySupply(FamilySupply.Food), "食物购买");
                    Require(WorkdayProgress.BuySupply(FamilySupply.Water), "饮水购买");
                }
                WorkdayProgress.GoHome("one", rows);
            }
            int bought = Math.Min(correct / 3, clicks);
            Require(WorkdayProgress.FoodStock == bought && WorkdayProgress.WaterStock == bought &&
                WorkdayProgress.MedicineStock == 0 && WorkdayProgress.Balance == correct - bought * 3 &&
                WorkdayProgress.BillFor(1).Spending == bought * 3 && WorkdayProgress.ConfirmedScore == correct, "账目不符");
            for (int i = 0; i <= clicks; i++) WorkdayProgress.StartNextDay();
            Require(WorkdayProgress.DayNumber == 2 && WorkdayProgress.FoodStock == Math.Max(0, bought - 1)
                && WorkdayProgress.WaterStock == Math.Max(0, bought - 1)
                && WorkdayProgress.IsHealthy == (bought > 0), "连点重复过夜");
        }
    }

    private static void CheckFamily()
    {
        foreach (InspectionDecision girl in Enum.GetValues(typeof(InspectionDecision)))
        foreach (InspectionDecision mother in Enum.GetValues(typeof(InspectionDecision)))
        for (int retries = 0; retries <= 6; retries++)
        {
            WorkdayProgress.NewGame();
            WorkdayProgress.GoHome("one", Array.Empty<InspectionRecord>());
            WorkdayProgress.StartNextDay();
            WorkdayProgress.GoHome("two", new[] { new InspectionRecord { storyGroup = "Girl", decision = girl } });
            WorkdayProgress.StartNextDay();
            for (int i = 0; i < retries; i++)
            {
                WorkdayProgress.Preview(new[] { new InspectionRecord { storyGroup = "Family_Mother", decision = InspectionDecision.Approve } });
                Require(!WorkdayProgress.MotherEntered && WorkdayProgress.RecordsFor(3).Count == 0, "重开污染剧情");
            }
            WorkdayProgress.GoHome("three", new[] { new InspectionRecord { storyGroup = "Family_Mother", decision = mother } });
            WorkdayProgress.StartNextDay();
            bool entered = girl == InspectionDecision.Approve;
            Require(WorkdayProgress.DaughterEntered == entered && WorkdayProgress.RecordsFor(2)[0].decision == girl &&
                WorkdayProgress.MotherEntered == (entered && mother == InspectionDecision.Approve), "母女进城记录不符");
        }
    }
}
