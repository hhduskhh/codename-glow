using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static PlayCheckTools;

// 在正式场景复查阶段六的两天名单，两天各玩两回。
[InitializeOnLoad]
public static class StageSixPlayCheck
{
    private const string Active = "Glow.Six";
    private static int round;
    private static int count;
    private static int lastFrame;
    private static double deadline;
    private static bool loading;
    private static int homeFrames;
    private static int bookStep;
    private static string lastClock;
    private static int checkedPhase;
    private static float sampleStart;
    private static float sampleMinutes;
    private static bool sawFractionalMinute;
    private static string previousFirst;
    private static string pendingReply;
    private static int replyIndex;
    private static int auditLines;
    private static readonly string[] dayTwoGroups = { "Girl", "Frog" };
    private static int pairVisit;
    private static int explanationCount;
    private static InspectionResult pairResult;
    private static DialogueDatabase table;
    private static WorkdayData fixture;
    private static readonly string[] groups = { "Ta", "Tb", "Tc" };
    private static bool Second => round == 2 || round == 3;

    static StageSixPlayCheck()
    {
        EditorApplication.update += CheckFrame;
        SceneManager.sceneLoaded += SceneReady;
    }

    public static void Run()
    {
        StageSixProperties.Run();
        EditorSceneManager.OpenScene(ProjectPaths.MainMenu);
        SessionState.SetBool(Active, true);
        EditorApplication.EnterPlaymode();
    }

    private static void SceneReady(Scene scene, LoadSceneMode mode)
    {
        loading = false;
        pairVisit = 0;
        auditLines = 0;
        pairResult = null;
        explanationCount = 0;
        lastClock = null;
        checkedPhase = -1;
        sampleMinutes = -1f;
        if (fixture != null)
        {
            UnityEngine.Object.Destroy(fixture.caseLibrary);
            UnityEngine.Object.Destroy(fixture);
            fixture = null;
        }
        if (!SessionState.GetBool(Active, false) || scene.name != "CheckPoint") return;

        var work = new SerializedObject(UnityEngine.Object.FindObjectOfType<WorkdayController>());
        var reference = work.FindProperty(Second ? "secondWorkday" : "workday");
        fixture = StageSixProperties.CreateFixture((WorkdayData)reference.objectReferenceValue, !Second);
        reference.objectReferenceValue = fixture;
        work.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Travel(string name)
    {
        loading = true;
        Click(name);
    }

    private static string Label(string name)
    {
        return GameObject.Find(name).GetComponent<TMP_Text>().text;
    }

    private static void Capture(string name)
    {
        StageFiveEvidence.Capture(name, "Logs/StageSix", "ApproveButton");
    }

    private static void CheckFrame()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying) return;
        try
        {
            if (deadline == 0)
            {
                deadline = EditorApplication.timeSinceStartup + 150;
                table = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(ProjectPaths.Dialogue);
            }
            Require(EditorApplication.timeSinceStartup < deadline, "阶段六试玩超时");
            if (loading || Time.frameCount <= lastFrame + 1) return;
            lastFrame = Time.frameCount;
            string scene = SceneManager.GetActiveScene().name;
            if (scene == "MainMenu")
            {
                Require(round == 0 || round == 4, "提前返回菜单");
                Travel("StartButton");
                return;
            }
            if (scene == "Home")
            {
                Require(round == 2 && WorkdayProgress.CompletedDay.Count == 6, "回家缺少台账");
                Require(Label("HomeDate").Contains("2030.06.01") && Label("HomeSummary").Contains("正确判断　　3"), "家中汇总错误");
                if (++homeFrames < 15) return;
                var background = GameObject.Find("HomeBackground").GetComponent<Image>();
                Require(background.isActiveAndEnabled && background.sprite != null, "回家后显示了空背景");
                // 临时借用墙画下方的纹理时，不能把上半部透明的两个窗口也露出来。
                if (background.sprite.name == "CheckpointWall")
                    Require(background.rectTransform.localScale.y >= 3 && background.rectTransform.pivot.y == 0,
                        "家中底图露出检查站的透明窗口");
                Require(!GameObject.Find("HomeSummary").GetComponent<TMP_Text>().isTextOverflowing, "家中统计显示不全");
                StageFiveEvidence.Capture("07-home","Logs/StageSix","NextDayButton");
                Debug.Log("GLOW SIX HOME " + Label("HomeSummary").Replace("\n"," "));
                Travel("NextDayButton");
                return;
            }

            Require(WorkdayProgress.DayNumber == (Second ? 2 : 1), "日期进度错误");
            Require(WorkdayProgress.CompletedDay.Count == (Second ? 6 : 0), "历史记录丢失或混入新游戏");
            Require(Label("ClockDate") == (Second ? "2030-06-02" : "2030-06-01"), "时钟日期错误");
            string clock = ReadClock();
            Require(lastClock == null || string.CompareOrdinal(clock, lastClock) >= 0,
                "挂钟倒退 " + lastClock + " → " + clock);
            lastClock = clock;
            var scores = UnityEngine.Object.FindObjectOfType<ScoreTracker>();
            Require(scores.Records.Count == count, "重复记账或未清空");
            if (round == 4)
            {
                Require(ReadClock() == "08:00", "新游戏没有恢复时间");
                Debug.Log("GLOW SIX PLAY PASS 两天各两轮，24 次接待，六条姐妹分支，回家、重开、返回菜单和新游戏通过");
                SessionState.SetBool(Active, false);
                EditorApplication.Exit(0);
                return;
            }
            if (GameObject.Find("SettlementPanel"))
            {
                Settlement(scores);
                return;
            }
            if (GameObject.Find("WaitButton"))
            {
                Require(count == 6 && pendingReply == null, "未办理完就可以收班");
                CheckCounter(0);
                if (round == 0) Capture("counter-empty");
                Click("WaitButton");
                return;
            }
            var line = UnityEngine.Object.FindObjectOfType<DialogueController>().CurrentLine;
            if (line == null) return;
            if (WaitingForClock(line)) return;
            var body = GameObject.Find("Line").GetComponent<TMP_Text>();
            CheckTicket(line, body);
            Require(body.text == line.text && !body.isTextOverflowing, "台词溢出 " + line.text);
            if (round == 0 && count == 0 && line.type == "player") Capture("ticket-inspector");
            if (round == 0 && count == 2 && line.text.Length > 36) Capture("ticket-long");
            if (pairVisit > 0 && count == pairVisit && line.reason >= 0)
            {
                explanationCount++;
                Require(line.reason == (int)pairResult.firstReason && explanationCount == 1, "拒绝解释重复或说错原因");
                Debug.Log($"GLOW SEVEN REPLY run={round + 1} {line.text}");
                StageFiveEvidence.Capture("run-" + (round + 1) + "-reply", "Logs/StageSeven", "ApproveButton");
            }
            if (line.occasion == DialogueOccasion.Audit)
            {
                Require(Second && count == 6 && Label("Speaker") == "司寇丹" && line.sequence == ++auditLines,
                    "抽查日期、时机或顺序不对");
                Require(!GameObject.Find("InfraredButton").GetComponent<Button>().IsInteractable(), "抽查仍能对督察使用红外");
            }
            if (line.occasion == DialogueOccasion.Tutorial)
            {
                string speaker = "司寇丹";
                if (line.type == "player") speaker = "检查员";
                Require(Label("Speaker") == speaker, "教学说话人错误 " + line.text);
                Tutorial(line);
                return;
            }

            var v = UnityEngine.Object.FindObjectOfType<VisitorSpawner>().Current;
            if (line.occasion == DialogueOccasion.Story)
                CheckStory(v, line);
            if (line.isPause)
            {
                Decide(v, scores);
                return;
            }
            Click("DialoguePanel");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(1);
        }
    }

    // 停在教学、三姐妹和第一位普通访客的台词上，直接从指针读数检查暂停和走时。
    private static bool WaitingForClock(DialogueLine line)
    {
        int phase = 0;
        if (line.occasion == DialogueOccasion.Story && pendingReply == null) phase = count + 1;
        int firstRegular = Second ? 2 : 3;
        if (line.occasion == DialogueOccasion.Opening && count == firstRegular) phase = 4;
        if (phase <= checkedPhase) return false;

        float minutes = ReadClockMinutes();
        if (sampleMinutes < 0f)
        {
            sampleMinutes = minutes;
            sampleStart = Time.unscaledTime;
            sawFractionalMinute = false;
            if (round == 0 && phase == 0) Capture("clock-opening");
            return true;
        }

        float elapsed = Time.unscaledTime - sampleStart;
        if (phase < 4)
        {
            Require(Mathf.Abs(minutes - 480f) < 0.001f, "教学或剧情期间指针移动");
        }
        else
        {
            // 如果又把时间取整，分针只会落在整分刻度上。
            if (Mathf.Abs(minutes - Mathf.Round(minutes)) > 0.1f) sawFractionalMinute = true;
            float minutesPerSecond = Second ? 5f : 10f;
            float expected = sampleMinutes + elapsed * minutesPerSecond;
            Require(Mathf.Abs(minutes - expected) < 0.1f, "普通访客期间挂钟速度错误");
        }
        if (elapsed < 2.2f) return true;
        if (phase == 4) Require(sawFractionalMinute, "指针仍按整分钟跳动");
        Debug.Log($"GLOW CLOCK run={round + 1} phase={phase} wait={elapsed:F1}s {sampleMinutes:F2} -> {minutes:F2}");
        if (round == 0 && phase == 0) Capture("clock-waited");
        sampleMinutes = -1f;
        checkedPhase = phase;
        return false;
    }

    private static void CheckTicket(DialogueLine line, TMP_Text body)
    {
        var panel = GameObject.Find("DialoguePanel");
        var button = panel.GetComponent<Button>();
        bool canContinue = line.condition == DialogueCondition.Continue;
        var arrow = panel.transform.Find("ContinueArrow");
        Require(arrow.gameObject.activeSelf == canContinue, "存根继续提示与对白条件不符");
        var frame = panel.transform.Find("PortraitFrame");
        var visitor = GameObject.Find("VisitorPhoto").GetComponent<Image>();
        bool showPhoto = line.type != "player" && visitor.isActiveAndEnabled && visitor.sprite != null;
        Require(frame.gameObject.activeSelf == showPhoto, "存根照片未随说话人切换");
        if (showPhoto)
        {
            var photo = frame.Find("Crop/Portrait").GetComponent<Image>();
            Require(photo.sprite == visitor.sprite, "存根应显示窗口中的本人");
        }

        // 操作提示处也应能点击，核验和教学操作期间则必须让出鼠标。
        Canvas.ForceUpdateCanvases();
        var point = new PointerEventData(EventSystem.current);
        point.position = RectTransformUtility.WorldToScreenPoint(null, panel.transform.Find("DialogueHint").position);
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(point, hits);
        bool hit = hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button;
        Require(hit == canContinue, "存根右侧提示点击区域错误");
        Require(body.textInfo.lineCount <= 2, "存根正文超过两行 " + body.text);
    }

    private static void Tutorial(DialogueLine line)
    {
        Require(count == 0, "教学提前记账");
        Image screen = GameObject.Find("CounterGlass").GetComponent<Image>();
        Require(screen.color == Color.black && !GameObject.Find("CounterReadout"), "教学时人数屏未熄灭");
        Require(lastClock == "08:00", "教学提前计时");
        switch (line.condition)
        {
            case DialogueCondition.DragDocument:
                var card = UnityEngine.Object.FindObjectOfType<DocumentButton>();
                PointerEventData drag = new PointerEventData(EventSystem.current);
                drag.position = RectTransformUtility.WorldToScreenPoint(null, card.transform.position);
                card.OnBeginDrag(drag);
                drag.position += new Vector2(45, 16);
                card.OnDrag(drag);
                card.OnEndDrag(drag);
                break;
            case DialogueCondition.ViewIdentity:
            case DialogueCondition.ViewPermit:
                // 等范本显示出来再翻页和关闭，每帧最多点击一个控件。
                if (bookStep == 0)
                {
                    Click("RulebookButton");
                    bookStep++;
                }
                else if (Second && bookStep == 1)
                {
                    Click("SwitchDocumentPage");
                    bookStep++;
                }
                else
                {
                    Click("CloseRulebook");
                    bookStep = 0;
                }
                break;
            case DialogueCondition.UseInfrared:
                Click("InfraredButton");
                if (round == 2) Capture("08-second-day");
                break;
            case DialogueCondition.Decide:
                Click("ApproveButton");
                break;
            default:
                Click("DialoguePanel");
                break;
        }
    }

    private static void CheckStory(VisitorData visitor, DialogueLine line)
    {
        Require(lastClock == "08:00", "剧情提前计时");
        string[] today = Second ? dayTwoGroups : groups;
        string speaker = visitor.visitorName;
        if (line.type == "player") speaker = "检查员";
        Require(Label("Speaker") == speaker, "剧情对话说话人错误 " + line.text);
        if (pendingReply != null)
        {
            DialogueLine[] replies = table.FindLines(pendingReply);
            Require(line == replies[replyIndex++], "未按处置播放对应回应 " + pendingReply);
            if (line.nextGroup == "END")
            {
                Debug.Log("GLOW SIX STORY " + pendingReply + " " + line.text);
                pendingReply = null;
            }
            return;
        }
        Require(count < today.Length && visitor.storyGroup == today[count], "剧情跳人或串日");
        Require(line == table.FindLines(today[count])[line.sequence - 1], "播放了其他人的台词");
        Require((GameObject.Find("IdentityCard") != null) == (line.sequence >= 2), "剧情递证时机错误");
        if (round == 0 && line.sequence == (count == 2 ? 9 : 3))
            Capture("0" + (count + 1) + "-" + groups[count]);
    }

    // 按实际亮起的灯段检查数字，避免台账正确、屏幕却没刷新。
    private static void CheckCounter(int remaining)
    {
        string[] litSegments = { "ABCDEF", "BC", "ABDEG", "ABCDG", "BCFG", "ACDFG", "ACDEFG" };
        Require(GameObject.Find("CounterGlass").GetComponent<Image>().color.a < 1f, "人数屏未亮起");
        Transform digit = GameObject.Find("CounterReadout/Digits/Digit").transform;
        string lit = "";
        foreach (Transform segment in digit)
        {
            if (segment.gameObject.activeInHierarchy) lit += segment.name;
        }
        Require(lit == litSegments[remaining], "剩余人数显示错误，应为 " + remaining);
    }

    private static void Decide(VisitorData v, ScoreTracker scores)
    {
        CheckCounter(6 - count);
        var day = AssetDatabase.LoadAssetAtPath<WorkdayData>(Second ? ProjectPaths.DayTwo :
            ProjectPaths.DayOne);
        InspectionResult expected = InspectionEvaluator.Evaluate(v, day.rules);
        int cards = v.identityCard ? 1 : 0;
        if (v.entryPermit) cards++;
        Require(UnityEngine.Object.FindObjectsOfType<DocumentButton>().Length == cards, "证件张数错误");
        foreach (DocumentButton button in UnityEngine.Object.FindObjectsOfType<DocumentButton>())
        {
            var holder = button.transform.Find("NameText").GetComponent<TMP_Text>();
            var number = button.transform.Find("NumberText").GetComponent<TMP_Text>();
            Transform desk = button.transform.parent;
            string before = holder.text + number.text;
            for (int i = 0; i <= count % 3; i++)
            {
                button.Enlarge();
                if (i == 0 && button.name == "IdentityCard" && string.IsNullOrEmpty(v.storyGroup))
                {
                    var photo = button.transform.Find("PhotoImage").GetComponent<Image>();
                    Require(photo.sprite == v.identityCard.photo, "放大后照片错位");
                    StageFiveEvidence.Capture($"run{round + 1}-{count + 1}-{v.frontPortrait.name}", "Logs/VisitorArt", "ApproveButton");
                }
                Require(button.transform.parent != desk && before == holder.text + number.text, "放大后证件内容变动");
                button.ReturnToDesk();
                Require(button.transform.parent == desk && before == holder.text + number.text, "归还后证件内容变动");
            }
        }
        if (v.identityCard)
        {
            Require(Label("IdentityCard/NameText").EndsWith(v.visitorName) &&
                Label("IdentityCard/NumberText").EndsWith(v.identityCard.personNumber) &&
                Label("IdentityCard/ValidUntilText").EndsWith(v.identityCard.validUntil), "生成的证件与桌面不符");
        }
        if (Second)
        {
            Click("InfraredButton");
            Require(Label("ScreenLabel").Contains("两处") == v.isImpostor, "红外显示错误");
            if (v.isImpostor && round == 2) Capture("09-report");
        }
        bool story = !string.IsNullOrEmpty(v.storyGroup);
        if (count == (Second ? 2 : 3))
        {
            if (round % 2 == 1) Require(v.visitorName != previousFirst, "首位普通访客重复");
            previousFirst = v.visitorName;
            if (!Second) Capture(round == 0 ? "04-first-run" : "05-replay");
        }
        InspectionDecision choice = expected.ExpectedDecision;
        if (story)
        {
            if (round == 1) choice = InspectionDecision.Reject;
            string suffix = "JT";
            if (choice == InspectionDecision.Reject) suffix = "JF";
            if (choice == InspectionDecision.Report) suffix = "Report";
            pendingReply = v.storyGroup + suffix;
            replyIndex = 0;
        }
        if (v.entryPermit)
        {
            StageSevenChecks.SeparateDocuments();
            StageSevenChecks.CheckDisplay(v);
        }
        if (expected.reasons.Count == 2)
        {
            Require(!story && pairVisit == 0, "剧情访客或同班多人出现双错");
            pairVisit = count + 1;
            pairResult = expected;
            StageSevenChecks.CheckPair(v, day.rules, expected);
            if (!v.entryPermit) StageSevenChecks.CheckDisplay(v);
            // 最后一轮故意放错这一人，并在下班时检查错误人数只增加一次。
            if (round == 3) choice = InspectionDecision.Approve;
            StageFiveEvidence.Capture("run-" + (round + 1) + "-cards", "Logs/StageSeven", "ApproveButton");
        }
        Debug.Log($"GLOW SIX VISIT run={round + 1} index={count + 1} {v.visitorName} {v.personNumber} {v.storyGroup} {v.testDescription} {choice}");
        Click(choice + "Button");
        var controller = UnityEngine.Object.FindObjectOfType<InspectionController>();
        controller.Approve();
        controller.Reject();
        controller.Report();
        count++;
        CheckCounter(6 - count);
        Require(scores.Records.Count == count && scores.Records[count - 1].visitorId == v.visitorId, "重复点击或记录串人");
    }

    private static void Settlement(ScoreTracker scores)
    {
        Require(auditLines == (Second ? 3 : 0), "抽查重复或缺失");
        CheckSettlementCover();
        Require(count == 6 && ReadClock() == "18:00", "收班错误");
        var details = GameObject.Find("ResultReasonText").GetComponent<TMP_Text>();
        int correct = 6;
        if (round == 1) correct = 3;
        if (round == 3) correct = 5;
        string summary = $"正确 {correct}　错误 {6 - correct}　总分 {correct}";
        Require(!details.isTextOverflowing && details.text.StartsWith(summary), "结算错误 " + details.text);
        Require(pairVisit > 0 && explanationCount == (round == 3 ? 0 : 1), "双错访客或解释次数错误");
        InspectionRecord record = scores.Records[pairVisit - 1];
        string reasons = pairResult.reasons[0].TrimEnd('。') + "；" + pairResult.reasons[1];
        // 结算开头用换行符，后面的 AppendLine 在 Windows 写入回车和换行。按同一种换行核对。
        string[] rows = details.text.Replace("\r\n", "\n").Split('\n');
        Require(record.reasons == reasons, "台账与证件问题不符 " + record.reasons + " 预期 " + reasons);
        Require(rows[pairVisit * 2 + 1].EndsWith(reasons), "结算漏掉问题或串人 " + details.text);
        Require(record.isCorrect == (round != 3) && record.scoreChange == (round == 3 ? 0 : 1), "多处错误改变单人分数");
        Debug.Log($"GLOW SEVEN END run={round + 1} {record.visitorName} {record.decision} {reasons} {summary}");
        StageFiveEvidence.Capture("run-" + (round + 1) + "-end", "Logs/StageSeven", "ApproveButton");
        Require((GameObject.Find("GoHomeButton") != null) == !Second, "末日按钮错误");
        if (round == 1) Capture("06-settlement");
        if (round == 2) Capture("10-final");
        Debug.Log("GLOW SIX END run=" + (round + 1) + " " + details.text.Split('\n')[0]);
        count = 0;
        round++;
        if (round == 2) Travel("GoHomeButton");
        else if (round == 4) Travel("MenuButton");
        else Travel("RestartDayButton");
    }

    private static void CheckSettlementCover()
    {
        Canvas.ForceUpdateCanvases();
        var overlay = GameObject.Find("SettlementPanel").transform;
        var hits = new System.Collections.Generic.List<RaycastResult>();
        string[] names = { "ApproveButton", "RejectButton", "ReportButton", "RulebookButton", "InfraredButton" };
        foreach (string name in names)
        {
            var button = GameObject.Find(name).GetComponent<Button>();
            Require(!button.IsInteractable(), "收班后仍可操作 " + name);
            var pointer = new PointerEventData(EventSystem.current);
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(overlay), "点穿结算页 " + name);
        }
    }
}
