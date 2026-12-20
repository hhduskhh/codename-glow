using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static PlayCheckTools;

// 自动运行时复查阶段八的旧名单，手动预览使用当前的第二天名单。
[InitializeOnLoad]
public static class StageEightPlayCheck
{
    private const string Active = "Glow.StageEight";
    private const string Automatic = "Glow.StageEight.Automatic";
    private static DialogueDatabase table;
    private static int round;
    private static int visits;
    private static int ExpectedVisits => round == 3 ? 3 : 6;
    private static int responses;
    private static int auditLines;
    private static int page;
    private static int lastFrame;
    private static double deadline;
    private static bool loading;
    private static bool leaving;
    private static InspectionRecord sampled;
    private static string pending;
    private static WorkdayData day;

    static StageEightPlayCheck()
    {
        SceneManager.sceneLoaded += Prepare;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += ClearPreview;
    }

    private static void ClearPreview(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        SessionState.EraseBool(Active);
        SessionState.EraseBool(Automatic);
    }

    // 直接从第二天开始，不修改正式的开局设置。
    [MenuItem("Tools/辉光/阶段八第二天试玩")]
    public static void Preview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != "CheckPoint")
        {
            Debug.LogWarning("请先打开 Assets/Scenes/CheckPoint.unity 再开始第二天试玩");
            return;
        }
        round = 0;
        SessionState.SetBool(Active, true);
        EditorApplication.EnterPlaymode();
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ProjectPaths.Checkpoint);
        SessionState.SetBool(Automatic, true);
        Preview();
    }

    private static void Prepare(Scene scene, LoadSceneMode mode)
    {
        if (!SessionState.GetBool(Active, false) || scene.name != "CheckPoint") return;
        try
        {
            loading = false;
            visits = responses = auditLines = page = 0;
            pending = null;
            sampled = null;
            leaving = false;
            var work = new SerializedObject(Object.FindObjectOfType<WorkdayController>());
            work.FindProperty("testSecondWorkday").boolValue = true;
            var reference = work.FindProperty("secondWorkday");
            bool automatic = SessionState.GetBool(Automatic, false);
            if (automatic && day != null && !EditorUtility.IsPersistent(day))
            {
                Object.Destroy(day.caseLibrary);
                Object.Destroy(day);
            }
            day = (WorkdayData)reference.objectReferenceValue;
            table = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(ProjectPaths.Dialogue);
            if (automatic)
            {
                day = StageSixProperties.CreateFixture(day, false);
                reference.objectReferenceValue = day;
                // 这套检查核对旧名单的固定动作。正式场景后来增加了逐句表情，旧副本继续用它自己的姿势。
                var view = new SerializedObject(Object.FindObjectOfType<VisitorView>());
                view.FindProperty("expressions").ClearArray();
                view.ApplyModifiedPropertiesWithoutUndo();
                if (round == 3)
                {
                    day.durationSeconds = 1f;
                    CheckOrder();
                    day.caseLibrary.storyVisits[1].afterRegular = 3;
                }
            }
            work.ApplyModifiedPropertiesWithoutUndo();
        }
        catch (Exception error) { Fail(error); }
    }

    private static void CheckOrder()
    {
        // 覆盖相邻、夹在队伍中间、最后到场。即使更改姓名，仍按组名识别剧情。
        StoryVisit second = day.caseLibrary.storyVisits[1];
        for (int position = 0; position <= 4; position++)
        {
            second.afterRegular = position;
            for (int seed = 0; seed < 32; seed++)
            {
                using (var batch = new VisitorQueue(day, seed))
                {
                    var queue = batch.Create("");
                    Require(queue.Length == 6 && queue[0].storyGroup == "Girl" &&
                        queue[position + 1].storyGroup == "Frog", "剧情位置被打乱");
                    for (int i = 1; i < queue.Length; i++)
                    {
                        if (i == position + 1) continue;
                        Require(string.IsNullOrEmpty(queue[i].storyGroup), "剧情重复");
                        foreach (StoryVisit story in day.caseLibrary.storyVisits)
                        {
                            Require(queue[i].frontPortrait != story.appearance.frontPortrait &&
                                queue[i].backPlaceholder != story.appearance.backPlaceholder, "普通访客冒用剧情角色外貌");
                        }
                    }
                }
            }
        }
        second.afterRegular = 0;
        Debug.Log("GLOW EIGHT ORDER PASS positions=5 seeds=32");
    }

    private static void Fail(Exception error)
    {
        SessionState.SetBool(Active, false);
        Debug.LogException(error);
        if (SessionState.GetBool(Automatic, false)) EditorApplication.Exit(1);
        else EditorApplication.ExitPlaymode();
    }

    private static void Capture(string name)
    {
        StageFiveEvidence.Capture((round + 1) + "-" + name, "Logs/StageEight/Official", "ApproveButton");
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Automatic, false) || !EditorApplication.isPlaying) return;
        if (!SessionState.GetBool(Active, false)) return;
        try
        {
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 150;
            Require(EditorApplication.timeSinceStartup < deadline, "阶段八试玩超时");
            if (loading || Time.frameCount <= lastFrame + 1) return;
            lastFrame = Time.frameCount;
            var scores = Object.FindObjectOfType<ScoreTracker>();
            Require(scores.Records.Count == visits, "重复计分、重开未清空或抽查计分");
            if (GameObject.Find("SettlementPanel"))
            {
                Require(visits == ExpectedVisits && responses == 2 && auditLines == 3 && pending == null, "跳过或重复剧情");
                int correct = 0;
                foreach (var record in scores.Records)
                {
                    if (record.isCorrect) correct++;
                    Require(record.scoreChange == (record.isCorrect ? 1 : 0), "抽查改变了记录分数");
                }
                string summary = $"正确 {correct}　错误 {visits - correct}　总分 {correct}";
                var results = GameObject.Find("ResultReasonText").GetComponent<TMP_Text>();
                Require(results.text.StartsWith(summary) && !results.isTextOverflowing, "抽查后总分错误或结算内容溢出");
                Capture("settlement");
                Debug.Log($"GLOW EIGHT ROUND PASS round={round + 1} visits={visits} replies={responses} audit=1");
                if (++round == 4)
                {
                    Debug.Log("GLOW EIGHT PLAY PASS");
                    SessionState.SetBool(Active, false);
                    EditorApplication.Exit(0);
                }
                else
                {
                    loading = true;
                    Click("RestartDayButton");
                }
                return;
            }
            if (GameObject.Find("WaitButton")) { Click("WaitButton"); return; }
            var line = Object.FindObjectOfType<DialogueController>().CurrentLine;
            var front = GameObject.Find("VisitorPhoto").GetComponent<Image>();
            if (line == null)
            {
                if (leaving)
                {
                    Require(!front.enabled && !GameObject.Find("IdentityCard"), "离场残留人物或证件");
                    leaving = false;
                }
                return;
            }
            Require(!leaving, "跳过离场");
            PlayCheckTools.CheckBubbles(line);
            if (line.occasion == DialogueOccasion.Audit) CheckAudit(line, scores, front);
            if (line.occasion == DialogueOccasion.Tutorial)
            {
                Require(visits == 0, "重复教学");
                if (line.condition == DialogueCondition.ViewPermit)
                {
                    if (page == 0) Click("RulebookButton");
                    else if (page == 1) Click("SwitchDocumentPage");
                    else Click("CloseRulebook");
                    page++;
                    return;
                }
                if (line.condition == DialogueCondition.UseInfrared) { Click("InfraredButton"); return; }
            }
            var visitor = Object.FindObjectOfType<VisitorSpawner>().Current;
            if (line.occasion == DialogueOccasion.Story) CheckStory(line, visitor, front);
            if (line.isPause)
            {
                // 到点后办完手中的普通访客，后面仅应留下尚未出场的剧情。
                if (round == 3 && visits == 1 && ReadClock() != "18:00") return;
                Decide(visitor);
                return;
            }
            if (line.nextGroup == "END") leaving = true;
            Click("DialoguePanel");
        }
        catch (Exception error) { Fail(error); }
    }

    private static void Decide(VisitorData visitor)
    {
        var controller = Object.FindObjectOfType<InspectionController>();
        var choice = controller.QuickPlayResult.ExpectedDecision;
        if (visitor.storyVisit != null)
        {
            bool frog = visitor.storyGroup == "Frog";
            Require(choice == (frog ? InspectionDecision.Report : InspectionDecision.Approve), "身份或处置错误");
            if (round == 1 || round == 3) choice = frog ? InspectionDecision.Reject : InspectionDecision.Report;
            if (round == 2) choice = frog ? InspectionDecision.Approve : InspectionDecision.Reject;
            string suffix = "Report";
            if (choice == InspectionDecision.Approve) suffix = "JT";
            if (choice == InspectionDecision.Reject) suffix = "JF";
            pending = StageSixPlayCheck.OpeningGroup(visitor.storyGroup) + suffix;
            if (choice == InspectionDecision.Report) pending = visitor.storyGroup + suffix;
            Click("InfraredButton");
            if (frog && round == 0) Capture("infrared");
            Require(GameObject.Find("ScreenLabel").GetComponent<TMP_Text>().text.Contains("两处") == frog, "红外串人");
            Click("InfraredButton");
        }
        else if (round == 1 || round == 3)
        {
            // 第二、四轮都故意选错，使随机抽查一定覆盖错误反馈。
            choice = choice == InspectionDecision.Approve ? InspectionDecision.Reject : InspectionDecision.Approve;
        }
        Click(choice + "Button");
        controller.Approve();
        controller.Report();
        controller.Reject();
        visits++;
    }

    private static void CheckStory(DialogueLine line, VisitorData visitor, Image front)
    {
        StoryVisit visit = visitor.storyVisit;
        Require(visit != null && visitor.storyGroup == visit.group, "剧情串人");
        if (visit.isImpostor && round == 3 && line.isPause)
            Require(visits == 2 && ReadClock() == "18:00", "到点后仍插入普通人或漏掉剧情");
        var back = GameObject.Find("MonitorBack").GetComponent<Image>();
        Require(back.enabled && back.sprite == visit.appearance.backPlaceholder, "背影错误");
        Sprite pose = visit.appearance.frontPortrait;
        if (line.sequence >= 2 || line.isPause || pending != null)
        {
            if (visit.offeringPortrait) pose = visit.offeringPortrait;
            var card = GameObject.Find("IdentityCard/PhotoImage").GetComponent<Image>();
            Require(card.sprite == visit.appearance.appearance && card.sprite != front.sprite, "证件照串人");
            StageSevenChecks.CheckDisplay(visitor);
            if (visit.isImpostor)
                Require(visitor.identityCard.stamp == day.caseLibrary.wrongStamp, "伪造证件未显示假章");
        }
        else Require(!GameObject.Find("IdentityCard"), "提前出证");
        string phase = line.isPause ? "card" : "arrival";
        if (pending != null)
        {
            if (visit.responsePortrait) pose = visit.responsePortrait;
            var replies = table.FindLines(pending);
            Require(line == replies[line.sequence - 1], "未按实际处置回应 " + pending);
            phase = pending + "-" + line.sequence;
            Debug.Log("GLOW EIGHT RESPONSE " + pending + " " + line.text);
            if (line.nextGroup == "END")
            {
                pending = null;
                responses++;
            }
        }
        Require(front.sprite == pose, "动作不对应 " + phase);
        if (visit.isImpostor && line.type != "player") CheckLaughingCrop(front.rectTransform);
        Capture(visit.group + "-" + phase);
    }

    private static void CheckLaughingCrop(RectTransform portrait)
    {
        // 大笑时脸比站立时偏左、偏下。按原图比例取双眼和嘴角，检查相框实际覆盖范围。
        RectTransform frame = (RectTransform)portrait.parent;
        foreach (float x in new[] { 0.09f, 0.41f })
        foreach (float y in new[] { 0.21f, 0.36f })
        {
            Vector2 feature = Rect.NormalizedToPoint(portrait.rect, new Vector2(x, 1f - y));
            Vector3 local = frame.InverseTransformPoint(portrait.TransformPoint(feature));
            Require(frame.rect.Contains(local), "大笑时眼睛或嘴被裁掉");
        }
    }

    private static void CheckAudit(DialogueLine line, ScoreTracker scores, Image front)
    {
        Require(visits == ExpectedVisits && !GameObject.Find("IdentityCard") && !GameObject.Find("WaitButton"), "抽查提前、残留或重复");
        Require(front.sprite == Object.FindObjectOfType<DialogueTrigger>().Supervisor.frontPortrait, "抽查不是督察");
        foreach (string name in new[] { "ApproveButton", "RejectButton", "ReportButton", "InfraredButton" })
            Require(!GameObject.Find(name).GetComponent<Button>().IsInteractable(), "抽查时仍能操作 " + name);
        var back = GameObject.Find("MonitorBack").GetComponent<Image>();
        Require(back.enabled && back.sprite == Object.FindObjectOfType<DialogueTrigger>().Supervisor.backPlaceholder,
            "抽查时背影丢失或串人");
        Require(line.sequence == ++auditLines && auditLines <= 3, "抽查台词重复或跳过");
        if (auditLines == 1)
        {
            foreach (var record in scores.Records)
            {
                if (line.text.Contains(record.visitorName)) sampled = record;
            }
            Require(sampled != null && line.text.Contains(InspectionRecord.DecisionText(sampled.decision)), "抽查并非实际记录");
        }
        else if (auditLines == 2) Require(line.text.Contains(sampled.reasons), "抽查理由不符");
        else
        {
            Require(line.text.Contains("应该" + InspectionRecord.DecisionText(sampled.expectedDecision)), "应当处置有误");
            Require(line.text.Contains(sampled.isCorrect ? "处理得对" : "判断有误"), "抽查结论有误");
            Require(!line.text.Contains("{"), "抽查未填入台账内容");
        }
        Debug.Log("GLOW EIGHT AUDIT " + line.text);
        Capture("audit-" + auditLines);
    }
}
