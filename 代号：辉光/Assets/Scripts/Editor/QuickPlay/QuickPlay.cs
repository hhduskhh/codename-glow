using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// 仅在 Unity 编辑器中运行。复用场景试玩的按钮点击检查，不直接修改分数、名单或场景进度。
[InitializeOnLoad]
internal static class QuickPlay
{
    internal enum Mode { Off, ManualDecision, Automatic }

    private const string MenuPath = ProjectPaths.MainMenu;
    private const string PendingMode = "Glow.QuickPlay.Pending";
    private const string PreviousScene = "Glow.QuickPlay.PreviousScene";
    internal static Mode CurrentMode { get; private set; }
    internal static string Status { get; private set; } = "请选择试玩方式。";
    // 进入播放时 Unity 会重载脚本，保留本次打开编辑器时设置的速度。
    internal static float StepSeconds
    {
        get { return SessionState.GetFloat("Glow.QuickPlay.Interval", 0.18f); }
        set { SessionState.SetFloat("Glow.QuickPlay.Interval", value); }
    }

    private static double nextStep;
    private static int lastFrame;
    private static bool startedGame;
    private static bool turnedPage;
    private static DialogueController dialogue;
    private static InspectionController inspection;

    static QuickPlay()
    {
        EditorApplication.playModeStateChanged += PlayModeChanged;
    }

    internal static void Start(Mode mode)
    {
        if (EditorApplication.isPlaying)
        {
            if (CurrentMode == Mode.Off)
            {
                startedGame = SceneManager.GetActiveScene().name != "MainMenu";
                turnedPage = false;
            }
            CurrentMode = mode;
            Status = "继续当前进度";
            nextStep = EditorApplication.timeSinceStartup + 0.3;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        // 只替换这一次的播放入口。SessionState 能跨过进入播放时的脚本重载。
        SceneAsset menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath);
        if (menu == null) throw new InvalidOperationException("找不到主菜单场景");
        SceneAsset previous = EditorSceneManager.playModeStartScene;
        string path = "";
        if (previous != null) path = AssetDatabase.GetAssetPath(previous);
        SessionState.SetString(PreviousScene, path);
        SessionState.SetInt(PendingMode, (int)mode);
        EditorSceneManager.playModeStartScene = menu;
        EditorApplication.EnterPlaymode();
    }

    private static void RestoreStartScene()
    {
        if (SessionState.GetInt(PendingMode, 0) == 0) return;
        string path = SessionState.GetString(PreviousScene, "");
        SceneAsset previous = null;
        if (path != "") previous = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        EditorSceneManager.playModeStartScene = previous;
        SessionState.EraseInt(PendingMode);
        SessionState.EraseString(PreviousScene);
    }

    private static void PlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            Mode mode = (Mode)SessionState.GetInt(PendingMode, 0);
            RestoreStartScene();
            if (mode != Mode.Off) Start(mode);
        }
        if (change == PlayModeStateChange.ExitingPlayMode || change == PlayModeStateChange.EnteredEditMode)
            Stop("请选择试玩方式。");
    }

    internal static void Stop(string message)
    {
        RestoreStartScene();
        CurrentMode = Mode.Off;
        Status = message;
    }

    internal static void OnLog(string message, string stackTrace, LogType type)
    {
        if (CurrentMode == Mode.Off) return;
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            Stop("检测到报错，已停止快进。请查看 Console。");
    }

    // 工具窗口关闭后不再调用。一次最多执行一个动作，等 Unity 更新完画面再尝试下一步。
    internal static void Tick()
    {
        if (CurrentMode == Mode.Off || !EditorApplication.isPlaying || EditorApplication.isPaused) return;
        if (EditorApplication.isCompiling || Time.frameCount == lastFrame) return;
        if (EditorApplication.timeSinceStartup < nextStep) return;
        lastFrame = Time.frameCount;
        nextStep = EditorApplication.timeSinceStartup + StepSeconds;
        try
        {
            Advance();
        }
        catch (Exception error)
        {
            Stop("已交还操作：" + error.Message);
            Debug.LogException(error);
        }
    }

    private static void Advance()
    {
        if (StoryTransition.Current != null)
        {
            Status = "正在阅读过场剧情";
            if (CurrentMode == Mode.Automatic) StoryTransition.Current.Advance();
            return;
        }
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "MainMenu")
        {
            if (startedGame)
            {
                Stop("已回主菜单。");
                return;
            }
            startedGame = true;
            Click("StartButton", "开始第一天");
            return;
        }

        bool automatic = CurrentMode == Mode.Automatic;
        if (scene == "Home")
        {
            Status = "在家中，点击「开始下一天」。";
            if (automatic) AdvanceHome();
            return;
        }
        if (scene != "CheckPoint")
        {
            Stop("当前场景不支持快速试玩。");
            return;
        }
        MilkFrogBadgeView badge = UnityEngine.Object.FindObjectOfType<MilkFrogBadgeView>();
        if (badge != null && badge.IsBusy)
        {
            Status = badge.IsPreviewOpen ? "点击徽章周围空白处收起" : "等待奶蛙徽章动画";
            if (automatic && badge.IsPreviewOpen) DismissMilkFrogBadge();
            return;
        }
        if (GameObject.Find("SettlementPanel"))
        {
            if (!GameObject.Find("GoHomeButton"))
            {
                Stop("已到最后一天结算，可重开或返回主菜单。");
                return;
            }
            Status = "本班已结算，可重开或回家。";
            if (automatic) Click("GoHomeButton", "回家");
            return;
        }
        if (GameObject.Find("WaitButton"))
        {
            Status = "名单已办完，点击「等到下班」。";
            if (automatic) Click("WaitButton", "等到下班");
            return;
        }
        if (dialogue == null) dialogue = UnityEngine.Object.FindObjectOfType<DialogueController>();
        DialogueLine line = dialogue.CurrentLine;
        if (line == null)
        {
            Status = "等待下一位访客";
            return;
        }

        // 手动核验时允许一直开着范本，处置后照常快进回应。全自动和教学仍等待玩家看完。
        bool viewingSample = line.condition == DialogueCondition.ViewIdentity ||
                             line.condition == DialogueCondition.ViewPermit;
        bool waitForReader = automatic || line.occasion == DialogueOccasion.Tutorial;
        if (waitForReader && !viewingSample && GameObject.Find("RulebookPanel"))
        {
            Status = "关闭范本后继续";
            return;
        }

        switch (line.condition)
        {
            case DialogueCondition.Continue:
                Click("DialoguePanel", "快进对话");
                break;
            case DialogueCondition.DragDocument:
                DragCard();
                break;
            case DialogueCondition.ViewIdentity:
            case DialogueCondition.ViewPermit:
                ViewSample(line.condition);
                break;
            case DialogueCondition.UseInfrared:
                Click("InfraredButton", "试用红外");
                break;
            case DialogueCondition.Decide:
                if (line.occasion == DialogueOccasion.Tutorial)
                    Click("ApproveButton", "完成督察练习");
                else if (automatic)
                    Decide();
                else
                    Status = "轮到你核验，处置后会继续快进。";
                break;
            default:
                Stop("遇到新的教学操作，请手动完成。");
                break;
        }
    }

    // 自动试玩仍走实际按钮：打开商店逐件补货，合适时用药，关闭商店后换日。
    internal static void AdvanceHome()
    {
        if (GameObject.Find("FamilyShopModal"))
        {
            if (WorkdayProgress.WaterStock == 0 && PlayCheckTools.ButtonNamed("BuyWaterButton").IsInteractable())
                Click("BuyWaterButton", "买今晚的水");
            else if (WorkdayProgress.FoodStock == 0 && PlayCheckTools.ButtonNamed("BuyFoodButton").IsInteractable())
                Click("BuyFoodButton", "买今晚的食物");
            else if (WorkdayProgress.IsSick && WorkdayProgress.MedicineStock == 0 && PlayCheckTools.ButtonNamed("BuyMedicineButton").IsInteractable())
                Click("BuyMedicineButton", "购买药品");
            else Click("CloseShopButton", "关闭商店");
            return;
        }
        if (!PlayCheckTools.ButtonNamed("NextDayButton").IsInteractable()) return;
        if (WorkdayProgress.IsSick && WorkdayProgress.MedicineStock > 0)
        {
            Click("UseMedicineButton", "给家人用药");
            return;
        }
        int money = WorkdayProgress.Balance;
        bool need = (WorkdayProgress.WaterStock == 0 && money >= WorkdaySummary.WaterPrice) ||
                    (WorkdayProgress.FoodStock == 0 && money >= WorkdaySummary.FoodPrice) ||
                    (WorkdayProgress.IsSick && WorkdayProgress.MedicineStock == 0 && money >= WorkdaySummary.MedicinePrice);
        if (need) Click("BuySupplyButton", "打开物资商店");
        else Click("NextDayButton", "开始第 " + (WorkdayProgress.DayNumber + 1) + " 天");
    }

    // 检视遮罩中心是物品本身。自动测试玩家真正点击左侧空白，不直接调用业务逻辑。
    internal static void DismissMilkFrogBadge()
    {
        var overlay = GameObject.Find("MilkFrogBadgePreview");
        var button = overlay.GetComponent<UnityEngine.UI.Button>();
        PlayCheckTools.Require(button.IsInteractable(), "徽章检视尚未完成");
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)overlay.transform;
        var local = new Vector2(rect.rect.xMin + rect.rect.width * 0.12f, rect.rect.center.y);
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local)),
            button = PointerEventData.InputButton.Left
        };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        PlayCheckTools.Require(hits.Count > 0 && hits[0].gameObject == overlay, "徽章遮罩空白处被遮挡");
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    private static void Click(string button, string status)
    {
        Status = status;
        PlayCheckTools.Click(button);
    }

    private static void DragCard()
    {
        Status = "拖动教学证件";
        DocumentButton card = UnityEngine.Object.FindObjectOfType<DocumentButton>();
        PointerEventData drag = new PointerEventData(EventSystem.current);
        drag.position = RectTransformUtility.WorldToScreenPoint(null, card.transform.position);
        card.OnBeginDrag(drag);
        drag.position += new Vector2(45, 16);
        card.OnDrag(drag);
        card.OnEndDrag(drag);
    }

    private static void ViewSample(DialogueCondition condition)
    {
        if (!GameObject.Find("RulebookPanel"))
        {
            turnedPage = false;
            Click("RulebookButton", "查看范本");
        }
        else if (condition == DialogueCondition.ViewPermit && !turnedPage)
        {
            Click("SwitchDocumentPage", "查看许可证");
            turnedPage = true;
        }
        else Click("CloseRulebook", "关闭范本");
    }

    private static void Decide()
    {
        if (inspection == null) inspection = UnityEngine.Object.FindObjectOfType<InspectionController>();
        InspectionResult result = inspection.QuickPlayResult;
        if (result == null) throw new InvalidOperationException("处置按钮和核验状态不同步");
        if (result.needsInfraredScan && !inspection.QuickPlayHasScanned)
        {
            Click("InfraredButton", "检查夹层");
            return;
        }
        // 用正常处置按钮，包括上报前的红外观察，保留回应、离场和记账流程。
        if (result.ExpectedDecision == InspectionDecision.Report)
        {
            if (!GameObject.Find("MonitorSilhouette").GetComponent<UnityEngine.UI.Image>().enabled)
                Click("InfraredButton", "查看红外异常");
            else Click("ReportButton", "上报");
        }
        else if (result.ExpectedDecision == InspectionDecision.Approve)
            Click("ApproveButton", "放行");
        else Click("RejectButton", "拒绝");
    }
}
