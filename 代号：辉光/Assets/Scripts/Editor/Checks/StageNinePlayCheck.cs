using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static PlayCheckTools;

// 从菜单开始，复用快速试玩的拖动、翻页、红外和按钮操作，使用正式工作日。
[InitializeOnLoad]
public static class StageNinePlayCheck
{
    private const string Active = "Glow.Nine";
    private static readonly int[] counts = { 0, 3, 7, 7, 7 };
    private static double deadline;
    private static int frame;
    private static float visibleSince = -1;
    private static string previous;
    private static int wrongRounds;
    private static bool replayedThird;
    private static bool replayedFourth;
    private static bool returned;
    private static bool sawFather;
    private static float captureFatherAt;
    private static DialogueLine lastLine;
    private static int purchases;
    private static int lines;

    static StageNinePlayCheck()
    {
        EditorApplication.update += Tick;
    }

    public static void Run()
    {
        StageNineProperties.Run();
        SessionState.SetBool(Active, true);
        QuickPlay.StepSeconds = 0.04f;
        QuickPlay.Start(QuickPlay.Mode.Automatic);
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || frame == Time.frameCount) return;
        frame = Time.frameCount;
        try
        {
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 240;
            Require(EditorApplication.timeSinceStartup < deadline, "试玩超时 " + QuickPlay.Status);
            Time.timeScale = 5;
            string scene = SceneManager.GetActiveScene().name;
            bool settled = GameObject.Find("SettlementPanel");
            int day = WorkdayProgress.DayNumber;
            string screen = scene + day + settled;
            if (screen != previous)
            {
                previous = screen;
                visibleSince = Time.time;
                Debug.Log("NINE " + screen);
            }
            if (returned && scene == "MainMenu")
            {
                Click("StartButton");
                return;
            }
            if (returned && scene == "CheckPoint" && day == 1)
            {
                Require(WorkdayProgress.ConfirmedScore == 0 && WorkdayProgress.Balance == 0 &&
                    WorkdayProgress.FoodStock == 0 && WorkdayProgress.WaterStock == 0 && WorkdayProgress.MedicineStock == 0 && WorkdayProgress.IsHealthy && !WorkdayProgress.HasLostHealth &&
                    !WorkdayProgress.MotherEntered && !WorkdayProgress.DaughterEntered && WorkdayProgress.RecordsFor(3).Count == 0, "开新局未清空");
                Debug.Log("NINE PASS lines=" + lines);
                EditorApplication.Exit(0);
                return;
            }
            if (scene == "Home" || settled)
            {
                if (Time.time - visibleSince < 1f) return;
                if (scene == "Home" && Time.time - visibleSince < 10f) return;
                if (scene == "Home")
                {
                    CheckHome(day);
                    int target = 0;
                    if (day == 1) target = 2;
                    if (day == 3) target = 4;
                    if (purchases < target)
                    {
                        if (!GameObject.Find("FamilyShopModal")) Click("BuySupplyButton");
                        else
                        {
                            Click(purchases % 2 == 0 ? "BuyFoodButton" : "BuyWaterButton");
                            purchases++;
                        }
                        return;
                    }
                    if (GameObject.Find("FamilyShopModal"))
                    {
                        Click("CloseShopButton");
                        return;
                    }
                    int[] balances = { 0, 0, 7, 8 };
                    Require(WorkdayProgress.Balance == balances[day], "余额错误");
                    purchases = 0;
                    StageFiveEvidence.Capture("home" + day, "Logs/Nine", "NextDayButton");
                    Click("NextDayButton");
                    return;
                }
                foreach (LedgerRow row in UnityEngine.Object.FindObjectsOfType<LedgerRow>())
                foreach (var label in row.GetComponentsInChildren<TMPro.TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Require(!label.isTextOverflowing && !label.isTextTruncated, "台账显示不全 " + label.text);
                }
                var records = UnityEngine.Object.FindObjectOfType<ScoreTracker>().Records;
                var summary = new WorkdaySummary(records);
                foreach (var row in records)
                    Debug.Log($"NINE {day} {row.visitorName} {row.storyGroup} {row.decision} {row.scoreChange} {row.reasons}");
                Debug.Log("NINE SCORE " + summary.TotalScore);
                if (day == 2 && wrongRounds < 2)
                {
                    Require(records.Count == 7 && summary.TotalScore == 0 && WorkdayProgress.Balance == 0 &&
                        !WorkdayProgress.DaughterEntered, "第二天全错或重开记账异常");
                    StageFiveEvidence.Capture("wrong" + wrongRounds, "Logs/Nine", "ApproveButton");
                    wrongRounds++;
                    Click("RestartDayButton");
                    return;
                }
                if (day >= 3)
                {
                    Require(WorkdayProgress.RecordsFor(1).Count == 3 && WorkdayProgress.RecordsFor(2).Count == 7 &&
                        WorkdayProgress.RecordsFor(2)[0].decision == InspectionDecision.Approve, "重开改写了前两天记录");
                }
                if (day == 3 && !replayedThird)
                {
                    Require(summary.TotalScore == 5 && WorkdayProgress.DaughterEntered && !WorkdayProgress.MotherEntered, "预览污染剧情");
                    StageFiveEvidence.Capture("retry", "Logs/Nine", "ApproveButton");
                    replayedThird = true;
                    Click("RestartDayButton");
                    return;
                }
                StageFiveEvidence.Capture("day" + day, "Logs/Nine", "ApproveButton");
                Require(summary.TotalScore == counts[day] && records.Count == counts[day], "人数或分数错误");
                // 正式版已接通第五天。这套旧检查仍在第四天返回主菜单，复查前四天的账目。
                Require(GameObject.Find("GoHomeButton") != null, "前四天应当可以回家");
                if (day < 4)
                {
                    var next = ButtonNamed("GoHomeButton").GetComponentInChildren<TMPro.TMP_Text>();
                    Require(next.text == "下一步" && !next.isTextOverflowing, "结算入口不正确");
                    Click("GoHomeButton");
                }
                else
                {
                    var preview = WorkdayProgress.Preview(records);
                    Require(WorkdayProgress.ConfirmedScore + preview.TotalScore == 21 && preview.Balance == 12, "末日累计分数或余额错误");
                    Require(sawFather && WorkdayProgress.ConfirmedScore == 17 && WorkdayProgress.Balance == 8 &&
                        WorkdayProgress.FoodStock == 1 && WorkdayProgress.WaterStock == 1 && WorkdayProgress.Hunger == 0 && WorkdayProgress.Thirst == 0 && WorkdayProgress.HasLostHealth, "末日状态错误");
                    if (!replayedFourth)
                    {
                        replayedFourth = true;
                        sawFather = false;
                        Click("RestartDayButton");
                    }
                    else
                    {
                        returned = true;
                        Click("MenuButton");
                    }
                }
                return;
            }
            if (scene == "CheckPoint")
            {
                // 等气泡的淡入动画结束，再保存同时能看清父亲和主角发言的画面。
                if (captureFatherAt > 0)
                {
                    if (Time.unscaledTime < captureFatherAt) return;
                    StageFiveEvidence.Capture("father", "Logs/Nine", "ApproveButton");
                    captureFatherAt = 0;
                }
                var line = UnityEngine.Object.FindObjectOfType<DialogueController>().CurrentLine;
                if (line != null && line != lastLine)
                {
                    lastLine = line;
                    lines++;
                    CheckBubbles(line);
                    Debug.Log("BUBBLE " + day + " " + line.speaker + " " + line.text);
                    if (day == 4 && line.text.Contains("两个人都在城里面"))
                    {
                        sawFather = true;
                        captureFatherAt = Time.unscaledTime + 0.3f;
                        return;
                    }
                    // 前两轮各选一个错误按钮，第三轮全对，合起来覆盖九种组合。
                    if (day == 2 && wrongRounds < 2 && line.condition == DialogueCondition.Decide &&
                        line.occasion != DialogueOccasion.Tutorial)
                    {
                        var answer = UnityEngine.Object.FindObjectOfType<InspectionController>().QuickPlayResult;
                        if (answer.ExpectedDecision == InspectionDecision.Approve)
                            Click(wrongRounds == 0 ? "RejectButton" : "ReportButton");
                        else if (answer.ExpectedDecision == InspectionDecision.Reject)
                            Click(wrongRounds == 0 ? "ReportButton" : "ApproveButton");
                        else
                            Click(wrongRounds == 0 ? "ApproveButton" : "RejectButton");
                        return;
                    }
                    if (day == 3 && !replayedThird && line.condition == DialogueCondition.Decide)
                    {
                        var visitor = UnityEngine.Object.FindObjectOfType<VisitorSpawner>().Current;
                        if (visitor.storyGroup == "Family_Mother" || visitor.storyGroup == "Frog")
                        {
                            Click("RejectButton");
                            return;
                        }
                    }
                }
            }
            QuickPlay.Tick();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void CheckHome(int day)
    {
        Require(!GameObject.Find("SettlementPanel"), "家中仍显示工作结算");
        var background = GameObject.Find("HomeBackground").GetComponent<UnityEngine.UI.Image>();
        Rect source = background.sprite.rect;
        Rect shown = background.rectTransform.rect;
        Rect canvas = ((RectTransform)background.transform.parent).rect;
        Require(Mathf.Abs(shown.width / shown.height - source.width / source.height) < 0.002f &&
            shown.width >= canvas.width - 1 && shown.height >= canvas.height - 1, "家中背景拉伸或未铺满");
        var balance = GameObject.Find("Balance").GetComponent<TMPro.TMP_Text>();
        int money = WorkdayProgress.Balance;
        Require(balance.text.Contains(">" + money + "</size>"), "余额没有跟随购买刷新");
        if (GameObject.Find("FamilyShopModal"))
        {
            Require(!ButtonNamed("NextDayButton").IsInteractable(), "商店打开时底层换日仍可选");
            Require(ButtonNamed("BuyFoodButton").IsInteractable() == (money >= WorkdaySummary.FoodPrice), "食物购买按钮状态");
            Require(ButtonNamed("BuyWaterButton").IsInteractable() == (money >= WorkdaySummary.WaterPrice), "水购买按钮状态");
            Require(ButtonNamed("BuyMedicineButton").IsInteractable() == (money >= WorkdaySummary.MedicinePrice), "药品购买按钮状态");
        }
        else
        {
            Require(GameObject.Find("FoodStock").GetComponent<TMPro.TMP_Text>().text.Contains(WorkdayProgress.FoodStock + "份"), "食物库存显示");
            Require(GameObject.Find("WaterStock").GetComponent<TMPro.TMP_Text>().text.Contains(WorkdayProgress.WaterStock + "份"), "水库存显示");
            Require(GameObject.Find("MedicineStock").GetComponent<TMPro.TMP_Text>().text.Contains(WorkdayProgress.MedicineStock + "盒"), "药品库存显示");
            if (purchases == 0) StageFiveEvidence.Capture("before" + day, "Logs/Nine", "NextDayButton");
        }
        foreach (var label in UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>())
        {
            label.ForceMeshUpdate();
            Require(!label.isTextOverflowing && !label.isTextTruncated, "家中文字溢出 " + label.text);
        }
    }
}
