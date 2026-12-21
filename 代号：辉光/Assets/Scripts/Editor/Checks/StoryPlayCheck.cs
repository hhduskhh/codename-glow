using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static PlayCheckTools;

// 单独验收过场，不必重复办理访客。完整的结算与换日流程由 StageTenPlayCheck 检查。
[InitializeOnLoad]
public static class StoryPlayCheck
{
    private const string Key = "Glow.StoryCheck";
    private static int frame;
    private static string time;
    private static List<string> pages;
    private static int page;
    private static bool sawChapter;
    private static bool sawTyping;
    private static bool wasComplete;
    private static double deadline;

    static StoryPlayCheck()
    {
        EditorApplication.update += Tick;
    }

    public static void Run()
    {
        SessionState.SetBool(Key, true);
        QuickPlay.Start(QuickPlay.Mode.Automatic);
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || frame == Time.frameCount) return;
        frame = Time.frameCount;
        try
        {
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 120;
            Require(EditorApplication.timeSinceStartup < deadline, "过场超时 " + time);
            if (StoryTransition.Current != null)
            {
                CheckFrame(StoryTransition.Current);
                return;
            }

            if (pages != null)
            {
                Require(page == pages.Count, time + " 页数不符");
                Require(sawChapter == time.EndsWith("B"), time + " 标题时机错误");
                Debug.Log($"STORY PASS {time} pages={page}");
            }

            int day = WorkdayProgress.DayNumber;
            string scene = SceneManager.GetActiveScene().name;
            if (scene == "MainMenu")
            {
                Begin("D1B");
                Click("StartButton");
            }
            else if (scene == "CheckPoint")
            {
                if (day == 6)
                {
                    Debug.Log("STORY ALL PASS");
                    EditorApplication.Exit(0);
                    return;
                }
                Begin("D" + day + "A");
                WorkdayProgress.GoHome("test", Array.Empty<InspectionRecord>());
                StoryTransition.Play(false, "Home");
                if (StoryTransition.Current == null) pages = null;
            }
            else if (scene == "Home")
            {
                Begin("D" + (day + 1) + "B");
                Click("NextDayButton");
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void Begin(string key)
    {
        time = key;
        pages = WorkdayStory.ReadPages(time);
        string expected = "";
        foreach (string row in Resources.Load<TextAsset>("WorkdayStory").text.Split('\n'))
        {
            if (row.StartsWith(time + "\t")) expected += row.TrimEnd('\r').Split('\t')[2];
        }
        Require(string.Join("", pages).Replace("\n", "") == expected, time + " 分页丢字或乱序");
        page = 0;
        sawChapter = false;
        wasComplete = false;
    }

    private static void CheckFrame(StoryTransition story)
    {
        Transform root = story.transform;
        Transform title = root.Find("Chapter");
        Text body = root.Find("StoryBody").GetComponent<Text>();
        bool ready = root.Find("Continue").GetComponent<Text>().enabled;
        if (title.gameObject.activeSelf && title.GetComponent<CanvasGroup>() != null &&
            title.GetComponent<CanvasGroup>().alpha == 1 && !sawChapter)
        {
            Require(body.text == "", "章节标题与正文重叠");
            sawChapter = true;
            StageFiveEvidence.Capture(time + "-chapter", "Logs/Story", "Chapter");
        }
        if (body.text == "") return;
        Require(!title.gameObject.activeSelf || title.GetComponent<Text>().text == "", "正文时标题未消失");
        if (!ready)
        {
            wasComplete = false;
            if (!sawTyping && body.text.Length < 12) return;
            if (!sawTyping)
            {
                StageFiveEvidence.Capture("typing", "Logs/Story", "StoryBody");
                sawTyping = true;
            }
            story.Advance();
            return;
        }
        if (wasComplete) return;
        wasComplete = true;
        Require(body.text == pages[page], time + " 显示内容不符");
        Require(body.preferredHeight < 320 && body.preferredWidth <= 1010, time + " 文字越界");
        StageFiveEvidence.Capture(time + "-" + (++page), "Logs/Story", "StoryBody");
        story.Advance();
    }
}
