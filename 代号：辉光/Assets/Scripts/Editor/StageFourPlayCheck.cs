using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 批处理验收驱动真实场景按钮和离场协程；所有测试覆盖项只在 Play Mode 内生效。
[InitializeOnLoad]
public static class StageFourPlayCheck
{
    private const string Active = "Glow.StageFourPlayCheck";
    private static int run;
    private static int lastFrame;
    private static bool started;
    private static bool working;
    private static bool leaving;
    private static bool sawPlea;
    private static bool sawDirect;
    private static int explanationCount;
    private static int practiceCount;
    private static int openingCount;
    private static int repeatCount;
    private static bool secondDay => run == 1;
    private static int count;
    private static double deadline;
    private static int bookStep;
    private static bool sawDrag;
    private static WorkdayData activeDay;
    private static readonly string[] Actions = { "ReportButton", "ApproveButton", "RejectButton", "RejectButton", "ApproveButton", "ReportButton" };

    static StageFourPlayCheck()
    {
        EditorApplication.update += CheckFrame;
        SceneManager.sceneLoaded += ConfigureScene;
    }

    public static void Run()
    {
        DialogueProperties.Run();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        SessionState.SetBool(Active, true);
        EditorApplication.EnterPlaymode();
    }

    private static void ConfigureScene(Scene scene, LoadSceneMode mode)
    {
        if (!SessionState.GetBool(Active, false) || scene.name != "CheckPoint") return;
        SerializedObject settings = new SerializedObject(UnityEngine.Object.FindObjectOfType<WorkdayController>());
        settings.FindProperty("testSecondWorkday").boolValue = secondDay;
        // 缩短工作日副本，让验收实际走挂钟收班，同时保留项目资产的原始时长。
        string dayField = secondDay ? "secondWorkday" : "workday";
        SerializedProperty dayProperty = settings.FindProperty(dayField);
        WorkdayData day = UnityEngine.Object.Instantiate((WorkdayData)dayProperty.objectReferenceValue);
        activeDay = day;
        // 固定复查旧案例的出错原因。正常抽取和跨日由阶段六的试玩单独验证。
        day.caseLibrary = null;
        day.auditAtClosing = false;
        day.durationSeconds = 12f;
        if (run == 3)
        {
            // 下班时让过期访客仍在解释中，后面保留两位未受理的访客。
            day.durationSeconds = 2f;
            day.visitors[0] = day.visitors[1];
        }
        if (run == 2)
        {
            day.visitors[1] = UnityEngine.Object.Instantiate(day.visitors[1]);
            day.visitors[1].identityCard = null;
        }
        dayProperty.objectReferenceValue = day;
        settings.FindProperty("settleWhenQueueEmptyForTesting").boolValue = run == 2;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static Button ButtonNamed(string name)
    {
        return GameObject.Find(name).GetComponent<Button>();
    }

    internal static void Click(string name)
    {
        Button button = ButtonNamed(name);
        Require(button.IsInteractable(), name + " 不可点");
        Canvas.ForceUpdateCanvases();
        RectTransform rect = (RectTransform)button.transform;
        PointerEventData ev = new PointerEventData(EventSystem.current);
        ev.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(ev, hits);
        Require(hits.Count > 0, name + " 无射线命中 " + ev.position + " screen " + Screen.width + "x" + Screen.height);
        GameObject hit = hits[0].gameObject;
        Require(hit.GetComponentInParent<Button>() == button, name + " 被遮挡 " + hit.name);
        ExecuteEvents.ExecuteHierarchy(hit, ev, ExecuteEvents.pointerClickHandler);
    }

    private static void CheckFrame()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (Time.frameCount <= lastFrame + 1) return;
            lastFrame = Time.frameCount;
            if (!started)
            {
                deadline = EditorApplication.timeSinceStartup + 150;
                started = true;
                Click("StartButton");
                return;
            }
            Require(EditorApplication.timeSinceStartup < deadline, "试玩超时");
            if (SceneManager.GetActiveScene().name != "CheckPoint") return;
            if (GameObject.Find("SettlementPanel") != null)
            {
                CheckSettlement();
                return;
            }
            var controller = UnityEngine.Object.FindObjectOfType<DialogueController>();
            DialogueLine line = controller.CurrentLine;
            if (line == null)
            {
                if (leaving)
                {
                    Require(!GameObject.Find("MonitorBack").GetComponent<Image>().enabled, "离场后背影残留");
                    Require(!ButtonNamed("InfraredButton").interactable && Cards() == 0, "离场未清理");
                    Require(!ButtonNamed("ApproveButton").interactable, "离场时仍能处置");
                    Debug.Log("GLOW EXIT run=" + run + " records=" + count + " cards=0");
                    leaving = false;
                }
                return;
            }
            var scores = UnityEngine.Object.FindObjectOfType<ScoreTracker>();
            Require(scores.Records.Count == count, "记录数量不匹配");
            Require(GameObject.Find("DocumentHelp") == null, "对话与操作提示重叠");
            Require(!leaving, "未经过空窗口就叫号");
            if (line.occasion == DialogueOccasion.Opening && run == 0 && count == 0)
                Require(practiceCount == 1 && sawDrag, "首日跳过教学");
            TMP_Text body = GameObject.Find("Line").GetComponent<TMP_Text>();
            Require(body.text == line.text && !body.isTextOverflowing, "台词显示错误 " + line.text);
            Require(TextOf("ClockDate") == activeDay.rules.currentDate, "挂钟与核验日期不同步");
            if (run == 3 && line.reason == 2 && ReadClock() != "18:00") return;
            Require(ButtonNamed("ApproveButton").interactable == line.isPause, "放行按钮状态错误");
            Require(ButtonNamed("RejectButton").interactable == line.isPause, "拒绝按钮状态错误");
            Require(ButtonNamed("ReportButton").interactable == (line.isPause && secondDay), "上报时机错误");
            if (line.occasion == DialogueOccasion.Opening)
            {
                working = true;
                openingCount++;
                Require(Cards() == 0 && openingCount == count + 1, "提前递证或跳过访客");
                Debug.Log("GLOW ARRIVAL run=" + run + " visitor=" + activeDay.visitors[count].visitorName + " cards=0");
                if (run == 0 && count == 2) StageFiveEvidence.Capture("06-next");
            }
            if (!working)
            {
                CheckSupervisor();
                Require(scores.Records.Count == 0, "教学期间计分");
                Require(ReadClock() == "08:00", "教学提前计时");
                if (line.occasion == DialogueOccasion.Tutorial && line.sequence == 1) Debug.Log("GLOW TUTORIAL " + line.text);
            }
            if (line.condition != DialogueCondition.Continue)
            {
                for (int i = 0; i < 1 + line.sequence % 5; i++) ButtonNamed("DialoguePanel").onClick.Invoke();
                Require(controller.CurrentLine == line, "点击跳过实操");
                PerformAction(line, scores);
                return;
            }
            if (line.nextGroup == "END") leaving = true;
            CheckResponse(line);
            Click("DialoguePanel");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(1);
        }
    }

    // 只在验收中选种子，让过期访客求情、照片不符者直接离开。游戏仍从原概率表抽样。
    private static void SetReplySeed(bool plea)
    {
        for (int seed = 0; seed < 100; seed++)
        {
            UnityEngine.Random.InitState(seed);
            if ((UnityEngine.Random.value >= 0.5f) == plea)
            {
                UnityEngine.Random.InitState(seed);
                return;
            }
        }
        throw new Exception("找不到测试随机种子");
    }

    // 教学的每句台词都要显示同一位督察，两天的普通访客不能复用他的脸。
    private static void CheckSupervisor()
    {
        VisitorData supervisor = UnityEngine.Object.FindObjectOfType<DialogueTrigger>().Supervisor;
        Image front = GameObject.Find("VisitorPhoto").GetComponent<Image>();
        Require(front.enabled && front.sprite == supervisor.frontPortrait &&
            AssetDatabase.GetAssetPath(front.sprite) == "Assets/Art/Characters/Visitor01.png", "督察立绘错误");
        Require(supervisor.backPlaceholder.name == "Visitor01Back", "督察背影错误");
        if (!secondDay)
        {
            Image photo = GameObject.Find("IdentityCard/PhotoImage").GetComponent<Image>();
            Require(photo.enabled && photo.sprite == supervisor.appearance &&
                AssetDatabase.GetAssetPath(photo.sprite) == "Assets/Art/Characters/Visitor01IdentityPhoto.png",
                "督察证件照错误");
        }
        foreach (VisitorData visitor in activeDay.visitors)
        {
            Require(visitor.frontPortrait != supervisor.frontPortrait && visitor.appearance != supervisor.appearance
                && visitor.backPlaceholder != supervisor.backPlaceholder, "普通访客误用了督察素材");
        }
    }

    private static Button HitButton(Transform panel, Vector2 point)
    {
        PointerEventData pointer = new PointerEventData(EventSystem.current);
        pointer.position = RectTransformUtility.WorldToScreenPoint(null, panel.TransformPoint(point));
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0) return null;
        return hits[0].gameObject.GetComponentInParent<Button>();
    }

    // 用原画上的中心和半径取样，避免按钮矩形本身放错了还测不出来。
    private static void CheckOval(string buttonName, string spriteName, Vector2 center, Vector2 radius)
    {
        Button button = ButtonNamed(buttonName);
        Transform panel = button.transform.parent;
        Require(button.image.sprite.name == spriteName, buttonName + " 面板切片错误");
        Require(HitButton(panel, center) == button, buttonName + " 中心不可点");
        for (int degrees = 0; degrees < 360; degrees += 5)
        {
            float angle = degrees * Mathf.Deg2Rad;
            Vector2 edge = new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y);
            Require(HitButton(panel, center + edge * 0.995f) == button, buttonName + " 漏点 " + degrees);
            Require(HitButton(panel, center + edge * 1.005f) == null, buttonName + " 越界 " + degrees);
        }
        for (int y = -60; y <= 60; y += 5)
            Require(HitButton(panel, new Vector2(3.6f, y)) == null, "两键间隙可以触发处置");
        Debug.Log("GLOW PROPERTY PASS " + buttonName + " " + spriteName + " angles=72 gap=25");
    }

    private static int Cards()
    {
        return UnityEngine.Object.FindObjectsOfType<DocumentButton>().Length;
    }

    // 从实际指针反推 08:00 到 18:00 的时间，同时核对两根针有没有走散。
    internal static float ReadClockMinutes()
    {
        Transform clock = GameObject.Find("Clock").transform;
        float hourAngle = clock.Find("HourHand").localEulerAngles.z;
        float minuteAngle = clock.Find("MinuteHand").localEulerAngles.z;
        float minutes = (360f - hourAngle) * 2f;
        // 旋转角反算有微小浮点误差，避免把 07:59:59.999 当成晚上。
        if (minutes < 480f - 0.001f) minutes += 720f;
        float error = Mathf.DeltaAngle(minuteAngle, -6f * (minutes % 60));
        Require(Mathf.Abs(error) < 0.1f, "时针和分针不同步");
        return minutes;
    }

    internal static string ReadClock()
    {
        int minutes = Mathf.FloorToInt(ReadClockMinutes() + 0.001f);
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }

    private static string TextOf(string name)
    {
        return GameObject.Find(name).GetComponent<TMP_Text>().text;
    }

    private static void PerformAction(DialogueLine line, ScoreTracker scores)
    {
        Debug.Log("GLOW ACTION " + line.condition + " cards=" + Cards() + " text=" + line.text);
        switch (line.condition)
        {
            case DialogueCondition.DragDocument:
                if (run == 0) StageFiveEvidence.Capture("01-tutorial");
                DocumentButton card = UnityEngine.Object.FindObjectOfType<DocumentButton>();
                PointerEventData drag = new PointerEventData(EventSystem.current);
                drag.position = RectTransformUtility.WorldToScreenPoint(null, card.transform.position);
                card.OnBeginDrag(drag);
                card.OnEndDrag(drag);
                Require(!ButtonNamed("DialoguePanel").interactable, "静止松开跳过教学");
                card.OnBeginDrag(drag);
                drag.position += new Vector2(45, 12);
                card.OnDrag(drag);
                card.OnEndDrag(drag);
                sawDrag = true;
                break;
            case DialogueCondition.ViewIdentity:
            case DialogueCondition.ViewPermit:
                if (bookStep == 0)
                {
                    Click("RulebookButton");
                    bookStep++;
                }
                else if (secondDay && bookStep == 1)
                {
                    Click("SwitchDocumentPage");
                    Click("SwitchDocumentPage");
                    Click("CloseRulebook");
                    // 无论翻页多少次，只要本次打开时看过许可证，关闭就可以继续。
                    for (int turns = 0; turns <= 8; turns++)
                    {
                        RulebookUI book = UnityEngine.Object.FindObjectOfType<RulebookUI>();
                        book.Open();
                        bool viewed = false;
                        void Remember(bool hasViewed) { viewed = hasViewed; }
                        book.PageClosed += Remember;
                        for (int i = 0; i < turns; i++) book.TogglePage();
                        book.Close();
                        book.PageClosed -= Remember;
                        Require(viewed == (turns > 0), "翻页记录丢失 " + turns);

                    }
                    Debug.Log("GLOW PROPERTY PASS rulebook page turns=0..8");
                    bookStep = 0;
                }
                else
                {
                    Click("CloseRulebook");
                    bookStep = 0;
                }
                break;
            case DialogueCondition.UseInfrared:
                Click("InfraredButton");
                Require(TextOf("ScreenLabel").Contains("红外"), "红外教学失败");
                StageFiveEvidence.Capture("08-infrared");
                break;
            case DialogueCondition.Decide:
                if (!working)
                {
                    Require(sawDrag && Cards() == 1, "未完成练习");
                    if (run == 0)
                    {
                        Canvas.ForceUpdateCanvases();
                        CheckOval("ApproveButton", "ApprovePanel", new Vector2(-83.1f, 0.25f), new Vector2(84.6f, 38.35f));
                        CheckOval("RejectButton", "RejectPanel", new Vector2(90.55f, -0.2f), new Vector2(84.8f, 39.4f));
                        Require(ButtonNamed("ReportButton").image.sprite.name == "ReportPanel", "上报图片被改动");
                        StageFiveEvidence.Capture("01b-supervisor");
                    }
                    practiceCount++;
                    if (run == 0) Click("ApproveButton");
                    else Click("RejectButton");
                    Require(scores.Records.Count == 0, "练习计分");
                    return;
                }
                // 等纸张显示一帧再点击，避免同一帧里刚打开就翻页，UI 还没收到鼠标事件。
                if (run < 2 && bookStep == 0)
                {
                    Click("RulebookButton");
                    bookStep++;
                    return;
                }
                if (secondDay && bookStep == 1)
                {
                    Click("SwitchDocumentPage");
                    bookStep++;
                    return;
                }
                bookStep = 0;
                Submit(scores);
                break;
        }
    }

    private static void Submit(ScoreTracker scores)
    {
        int expectedCards = 1;
        if (secondDay && activeDay.visitors[count].entryPermit != null) expectedCards++;
        if (run == 2 && count == 1) expectedCards = 0;
        Require(Cards() == expectedCards, "递证数量不符");
        if (count == 0 && run < 2)
        {
            VisitorData first = activeDay.visitors[0];
            Image photo = GameObject.Find("IdentityCard/PhotoImage").GetComponent<Image>();
            Require(photo.enabled && photo.sprite != null && photo.sprite == first.appearance &&
                photo.sprite != first.frontPortrait, "第一位访客应使用本人的单独证件照");
            Require(GameObject.Find("VisitorPhoto").GetComponent<Image>().sprite == first.frontPortrait,
                "教学结束后窗口没有切换到第一位访客");
            Debug.Log("GLOW PROPERTY PASS first visitor day=" + (run + 1) + " photo=" + photo.sprite.name);
        }
        if (run == 0 && count == 0) StageFiveEvidence.Capture("01c-first-visitor");
        if (run == 0 && count == 1) StageFiveEvidence.Capture("02-documents");
        TMP_Text label = GameObject.Find("ScreenLabel").GetComponent<TMP_Text>();
        Image window = GameObject.Find("MonitorWindow").GetComponent<Image>();
        Image back = GameObject.Find("MonitorBack").GetComponent<Image>();
        Image heat = GameObject.Find("MonitorSilhouette").GetComponent<Image>();
        Button infrared = ButtonNamed("InfraredButton");
        Require(window.enabled && window.sprite != null && back.enabled && back.sprite != null, "缺少窗口或背影");
        Require(back.sprite == activeDay.visitors[count].backPlaceholder, "背影与来访者配置不符");
        Require(!heat.enabled && label.text == string.Empty, "新访客未复位");
        Require(infrared.interactable == secondDay, "红外按钮开放时间错误");
        if (secondDay)
        {
            infrared.onClick.Invoke();
            Require(!window.enabled && !back.enabled && heat.enabled && heat.sprite != null, "红外画面切换失败");
            Require(label.text.Contains("红外") && label.text.Contains("两处") == (count >= 4), "红外线索不匹配");
            if (count == 1)
            {
                infrared.onClick.Invoke();
                Require(window.enabled && back.enabled && !heat.enabled && label.text == string.Empty, "未切回普通画面");
            }
        }

        // 前两轮直接在范本旁点击处置，连同 UI 遮挡一起测。其余轮次保留关着范本的路径。
        if (run < 2)
        {
            Require(GameObject.Find("RulebookPanel") != null, "处置前范本已关闭");
            if (secondDay)
                Require(TextOf("SampleIdentity/TypeText") == "入境许可证格式示意", "范本翻页失败");
            Require(ButtonNamed("ApproveButton").IsInteractable(), "范本禁用了放行");
            Require(ButtonNamed("RejectButton").IsInteractable(), "范本禁用了拒绝");
            Require(ButtonNamed("ReportButton").IsInteractable() == secondDay, "范本改变了上报权限");
        }
        string action = "RejectButton";
        if (secondDay) action = Actions[count];
        else if (run == 0 && count == 0) action = "ApproveButton";
        // 新表在按下拒绝时就选定整组回应，需在点击前固定随机结果。
        if (run == 0 && action == "RejectButton") SetReplySeed(count == 1);
        Click(action);
        if (run < 2)
        {
            Require(scores.Records.Count == count + 1, "打开范本时点击处置未记账");
            Click("CloseRulebook");
            Require(!ButtonNamed("ApproveButton").IsInteractable() &&
                !ButtonNamed("RejectButton").IsInteractable() &&
                !ButtonNamed("ReportButton").IsInteractable(), "关闭范本后可以重复处置");
            Debug.Log("GLOW RULEBOOK PASS " + action);
        }
        InspectionController inspection = UnityEngine.Object.FindObjectOfType<InspectionController>();
        for (int i = 0; i <= count + run; i++)
        {
            inspection.Approve();
            inspection.Reject();
            inspection.Report();
            repeatCount += 3;
        }
        count++;
        Require(scores.Records.Count == count, "连点产生重复记录");
        Require(Cards() == expectedCards && inspection.HasVisitor, "回应前已清场");
        InspectionRecord last = scores.Records[count - 1];
        if (secondDay)
        {
            Require(last.documentsValid == (count != 3 && count != 4), "证件判定错误 " + last.visitorId);
            Require(last.shouldReport == (count >= 5), "身份判定错误");
            Require(last.isCorrect == (count != 1 && count != 5), "处置判定错误");
        }
        Debug.Log("GLOW SUBMIT " + last.visitorName + " " + last.decision + " records=" + count);
    }

    private static void CheckResponse(DialogueLine line)
    {
        if (line.occasion == DialogueOccasion.Opening) return;
        if (line.occasion == DialogueOccasion.Tutorial && line.nextGroup != "END") return;
        if (line.reason >= 0)
        {
            explanationCount++;
            if (run == 0 && count == 2)
            {
                Require(line.reason == 2, "过期原因错误");
                StageFiveEvidence.Capture("03-expired");
            }
            if (run == 0 && count == 3) Require(line.reason == 3, "照片原因错误");
            if (secondDay && count == 3) Require(line.reason == 8, "缺证原因错误");
            if (secondDay && count == 4) Require(line.reason == 14, "两证不同名原因错误");
            if (run == 2 && count == 2) Require(line.text == "没有证件，不能通行", "无证解释错误");
        }
        if (run == 2 && count == 1 && line.sequence > 1)
        {
            Require(line.occasion == DialogueOccasion.WrongRejection, "误拒编造原因");
            if (line.sequence == 2) StageFiveEvidence.Capture("08-wrong-rejection");
        }
        if (line.occasion == DialogueOccasion.Reaction)
        {
            if (line.nextGroup != "END")
            {
                sawPlea = true;
                if (run == 0 && count == 2) StageFiveEvidence.Capture("04-plea");
            }
            else
            {
                sawDirect = true;
                if (run == 0) StageFiveEvidence.Capture("06b-direct");
            }
            if (run == 0) Require((count == 2) == (line.nextGroup != "END"), "回应不匹配");
        }
        if (run == 0 && line.text.StartsWith("下次再来吧")) StageFiveEvidence.Capture("05-answer");
        Debug.Log("GLOW REPLY " + line.text);
    }

    private static void CheckSettlement()
    {
        string details = TextOf("ResultReasonText");
        Require(!details.Contains("。。") && !details.Contains("。；"), "结算原因出现重复标点");
        string summary = details.Split('\n')[0];
        Debug.Log("GLOW SETTLED run=" + run + " " + summary);
        if (run == 3)
        {
            Require(count == 1 && summary.Contains("正确 1") && ReadClock() == "18:00", "收班中断或多叫号");
            Require(practiceCount == 3 && sawPlea && sawDirect && explanationCount == 7, "分支覆盖不足");
            Debug.Log("GLOW PLAY PASS visits=13 tutorials=4 direct=true plea=true closing=true repeatedInputs=" + repeatCount);
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(0);
            return;
        }
        if (secondDay) Require(count == 6 && summary.Contains("正确 4"), "第二天结算错误");
        else Require(count == 3, "第一天记录数量错误");
        if (run < 2) Require(ReadClock() == "18:00", "未到点就结算");
        if (run == 0)
        {
            Require(summary.Contains("正确 3"), "第一天结算错误");
            StageFiveEvidence.Capture("07-settlement");
        }
        run++;
        count = 0;
        openingCount = 0;
        working = false;
        sawDrag = false;
        leaving = false;
        SceneManager.LoadScene("CheckPoint");
    }
}
