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
    private static int phase;
    private static int count;
    private static double deadline;
    private static bool secondDay;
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
        day.durationSeconds = 9f;
        dayProperty.objectReferenceValue = day;
        settings.FindProperty("settleWhenQueueEmptyForTesting").boolValue = false;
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

    private static void CheckFrame()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (phase == 0)
            {
                deadline = EditorApplication.timeSinceStartup + 90;
                UnityEngine.Object.FindObjectOfType<MainMenuController>().StartGame();
                phase = 1;
                return;
            }
            Require(EditorApplication.timeSinceStartup < deadline, "试玩超时");
            if (SceneManager.GetActiveScene().name != "CheckPoint") return;
            ScoreTracker scores = UnityEngine.Object.FindObjectOfType<ScoreTracker>();
            if (phase == 1)
            {
                Button next = GameObject.Find("DialoguePanel")?.GetComponent<Button>();
                if (next != null)
                {
                    Require(scores.Records.Count == 0 && !ButtonNamed("ReportButton").interactable, "教程处置未锁定");
                    if (next.interactable) next.onClick.Invoke();
                    else
                    {
                        sawDrag = true;
                        DocumentButton card = UnityEngine.Object.FindObjectOfType<DocumentButton>();
                        PointerEventData drag = new PointerEventData(EventSystem.current);
                        drag.position = RectTransformUtility.WorldToScreenPoint(null, card.transform.position);
                        card.OnBeginDrag(drag);
                        drag.position += new Vector2(45, 12);
                        card.OnDrag(drag);
                        card.OnEndDrag(drag);
                    }
                    return;
                }
                Require(sawDrag, "未经过拖动教学");
                phase = 2;
            }
            if (phase == 2 || phase == 4)
            {
                if (!ButtonNamed("ApproveButton").interactable) return;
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
                        ButtonNamed("RulebookButton").onClick.Invoke();
                        ButtonNamed("SwitchDocumentPage").onClick.Invoke();
                        Require(GameObject.Find("SampleIdentity").transform.Find("TypeText").GetComponent<TMP_Text>().text == "入境许可证格式示意", "范本翻页失败");
                        Require(!ButtonNamed("ReportButton").IsInteractable(), "范本未挡住上报");
                        ButtonNamed("SwitchDocumentPage").onClick.Invoke();
                        ButtonNamed("CloseRulebook").onClick.Invoke();
                    }
                }
                string action = secondDay ? Actions[count] : (count == 1 ? "RejectButton" : "ApproveButton");
                Button button = ButtonNamed(action);
                Require(button.interactable, "处置按钮未开启");
                button.onClick.Invoke();
                button.onClick.Invoke();
                Require(window.enabled && !back.enabled && !heat.enabled && label.text == string.Empty, "离场后未恢复空窗口");
                Require(!infrared.interactable, "空窗口仍能开启红外");
                count++;
                Require(scores.Records.Count == count, "重复或丢失记录");
                InspectionRecord last = scores.Records[count - 1];
                if (secondDay)
                {
                    Require(last.documentsValid == (count != 3 && count != 4), "证件判定错误：" + last.visitorId + " " + last.reasons);
                    Require(last.shouldReport == (count >= 5), "身份判定错误");
                    Require(last.isCorrect == (count != 1 && count != 5), "处置判定错误");
                }
                if (count == (secondDay ? 6 : 3)) phase++;
                return;
            }
            if (GameObject.Find("SettlementPanel") == null) return;
            Require(GameObject.Find("ClockTime").GetComponent<TMP_Text>().text == "18:00", "挂钟尚未收班");
            string title = GameObject.Find("ResultReasonText").GetComponent<TMP_Text>().text;
            Require(title.Contains(secondDay ? "正确 4" : "正确 2"), "结算总数错误");
            Debug.Log("GLOW PLAY PASS " + (secondDay ? "DayTwo" : "DayOne") + " records=" + count);
            if (!secondDay)
            {
                secondDay = true;
                count = 0;
                phase = 4;
                SceneManager.LoadScene("CheckPoint");
                return;
            }
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(1);
        }
    }
}
