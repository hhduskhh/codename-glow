using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static PlayCheckTools;
using Object = UnityEngine.Object;

// 走正式主菜单和场景按钮。只有收班时机和抽查随机数可由测试固定。
[InitializeOnLoad]
public static class StageTenPlayCheck
{
    private const string ModeKey = "Glow.StageTenCheck";
    private const string Evidence = "Logs/Ten";
    private static readonly int[] Counts = { 0, 3, 7, 7, 8, 7, 8 };
    private static readonly string[] Samples = { "身份证格式示意", "入境许可证格式示意", "运货许可证", "检疫认证", "持械许可证" };
    private static readonly int[] rounds = new int[7];
    private static readonly HashSet<VisitorData> inspected = new HashSet<VisitorData>();
    private static readonly HashSet<string> captured = new HashSet<string>();
    private static DialogueLine previousLine;
    private static string previousScreen;
    private static float screenSince;
    private static double deadline;
    private static int lastFrame;
    private static int lines;
    private static int visitors;
    private static int fatherLines;
    private static int audits;
    private static int auditedIndex;
    private static int approvedPoints;
    private static bool returningToMenu;
    private static bool forcedClosing;
    private static bool checkedRulebook;
    private static int samplePage;
    private static float nextPageAt;
    private static float fatherCaptureAt;

    static StageTenPlayCheck()
    {
        EditorApplication.update += Tick;
    }

    public static void Run()
    {
        StageTenProperties.Run();
        Start(1);
    }

    public static void RunClosing() { Start(2); }
    public static void RunDaughterOnly() { Start(3); }
    public static void RunNeither() { Start(4); }

    private static void Start(int mode)
    {
        SessionState.SetInt(ModeKey, mode);
        QuickPlay.StepSeconds = 0.045f;
        QuickPlay.Start(QuickPlay.Mode.Automatic);
    }

    private static void Tick()
    {
        int mode = SessionState.GetInt(ModeKey, 0);
        if (mode == 0 || !EditorApplication.isPlaying || lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        try
        {
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 420;
            Require(EditorApplication.timeSinceStartup < deadline, "试玩超时 " + QuickPlay.Status);
            if (StoryTransition.Current != null)
            {
                StoryTransition.Current.Advance();
                return;
            }
            string scene = SceneManager.GetActiveScene().name;
            int day = WorkdayProgress.DayNumber;
            bool settled = GameObject.Find("SettlementPanel") != null;
            string screen = scene + day + settled;
            if (screen != previousScreen)
            {
                previousScreen = screen;
                screenSince = Time.unscaledTime;
                Debug.Log($"TEN SCREEN {scene} day={day} round={rounds[day]} settled={settled}");
                if (scene == "CheckPoint" && !settled && !returningToMenu)
                {
                    forcedClosing = false;
                    inspected.Clear();
                    audits = 0;
                    previousLine = null;
                    checkedRulebook = false;
                    samplePage = 0;
                    Require(WorkdayProgress.ConfirmedScore == approvedPoints, "重开或转场改写之前的得分");
                    Require(WorkdayProgress.RecordsFor(day).Count == 0, "今天的预览提前入账");
                    Require(!GameObject.Find("MonitorSilhouette").GetComponent<Image>().enabled, "重开后红外仍开着");
                }
            }
            if (returningToMenu)
            {
                FinishAfterNewGame(scene, day);
                return;
            }
            if (settled)
            {
                if (Time.unscaledTime - screenSince > 0.32f) CheckSettlement(day, mode);
                return;
            }
            if (scene == "Home")
            {
                if (Time.unscaledTime - screenSince < 0.16f) return;
                Require(WorkdayProgress.BillFor(day) != null && WorkdayProgress.ConfirmedScore == approvedPoints,
                    "回家后今日工资没入账或重复入账");
                if (day >= 4 && mode == 1) Capture("home-" + day, "NextDayButton");
                QuickPlay.Tick();
                return;
            }
            if (scene == "CheckPoint" && CheckStation(day, mode)) return;
            QuickPlay.Tick();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static bool CheckStation(int day, int mode)
    {
        if (fatherCaptureAt > 0)
        {
            if (Time.unscaledTime < fatherCaptureAt) return true;
            fatherCaptureAt = 0;
            Capture("father");
            return true;
        }

        var dialogue = Object.FindObjectOfType<DialogueController>();
        DialogueLine line = dialogue.CurrentLine;
        if (line != null && line != previousLine)
        {
            previousLine = line;
            lines++;
            CheckBubbles(line);
            Debug.Log($"TEN LINE {day} {line.speaker} {line.text}");
            if (line.occasion == DialogueOccasion.Audit) audits++;
            CheckFatherLine(line, day, mode);
            if (fatherCaptureAt > 0) return true;
        }
        var inspection = Object.FindObjectOfType<InspectionController>();
        InspectionResult answer = inspection.QuickPlayResult;
        if (answer != null)
        {
            if (mode == 1 && day >= 3 && rounds[day] == 0 && !checkedRulebook)
            {
                CheckRulebook(day);
                return true;
            }
            var current = Object.FindObjectOfType<VisitorSpawner>().Current;
            if (inspected.Add(current))
            {
                visitors++;
                CheckVisitor(current, inspection, day, mode);
                if (mode == 2 && !forcedClosing && string.IsNullOrEmpty(current.storyGroup))
                {
                    ForceClosing();
                    forcedClosing = true;
                    return true;
                }
                if (OverrideChoice(current, answer, day, mode)) return true;
            }
        }
        if (day == 6 && mode == 1 && GameObject.Find("WaitButton") != null)
        {
            var records = Object.FindObjectOfType<ScoreTracker>().Records;
            ChooseAudit(records.Count, rounds[day] > 0);
            Click("WaitButton");
            return true;
        }
        return false;
    }

    private static void CheckFatherLine(DialogueLine line, int day, int mode)
    {
        if (day != 4 || line.occasion != DialogueOccasion.Story) return;
        if (line.text.Contains("两个人都在城里面"))
        {
            Require(mode != 3 && mode != 4, "汀易读到了别的进城结果");
            foreach (TMP_Text body in GameObject.Find("DialoguePanel").GetComponentsInChildren<TMP_Text>())
                if (body.text.Contains("两个人都在城里面"))
                    Require(body.textInfo.lineCount == 1, "汀易对白最后一个字单独换行");
            fatherLines++;
            if (mode == 1 && !captured.Contains("father")) fatherCaptureAt = Time.unscaledTime + 0.25f;
        }
        if (mode == 3 && line.text.Contains("你的女儿已经进来了"))
            fatherLines++;
        if (mode == 4 && line.text.Contains("两个人都没能进来")) fatherLines++;
    }

    private static void CheckVisitor(VisitorData visitor, InspectionController inspection, int day, int mode)
    {
        Require(!inspection.QuickPlayHasScanned, "上一位访客的红外检查没有清空");
        var back = GameObject.Find("MonitorBack").GetComponent<Image>();
        Require(back.enabled && back.sprite == visitor.backPlaceholder, "背影与当前访客不一致");
        var screen = GameObject.Find("ScreenLabel").GetComponent<TMP_Text>();
        if (visitor.luggageType == LuggageType.BulkCargo)
            Require(screen.text.Contains(visitor.cargoName) && screen.text.Contains("×" + visitor.cargoQuantity), "漏显示实际货物");
        if (visitor.luggageType == LuggageType.Personal) Require(screen.text.Contains("随身小包"), "小包线索缺失");
        if (visitor.itemVisibility == ItemVisibility.Visible) Require(screen.text.Contains(visitor.controlledItem), "外露物线索缺失");
        if (visitor.itemVisibility == ItemVisibility.Hidden)
            Require(!screen.text.Contains(visitor.controlledItem), "没开红外就看到了夹层");

        DocumentButton[] cards = Object.FindObjectsOfType<DocumentButton>();
        int expected = 0;
        var workday = Object.FindObjectOfType<WorkdayController>();
        var boundDay = (WorkdayData)typeof(WorkdayController).GetField("workday",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(workday);
        foreach (DocumentData data in visitor.GetPresentedDocuments(boundDay.rules))
            if (data != null) expected++;
        Require(cards.Length == expected, "桌上证件数量与实际递交数量不一致");

        if (mode == 1 && visitor.settlement == VisitorCaseLibrary.WestMine &&
            visitor.entryPermit != null && InspectionEvaluator.Evaluate(visitor, boundDay.rules).firstReason == InspectionReason.None)
            CheckCards(cards, "west-mine");

        if (mode == 1 && day == 2 && visitor.isImpostor)
        {
            Click("InfraredButton");
            Capture("day2-heat");
            Click("InfraredButton");
        }
        if (mode != 1 || day < 3) return;
        if (day == 4)
        {
            InspectionResult result = InspectionEvaluator.Evaluate(visitor, boundDay.rules);
            Capture("day4-" + result.firstReason);
        }
        if (day == 3 && expected == 3 && visitor.cargoPermit != null) CheckCards(cards, "freight");
        if (day == 4 && expected == 4) CheckCards(cards, "quarantine");
        if (day == 5 && expected == 5) CheckCards(cards, "five-documents");
        if (day >= 5 && visitor.itemVisibility == ItemVisibility.Hidden &&
            !(day == 5 && rounds[day] == 0))
        {
            Click("InfraredButton");
            Require(inspection.QuickPlayHasScanned && screen.text.Contains("夹层") &&
                screen.text.Contains(visitor.controlledItem), "红外开启后缺少夹层线索");
            Require(GameObject.Find("MonitorSilhouette").GetComponent<Image>().enabled, "红外图没切换");
            if (day == 5) Capture("infrared");
            Click("InfraredButton");
            Require(inspection.QuickPlayHasScanned && !screen.text.Contains(visitor.controlledItem),
                "关闭红外时遗失扫描记录或残留夹层线索");
        }
        screen.ForceMeshUpdate();
        Require(!screen.isTextOverflowing && !screen.isTextTruncated, "监控文字超框 " + screen.text);
    }

    private static void CheckRulebook(int day)
    {
        GameObject panel = GameObject.Find("RulebookPanel");
        if (panel == null)
        {
            Click("RulebookButton");
            nextPageAt = Time.unscaledTime + 0.18f;
            return;
        }
        if (Time.unscaledTime < nextPageAt) return;
        int pages = Math.Min(day, 5);
        string title = Samples[samplePage % pages];
        bool found = false;
        foreach (TMP_Text label in panel.GetComponentsInChildren<TMP_Text>())
            if (label.text == title) found = true;
        Require(found, "范本翻页内容错了 " + title);
        if (samplePage == pages)
        {
            Click("CloseRulebook");
            checkedRulebook = true;
            return;
        }
        if (samplePage == pages - 1 && !captured.Contains("rulebook-" + day))
        {
            Capture("rulebook-" + day);
            return;
        }
        Click("SwitchDocumentPage");
        samplePage++;
        nextPageAt = Time.unscaledTime + 0.05f;
    }

    private static void CheckCards(DocumentButton[] cards, string evidence)
    {
        if (captured.Contains(evidence + "-table")) return;
        var pointers = new PointerEventData[cards.Length];
        for (int index = 0; index < cards.Length; index++) pointers[index] = FindCardEdge(cards[index]);
        Capture(evidence + "-table");
        int cardIndex = 0;
        foreach (DocumentButton card in cards)
        {
            var originalParent = card.transform.parent;
            PointerEventData pointer = pointers[cardIndex++];
            card.OnPointerDown(pointer);
            card.OnPointerClick(pointer);
            Require(card.transform.parent.name == "DocumentInspectionArea", "不能点击放大 " + card.name);
            var labels = card.GetComponentsInChildren<TMP_Text>();
            string description = "";
            foreach (TMP_Text label in labels)
            {
                label.ForceMeshUpdate();
                Require(!label.isTextOverflowing && !label.isTextTruncated, "证件字段显示不全 " + label.text);
                description += label.text + " ";
            }
            string title = evidence == "freight" ? "运货许可证" : evidence == "quarantine" ? "检疫认证" : "持械许可证";
            if (evidence == "west-mine")
            {
                if (description.Contains("居民身份证")) Capture("west-mine-id");
                if (description.Contains("入境许可证")) Capture("west-mine-entry");
            }
            else if (description.Contains(title)) Capture(evidence + "-close");
            float scale = card.transform.localScale.x;
            pointer.scrollDelta = Vector2.up;
            card.OnScroll(pointer);
            Require(card.transform.localScale.x > scale, "放大证件不能滚轮缩放");
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, card.transform.position);
            Vector3 before = card.transform.position;
            card.OnBeginDrag(pointer);
            pointer.position += new Vector2(45, -18);
            card.OnDrag(pointer);
            card.OnEndDrag(pointer);
            Require(card.transform.position != before, "放大的证件不能拖动");
            pointer.button = PointerEventData.InputButton.Right;
            card.OnPointerClick(pointer);
            Require(card.transform.parent == originalParent, "右键没有放回桌上");
        }
    }

    private static PointerEventData FindCardEdge(DocumentButton card)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)card.transform;
        var pointer = new PointerEventData(EventSystem.current);
        var hits = new List<RaycastResult>();
        for (int x = 1; x < 10; x++)
        for (int y = 1; y < 5; y++)
        {
            Vector2 point = rect.rect.min + Vector2.Scale(rect.rect.size, new Vector2(x / 10f, y / 5f));
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(point));
            hits.Clear();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count > 0 && hits[0].gameObject.GetComponentInParent<DocumentButton>() == card) return pointer;
        }
        throw new Exception("桌上证件完全被遮住 " + card.name);
    }

    private static bool OverrideChoice(VisitorData current, InspectionResult answer, int day, int mode)
    {
        if (mode == 1 && day == 3 && rounds[day] == 0 && current.storyGroup == "Family_Mother" ||
            mode == 3 && current.storyGroup == "Family_Mother" || mode == 4 && current.storyGroup == "Girl")
        {
            Click("RejectButton");
            return true;
        }
        if (mode == 1 && day == 5 && rounds[day] == 0 && current.itemVisibility == ItemVisibility.Hidden)
        {
            Click("ApproveButton");
            return true;
        }
        if (mode == 1 && day == 6 && rounds[day] == 2 && inspected.Count == 1)
        {
            Click(answer.ExpectedDecision == InspectionDecision.Reject ? "ReportButton" : "RejectButton");
            return true;
        }
        return false;
    }

    private static void ForceClosing()
    {
        // 让真实 Update 走到 18:00，保留当前访客和原场景的收班处理。
        var workday = Object.FindObjectOfType<WorkdayController>();
        typeof(WorkdayController).GetField("endTime", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(workday, Time.unscaledTime - 1f);
    }

    private static void ChooseAudit(int count, bool shouldDraw)
    {
        for (int seed = 0; seed < 1024; seed++)
        {
            UnityEngine.Random.InitState(seed);
            var before = UnityEngine.Random.state;
            int index = UnityEngine.Random.Range(0, count);
            bool selected = UnityEngine.Random.value < 0.5f;
            if (selected == shouldDraw && (!shouldDraw || index == 0))
            {
                auditedIndex = index;
                UnityEngine.Random.state = before;
                return;
            }
        }
        throw new Exception("无法安排指定的抽查");
    }

    private static void CheckSettlement(int day, int mode)
    {
        var records = Object.FindObjectOfType<ScoreTracker>().Records;
        var result = WorkdayProgress.Preview(records);
        Debug.Log($"TEN SETTLE day={day} round={rounds[day]} visitors={result.Count} score={result.TotalScore} " +
            $"correct={result.Correct} audit={result.AuditPenalty}");
        foreach (InspectionRecord row in records)
            Debug.Log($"TEN ROW {day} {row.visitorName} {row.Outcome()} {row.reasons}");
        bool hasNext = GameObject.Find("GoHomeButton") != null;
        Require(hasNext == (day < 6), "进入第五、六天的结算入口错了");
        Require(WorkdayProgress.BillFor(day) == null, "结算预览改写了账单");
        if (mode == 2)
        {
            Require(ReadClock() == "18:00", "到点后没有停在 18:00");
            // 提前收班只保留到最后一名固定剧情访客，第四天第 6 至 8 位不用补办。
            int count = 1;
            if (day == 2) count = 4;
            if (day == 4) count = 5;
            if (day == 5) count = 2;
            if (day == 3) count = Counts[day];
            Require(result.Count == count, "到点后漏办固定剧情或多叫了普通访客");
            Require(ZeroOnCounter(), "到点收班后仍显示有人待办");
        }
        else Require(result.Count == Counts[day], "结算人数和排班不一致");

        foreach (LedgerRow row in Object.FindObjectsOfType<LedgerRow>())
        foreach (TMP_Text label in row.GetComponentsInChildren<TMP_Text>())
        {
            label.ForceMeshUpdate();
            Require(!label.isTextOverflowing && !label.isTextTruncated, "结算文字显示不全 " + label.text);
        }
        if (mode == 1)
        {
            if (day == 3 && rounds[day] == 0)
                Require(result.TotalScore == 6 && !WorkdayProgress.MotherEntered && WorkdayProgress.DaughterEntered,
                    "第一轮拒绝母亲时已有剧情被污染");
            if (day == 4) Require(WorkdayProgress.MotherEntered && fatherLines > 0, "未听到母女进城的对白");
            if (day == 5 && rounds[day] == 0)
                Require(result.TotalScore == 1 && result.Incorrect == 3, "漏扫的三笔没有各扣一分");
            if (day == 6)
            {
                int round = rounds[day];
                Require((audits > 0) == (round > 0), "抽查出场与抽签不符");
                Require(result.TotalScore == (round == 2 ? 6 : 8) &&
                    result.AuditPenalty == (round == 2 ? 1 : 0), "终章问责算错分");
                if (round > 0) Require(records[auditedIndex].isCorrect == (round == 1), "抽查的不是预期记录");
            }
            Capture("settlement-" + day + "-" + rounds[day]);
            int retries = day == 6 ? 2 : 1;
            if (rounds[day] < retries)
            {
                rounds[day]++;
                Click("RestartDayButton");
                return;
            }
        }
        if (hasNext && !(day == 4 && mode >= 3))
        {
            approvedPoints += result.TotalScore;
            Click("GoHomeButton");
        }
        else
        {
            if (mode >= 3) Require(fatherLines > 0, "没有验证到汀易对应分支台词");
            returningToMenu = true;
            Click("MenuButton");
        }
    }

    private static bool ZeroOnCounter()
    {
        Transform digit = GameObject.Find("Digits").transform.GetChild(0);
        for (int index = 0; index < 7; index++)
            if (digit.GetChild(index).gameObject.activeSelf != (index != 6)) return false;
        return true;
    }

    private static void FinishAfterNewGame(string scene, int day)
    {
        if (scene == "MainMenu")
        {
            Click("StartButton");
            return;
        }
        if (scene != "CheckPoint" || day != 1) return;
        Require(WorkdayProgress.ConfirmedScore == 0 && WorkdayProgress.Balance == 0 &&
            WorkdayProgress.Supplies == 0 && !WorkdayProgress.DaughterEntered && !WorkdayProgress.MotherEntered,
            "新局残留前一局的钱、物资、分数或剧情");
        Debug.Log($"TEN PLAY PASS mode={SessionState.GetInt(ModeKey, 0)} visitors={visitors} dialogue={lines}");
        EditorApplication.Exit(0);
    }

    private static void Capture(string name, string anchor = "ApproveButton")
    {
        if (captured.Add(name)) StageFiveEvidence.Capture(name, Evidence, anchor);
    }
}
