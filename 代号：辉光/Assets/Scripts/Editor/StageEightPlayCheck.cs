using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static StageFourPlayCheck;
using static StageSixProperties;

// 只在编辑器内构造临时工作日。用测试编号代替未定稿的对白，原案例库、台账与对话表不写盘。
[InitializeOnLoad]
public static class StageEightPlayCheck
{
    private const string Active = "Glow.StageEight";
    private const string Automatic = "Glow.StageEight.Automatic";
    private const string Art = "Assets/Art/Characters/";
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

    // 只在编辑器试玩期间换用副本，停止后正常开局仍读取原来的两天名单。
    [MenuItem("Tools/辉光/阶段八临时试玩")]
    public static void Preview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != "CheckPoint")
        {
            Debug.LogWarning("请先打开 Assets/Scenes/CheckPoint.unity 再开始临时试玩");
            return;
        }
        round = 0;
        SessionState.SetBool(Active, true);
        EditorApplication.EnterPlaymode();
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/CheckPoint.unity");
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
            day = Object.Instantiate((WorkdayData)reference.objectReferenceValue);
            day.auditAtClosing = true;
            if (round == 3) day.durationSeconds = 1f;
            day.caseLibrary = Object.Instantiate(day.caseLibrary);
            var library = day.caseLibrary;
            Array.Resize(ref library.slots, 4);

            // 不同轮次更换测试图片，验证不会把上一轮的正面、背面或动作带到下一轮。
            VisitorData person = Object.Instantiate(library.appearances[0]);
            Sprite pose = null;
            if (round == 0)
            {
                person.appearance = SpriteOf("PonytailGirlIdentityPhoto");
                pose = SpriteOf("PonytailGirlCoverEye");
            }
            else
            {
                string prefix = round == 1 ? "TwinTailGirl" : "PurpleHairWoman";
                person.frontPortrait = SpriteOf(prefix);
                person.backPlaceholder = SpriteOf(prefix + "Back");
                person.appearance = SpriteOf(prefix + "IdentityPhoto");
                if (round == 1) pose = SpriteOf("TwinTailGirlAltered");
            }
            VisitorData frog = Object.Instantiate(day.visitors[4]);
            frog.appearance = SpriteOf("YellowCreatureIdentityPhoto");
            frog.infraredPlaceholder = null;
            library.storyVisits = new[]
            {
                new StoryVisit { group = "CheckA", displayName = "测试甲", appearance = person, responsePortrait = pose },
                new StoryVisit { group = "CheckB", displayName = "测试乙", appearance = frog, afterRegular = round,
                    isImpostor = true, issue = InspectionReason.WrongStamp, offeringPortrait = SpriteOf("YellowCreatureLaughing") }
            };
            if (round == 0 && SessionState.GetBool(Automatic, false)) CheckOrder();
            reference.objectReferenceValue = day;
            work.ApplyModifiedPropertiesWithoutUndo();
            PrepareTestTable();
        }
        catch (Exception error) { Fail(error); }
    }

    private static Sprite SpriteOf(string name)
    {
        foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(Art + name + ".png"))
            if (item is Sprite sprite && sprite.name == name) return sprite;
        throw new Exception("缺图 " + name);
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
                    Require(queue.Length == 6 && queue[0].storyGroup == "CheckA" &&
                        queue[position + 1].storyGroup == "CheckB", "剧情位置被打乱");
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

    private static void PrepareTestTable()
    {
        var trigger = new SerializedObject(Object.FindObjectOfType<DialogueTrigger>());
        var data = trigger.FindProperty("database");
        var source = (DialogueDatabase)data.objectReferenceValue;
        List<DialogueSequence> groups = new List<DialogueSequence>();
        foreach (string id in new[] { "D2S", "P", "N", "PJT", "PJF", "Report" })
            groups.Add(new DialogueSequence { triggerId = id, lines = source.FindLines(id) });
        foreach (StoryVisit visit in day.caseLibrary.storyVisits)
        {
            var ask = new DialogueLine { type = "player", sequence = 1, occasion = DialogueOccasion.Story,
                text = source.FindLines("P")[0].text };
            var offer = new DialogueLine { type = "special", sequence = 2, occasion = DialogueOccasion.Story,
                text = source.FindLines("N")[0].text, isPause = true, condition = DialogueCondition.Decide };
            groups.Add(new DialogueSequence { triggerId = visit.group, lines = new[] { ask, offer } });
            foreach (string suffix in new[] { "JT", "JF", "Report" })
            {
                string id = visit.group + suffix;
                var response = new DialogueLine { type = "special", sequence = 1, occasion = DialogueOccasion.Story,
                    text = ResponseLabel(id), nextGroup = "END" };
                groups.Add(new DialogueSequence { triggerId = id, lines = new[] { response } });
            }
        }
        // 后两轮用台账原文作为模板，前两轮直接读记录，两种方式都要和实际处置相同。
        if (round >= 2)
        {
            foreach (string id in new[] { "AuditCorrect", "AuditWrong" })
            {
                string verdict = id == "AuditCorrect" ? "正确" : "错误";
                var result = new DialogueLine { speaker = "Superior", type = "special", sequence = 1,
                    occasion = DialogueOccasion.Audit, text = "{访客}　" + verdict + "　你选择{处置}，应{应当}。" };
                var reason = new DialogueLine { speaker = "Superior", type = "special", sequence = 2,
                    occasion = DialogueOccasion.Audit, text = "{原因}", nextGroup = "END" };
                groups.Add(new DialogueSequence { triggerId = id, lines = new[] { result, reason } });
            }
        }
        DialogueDatabase table = ScriptableObject.CreateInstance<DialogueDatabase>();
        table.ReplaceSequences(groups.ToArray());
        data.objectReferenceValue = table;
        trigger.ApplyModifiedPropertiesWithoutUndo();
    }

    private static string ResponseLabel(string id)
    {
        string action = "上报";
        if (id.EndsWith("JT")) action = "放行";
        if (id.EndsWith("JF")) action = "拒绝";
        return "分支测试　" + action + "　" + id;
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
        StageFiveEvidence.Capture((round + 1) + "-" + name, "Logs/StageEight/Checks", "ApproveButton");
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
                Require(visits == ExpectedVisits && responses == 2 && auditLines == 2 && pending == null, "跳过或重复剧情");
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
            var body = GameObject.Find("Line").GetComponent<TMP_Text>();
            Require(body.text == line.text && !body.isTextOverflowing, "显示内容有误 " + line.text);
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
            bool frog = visitor.storyGroup == "CheckB";
            Require(choice == (frog ? InspectionDecision.Report : InspectionDecision.Approve), "身份或处置错误");
            if (round == 1 || round == 3) choice = frog ? InspectionDecision.Reject : InspectionDecision.Report;
            if (round == 2) choice = frog ? InspectionDecision.Approve : InspectionDecision.Reject;
            string suffix = "Report";
            if (choice == InspectionDecision.Approve) suffix = "JT";
            if (choice == InspectionDecision.Reject) suffix = "JF";
            pending = visitor.storyGroup + suffix;
            Click("InfraredButton");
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
        if (line.isPause || pending != null)
        {
            if (visit.offeringPortrait) pose = visit.offeringPortrait;
            var card = GameObject.Find("IdentityCard/PhotoImage").GetComponent<Image>();
            Require(card.sprite == visit.appearance.appearance && card.sprite != front.sprite, "证件照串人");
            if (visit.isImpostor)
                Require(visitor.identityCard.stamp == day.caseLibrary.wrongStamp, "伪造证件未显示假章");
        }
        else Require(!GameObject.Find("IdentityCard"), "提前出证");
        string phase = line.isPause ? "card" : "arrival";
        if (pending != null)
        {
            if (visit.responsePortrait) pose = visit.responsePortrait;
            Require(line.text == ResponseLabel(pending), "未按实际处置回应 " + pending);
            phase = pending;
            Debug.Log("GLOW EIGHT RESPONSE " + pending);
            pending = null;
            responses++;
        }
        Require(front.sprite == pose, "动作不对应 " + phase);
        if (line.type != "player")
        {
            var portrait = GameObject.Find("PortraitFrame/Crop/Portrait").GetComponent<Image>();
            Require(portrait.sprite == pose, "对话照与当前动作不符");
            if (visit.isImpostor) CheckLaughingCrop(portrait.rectTransform);
        }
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
        Require(!GameObject.Find("ApproveButton").GetComponent<Button>().interactable, "抽查时仍能处置");
        if (++auditLines == 1)
        {
            foreach (var record in scores.Records)
                if (line.text.StartsWith(record.visitorName + "　")) sampled = record;
            Require(sampled != null && line.text.EndsWith(sampled.DecisionSummary()), "抽查并非实际记录");
            Require(line.text.Contains(sampled.isCorrect ? "正确" : "错误"), "抽查结论有误");
        }
        else Require(auditLines == 2 && sampled.reasons == line.text, "抽查理由不符");
        Debug.Log("GLOW EIGHT AUDIT " + line.text);
        Capture("audit-" + auditLines);
    }
}
