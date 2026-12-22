using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static PlayCheckTools;
using Object = UnityEngine.Object;

// 在同一局依次放行、拒绝和上报。前两次必须从死亡界面重开第四天。
[InitializeOnLoad]
public static class RelativeCheck
{
    private const string Key = "Glow.RelativeCheck";
    private static int route;
    private static int frame;
    private static DialogueLine previous;
    private static float wait;
    private static float arrived;
    private static double deadline;
    private static bool scanned;
    private static bool started;
    private static bool settled;
    private static bool black;
    private static bool restarting;
    private static int lines;

    static RelativeCheck() { EditorApplication.update += Tick; }

    public static void Run()
    {
        StageTenProperties.Run();
        SessionState.SetBool(Key, true);
        QuickPlay.StepSeconds = 0.04f;
        QuickPlay.Start(QuickPlay.Mode.Automatic);
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || frame == Time.frameCount) return;
        frame = Time.frameCount;
        try
        {
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 180;
            Require(EditorApplication.timeSinceStartup < deadline, "超时 " + QuickPlay.Status);
            if (Time.unscaledTime < wait) return;
            Step();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(1);
        }
    }

    private static void Step()
    {
        if (!started)
        {
            started = true;
            for (int i = 1; i <= 3; i++)
            {
                WorkdayProgress.GoHome("2026-01-0" + i, Array.Empty<InspectionRecord>());
                WorkdayProgress.StartNextDay();
            }
            SceneManager.LoadScene("CheckPoint");
            return;
        }
        if (StoryTransition.Current != null)
        {
            StoryTransition.Current.Advance();
            return;
        }
        string scene = SceneManager.GetActiveScene().name;
        if (restarting)
        {
            if (GameObject.Find("RestartGame") != null) return;
            restarting = false;
        }
        if (GameObject.Find("RestartGame") != null)
        {
            Require(route == 0 && black && scene == "Home" || route == 1 && scene == "CheckPoint", "袭击时机错误");
            Require(WorkdayProgress.BillFor(4) == null && WorkdayProgress.DayNumber == 4, "错误保存进度");
            CaptureAttack("death" + route);
            Click("RestartGame");
            restarting = true;
            route++;
            scanned = settled = false;
            return;
        }
        if (GameObject.Find("Attack") != null)
        {
            if (route == 0 && !black)
            {
                float elapsed = Time.unscaledTime - arrived;
                Debug.Log("FR blackout " + elapsed);
                Require(elapsed >= 1.4f && elapsed <= 2f, "回家显示时间异常");
                black = true;
                CaptureAttack("black");
            }
            return;
        }
        if (scene == "Home" && route == 0)
        {
            if (arrived == 0)
            {
                arrived = Time.unscaledTime;
                StageFiveEvidence.Capture("home", "Logs/Relative", "NextDayButton");
                Click("NextDayButton");
            }
            return;
        }
        if (scene == "CheckPoint" && WorkdayProgress.DayNumber == 5)
        {
            Require(route == 2 && WorkdayProgress.RecordsFor(4).Count == 7, "上报后换日错误");
            Debug.Log("RELATIVE PASS lines=" + lines);
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(0);
            return;
        }
        if (scene == "CheckPoint")
        {
            if (GameObject.Find("SettlementPanel") != null && !settled)
            {
                var records = Object.FindObjectOfType<ScoreTracker>().Records;
                Require(records.Count == 7 && records[4].attacksAfterHome == (route == 0), "结算记录错误");
                Require(records[4].reasons.Contains("包裹里的肉仍有余温") &&
                    !records[4].reasons.Contains("身体异常"), "上报依据与红外线索矛盾");
                settled = true;
                wait = Time.unscaledTime + 0.5f;
                return;
            }
            if (GameObject.Find("SettlementPanel") != null)
            {
                foreach (LedgerRow row in Object.FindObjectsOfType<LedgerRow>())
                {
                    foreach (var body in row.GetComponentsInChildren<TMPro.TMP_Text>())
                    {
                        body.ForceMeshUpdate();
                        Require(!body.isTextOverflowing && !body.isTextTruncated, "结算文字溢出 " + body.text);
                        if (route == 0) Require(!body.text.Contains("放走伪人"), "结算提前泄露身份");
                    }
                }
                StageFiveEvidence.Capture("ledger" + route, "Logs/Relative", "GoHomeButton");
                Click("GoHomeButton");
                return;
            }
            var dialogue = Object.FindObjectOfType<DialogueController>();
            var line = dialogue.CurrentLine;
            if (line != null && previous != line)
            {
                previous = line;
                CheckBubbles(line);
                lines++;
                Debug.Log("FR LINE " + route + " " + line.speaker + " " + line.text);
                wait = Time.unscaledTime + 0.03f;
                if (Object.FindObjectOfType<VisitorSpawner>().Current?.storyGroup == "Faker_Relative")
                    wait = Time.unscaledTime + 0.2f;
                return;
            }
            var visitor = Object.FindObjectOfType<VisitorSpawner>().Current;
            if (visitor != null && visitor.storyGroup == "Faker_Relative" && line != null)
            {
                Require(visitor.identityCard.photo != null, "秋巳缺证件照");
                if (route == 1 && !scanned && line.sequence == 12)
                {
                    Click("InfraredButton");
                    scanned = true;
                }
                if (line != previousCapture)
                {
                    previousCapture = line;
                    string shot = "line" + route + "-" + lines;
                    if (line.text.Contains("温热")) shot = "infrared" + route;
                    if (line.text.Contains("行，我等着")) shot = "approved";
                    if (line.text.Contains("吃罚酒")) shot = "angry";
                    if (line.text.Contains("往嘴里塞肉")) shot = "revealed";
                    if (line.text.Contains("我啊，当然")) shot = "rejected";
                    if (line.text.Contains("已上报")) shot = "reported";
                    if (line.text.Contains("亲的嘛") || line.text.Contains("一根脑筋")) shot = "normal";
                    StageFiveEvidence.Capture(shot, "Logs/Relative", "ApproveButton");
                }
                if (Object.FindObjectOfType<InspectionController>().QuickPlayResult != null)
                {
                    if (!scanned)
                    {
                        scanned = true;
                        Click("InfraredButton");
                        return;
                    }
                    var label = GameObject.Find("ScreenLabel").GetComponent<TMPro.TMP_Text>();
                    Require(!label.text.Contains("两处热源") && label.text.Contains("肉类"), "红外提前泄露身份");
                    Require(line.text.Contains("温热"), "没有包裹提示");
                    Click(new[] {"ApproveButton","RejectButton","ReportButton"}[route]);
                    return;
                }
            }
        }
        QuickPlay.Tick();
    }

    private static DialogueLine previousCapture;

    private static void CaptureAttack(string name)
    {
        var canvas = GameObject.Find("Attack");
        if (canvas.GetComponent<UnityEngine.UI.CanvasScaler>() == null)
            canvas.AddComponent<UnityEngine.UI.CanvasScaler>();
        StageFiveEvidence.Capture(name, "Logs/Relative", "Shade");
    }
}
