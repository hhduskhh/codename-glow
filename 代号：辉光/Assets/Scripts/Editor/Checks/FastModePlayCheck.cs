using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;
using static PlayCheckTools;
using Object = UnityEngine.Object;

// 从主菜单点选快速模式；自动化脚本扮演测试玩家，游戏本身不做选择。
[InitializeOnLoad]
public static class FastModePlayCheck
{
    private const string Key = "Glow.FastModeCheck";
    private const string Evidence = "Logs/FastMode";
    private static int phase, lastFrame;
    private static double deadline;
    private static float nextAction, seenAt;
    private static DialogueLine seenLine;
    private static VisitorData seenVisitor;
    private static bool forcedFailure, sawRestart, sawMerchant, clickedDecision, permitPage;
    private static int ledgerBefore;
    private static readonly int[] Counts = {0, 3, 11, 9, 10, 9, 13};
    static FastModePlayCheck() { EditorApplication.update += Tick; }

    private static bool SuppressStillEvidence => SessionState.GetBool("Glow.FastModeSuppressStillEvidence",false);

    public static void RunWithoutScreenshots()
    {
        SessionState.SetBool("Glow.FastModeSuppressStillEvidence",true);
        Run();
    }

    public static void Run()
    {
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene(ProjectPaths.MainMenu);
        EditorApplication.EnterPlaymode();
    }

    private static void ToggleByClick(Toggle toggle)
    {
        Canvas.ForceUpdateCanvases();
        RectTransform rect = (RectTransform)toggle.transform;
        var evt = new PointerEventData(EventSystem.current);
        evt.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(evt, hits);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Toggle>() == toggle, "toggle blocked");
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, evt, ExecuteEvents.pointerClickHandler);
    }

    private static void CheckMenu(bool enterFast)
    {
        Click("OptionsButton");
        Toggle toggle = GameObject.Find("FastModeToggle").GetComponent<Toggle>();
        Require(toggle.isOn == FastMode.Enabled && !toggle.isOn, "default off");
        var labels = new[] {"FastModeLabel","FastModeHint","FastModeState"};
        foreach (string name in labels)
        {
            TMP_Text label = GameObject.Find(name).GetComponent<TMP_Text>();
            label.ForceMeshUpdate();
            Require(!label.isTextOverflowing && label.rectTransform.rect.width > 0, "label layout "+name);
        }
        if (!SuppressStillEvidence) StageFiveEvidence.Capture("options-off", Evidence, "FastModeToggle");
        ToggleByClick(toggle);
        Require(toggle.isOn && FastMode.Enabled && GameObject.Find("FastModeState").GetComponent<TMP_Text>().text == "开", "enable");
        if (!SuppressStillEvidence) StageFiveEvidence.Capture("options-on", Evidence, "FastModeToggle");
        if (!enterFast)
        {
            ToggleByClick(toggle);
            Require(!toggle.isOn && !FastMode.Enabled, "disable");
        }
        Click("BackButton");

        Debug.Log("FAST MENU PASS mode="+FastMode.Enabled);
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Key,false) || lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        try
        {
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 300;
            Require(EditorApplication.timeSinceStartup < deadline,"timeout phase="+phase+" day="+WorkdayProgress.DayNumber);
            if (Time.unscaledTime < nextAction) return;
            string scene = SceneManager.GetActiveScene().name;
            if (phase == 0)
            {
                if (scene != "MainMenu" || GameObject.Find("OptionsButton") == null) return;
                CheckMenu(false);
                phase = 10;
                nextAction = Time.unscaledTime+0.25f;
                return;
            }
            if (phase == 10 || phase == 20)
            {
                Click("StartButton");
                phase = phase == 10 ? 1 : 3;
                Delay();
                return;
            }
            if (phase == 1)
            {
                if (StoryTransition.Current != null) { StoryTransition.Current.Advance(); return; }
                if (scene != "CheckPoint") return;
                DialogueLine line = Object.FindObjectOfType<DialogueController>().CurrentLine;
                if (line == null) return;
                if (seenLine == null) { seenLine = line; seenAt = Time.unscaledTime; return; }
                Require(line == seenLine, "normal dialogue advanced without click");
                if (Time.unscaledTime-seenAt < 0.6f) return;
                Debug.Log("FAST OFF PASS normal dialogue waits");
                scene = "MainMenu";
                SceneManager.LoadScene(scene);
                phase = 2;
                seenLine = null;
                nextAction = Time.unscaledTime+0.25f;
                return;
            }
            if (phase == 2)
            {
                if (scene != "MainMenu" || GameObject.Find("OptionsButton") == null) return;
                CheckMenu(true);
                phase = 20;
                nextAction = Time.unscaledTime+0.25f;
                return;
            }
            if (phase == 4)
            {
                if (scene != "MainMenu") return;
                Require(WorkdayProgress.DayNumber == 1 && WorkdayProgress.RecordsFor(4).Count == 0 && !WorkdayProgress.HasMerchantBlackCard, "new game reset");
                Debug.Log("FAST FULL PLAY PASS all six days, retry, manual gates, merchant flag and reset");
                SessionState.SetBool(Key,false);
                EditorApplication.Exit(0);
                return;
            }
            Require(FastMode.Enabled && StoryTransition.Current == null, "fast transition not skipped");
            int day = WorkdayProgress.DayNumber;
            if (scene == "Home")
            {
                Require(WorkdayProgress.RecordsFor(day).Count == Counts[day], "commit count day "+day);
                Require(WorkdayProgress.BillFor(day)!=null, "bill missing");
                if (day == 4)
                {
                    Require(sawMerchant && WorkdayProgress.HasMerchantBlackCard, "merchant cross-day flag");
                    if (!SuppressStillEvidence) StageFiveEvidence.Capture("day4-home", Evidence, "NextDayButton");
                }
                QuickPlay.AdvanceHome();
                Delay();
                return;
            }
            if (scene != "CheckPoint") return;
            // 快速模式仍由测试玩家操作徽章检视，不由游戏自动收起。
            MilkFrogBadgeView badge = Object.FindObjectOfType<MilkFrogBadgeView>();
            if (badge != null && badge.IsBusy)
            {
                if (badge.IsPreviewOpen) QuickPlay.DismissMilkFrogBadge();
                return;
            }
            if (GameObject.Find("RestartGame") != null)
            {
                Require(forcedFailure && !sawRestart && day == 2, "unexpected failure");
                Require(WorkdayProgress.RecordsFor(2).Count==0, "failed day committed");
                Click("RestartGame");
                sawRestart = true;
                seenVisitor = null;
                seenLine = null;
                Debug.Log("FAST RESTART PASS");
                Delay();
                return;
            }
            if (GameObject.Find("Attack") != null) return;
            var tracker = Object.FindObjectOfType<ScoreTracker>();
            if (GameObject.Find("SettlementPanel") != null)
            {
                Require(tracker.Records.Count == Counts[day], "settlement count day "+day);
                var ids = new HashSet<string>();
                foreach(var row in tracker.Records)
                    Require(ids.Add(row.visitorId), "duplicate ledger "+row.visitorId);
                Debug.Log("FAST SETTLEMENT PASS day="+day+" count="+tracker.Records.Count);
                if(day==6)
                {
                    Require(sawRestart && sawMerchant, "missing coverage");
                    if (!SuppressStillEvidence) StageFiveEvidence.Capture("day6-settlement", Evidence, "MenuButton");
                    Click("MenuButton");
                    phase=4;
                    Delay();
                    return;
                }
                Click("GoHomeButton");
                Delay();
                return;
            }
            if (GameObject.Find("WaitButton") != null) { Click("WaitButton"); Delay(); return; }

            var dialogue = Object.FindObjectOfType<DialogueController>();
            var inspection = Object.FindObjectOfType<InspectionController>();
            DialogueLine current = dialogue.CurrentLine;
            if (current == null || inspection.IsDead) return;
            if (current.condition == DialogueCondition.Continue && !current.isPause) return; // game auto-advances
            if (current != seenLine)
            {
                seenLine = current;
                seenAt = Time.unscaledTime;
                permitPage = false;
                return;
            }
            if (Time.unscaledTime-seenAt < .35f) return; // prove manual gate waits
            switch (current.condition)
            {
                case DialogueCondition.DragDocument:
                    var card = Object.FindObjectOfType<DocumentButton>();
                    Require(card!=null, "tutorial document missing");
                    var drag = new PointerEventData(EventSystem.current);
                    drag.position=RectTransformUtility.WorldToScreenPoint(null,card.transform.position);
                    card.OnBeginDrag(drag); drag.position+=new Vector2(45,16); card.OnDrag(drag); card.OnEndDrag(drag);
                    Debug.Log("FAST MANUAL DRAG PASS");
                    break;
                case DialogueCondition.ViewIdentity:
                case DialogueCondition.ViewPermit:
                    if (GameObject.Find("RulebookPanel")==null) Click("RulebookButton");
                    else if(current.condition==DialogueCondition.ViewPermit && !permitPage)
                    { Click("SwitchDocumentPage"); permitPage=true; }
                    else Click("CloseRulebook");
                    break;
                case DialogueCondition.UseInfrared:
                    Click("InfraredButton");
                    break;
                case DialogueCondition.Decide:
                    if (current.occasion==DialogueOccasion.Tutorial) { Click("ApproveButton"); break; }
                    InspectionResult answer = inspection.QuickPlayResult;
                    if(answer==null) return;
                    VisitorData visitor=Object.FindObjectOfType<VisitorSpawner>().Current;
                    if(visitor!=seenVisitor)
                    {
                        seenVisitor=visitor;
                        ledgerBefore=tracker.Records.Count;
                        clickedDecision=false;
                        seenAt=Time.unscaledTime;
                        return;
                    }
                    if(clickedDecision) return;
                    Require(tracker.Records.Count==ledgerBefore, "automatic decision");
                    if(day==2 && !forcedFailure && visitor.storyVisit!=null &&
                        visitor.storyVisit.AttacksImmediately(InspectionDecision.Reject))
                    {
                        forcedFailure=true; clickedDecision=true;
                        Click("RejectButton"); break;
                    }
                    if(day==4 && visitor.storyGroup=="WM")
                    {
                        Require(!visitor.isImpostor && answer.ExpectedDecision==InspectionDecision.Approve, "merchant data");
                        if(!inspection.QuickPlayHasScanned)
                        {
                            Click("InfraredButton");
                            CheckHeatSources(false);
                            if (!SuppressStillEvidence) StageFiveEvidence.Capture("merchant-infrared",Evidence,"ApproveButton");
                            return;
                        }
                        sawMerchant=true;
                    }
                    if((answer.needsInfraredScan || answer.ExpectedDecision==InspectionDecision.Report) && !inspection.QuickPlayHasScanned)
                    { Click("InfraredButton"); return; }
                    clickedDecision=true;
                    if(answer.ExpectedDecision==InspectionDecision.Approve) Click("ApproveButton");
                    else if(answer.ExpectedDecision==InspectionDecision.Reject) Click("RejectButton");
                    else Click("ReportButton");
                    // 直接触发另外两个处置，验证控制器的防重复记账逻辑。
                    inspection.Approve(); inspection.Reject();
                    Require(tracker.Records.Count==ledgerBefore+1,"decision ledger count");
                    break;
            }
            Delay();
        }
        catch(Exception e)
        {
            Debug.LogException(e);
            SessionState.SetBool(Key,false);
            EditorApplication.Exit(1);
        }
    }

    private static void Delay() { nextAction=Time.unscaledTime+.12f; }
}

