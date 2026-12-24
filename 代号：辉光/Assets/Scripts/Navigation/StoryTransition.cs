using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 过场跨场景保留到黑幕淡出为止。执勤场景在阅读结束后才加载，不会提前开始计时。
public class StoryTransition : MonoBehaviour
{
    public static StoryTransition Current { get; private set; }
    private CanvasGroup curtain;
    private Text title;
    private Text subtitle;
    private Text body;
    private Text arrow;
    private Font song;
    private bool advanceRequested;

    private static bool IsFastForwarding()
    {
        return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
    }

    public static void Play(bool isMorning, string destination, int dayOverride = 0)
    {
        if (Current != null) return;
        // 章节和旁白不携带选择或存档操作，直接进入原目标场景。
        if (FastMode.Enabled)
        {
            SceneManager.LoadScene(destination);
            return;
        }
        int day = dayOverride > 0 ? dayOverride : WorkdayProgress.DayNumber;
        string time = "D" + day + "A";
        if (isMorning) time = "D" + day + "B";
        List<string> pages = WorkdayStory.ReadPages(time);
        if (!isMorning && pages.Count == 0)
        {
            SceneManager.LoadScene(destination);
            return;
        }

        // 清掉按钮焦点，防止空格同时触发底层菜单。新场景会创建自己的 EventSystem。
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.enabled = false;
        }
        GameObject root = new GameObject("StoryTransition", typeof(RectTransform));
        DontDestroyOnLoad(root);
        Current = root.AddComponent<StoryTransition>();
        Current.BuildView();
        Current.StartCoroutine(Current.PlaySequence(day, isMorning, pages, destination));
    }

    private void BuildView()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();
        curtain = gameObject.AddComponent<CanvasGroup>();
        curtain.alpha = 0;
        gameObject.AddComponent<Image>().color = Color.black;

        // 优先使用预览图中的系统宋体，不把 Windows 字体文件打包进项目。
        song = Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "宋体", "Songti SC", "Noto Serif CJK SC", "Microsoft YaHei" }, 36);
        title = CreateLabel("Chapter", 76, 26, 1f);
        subtitle = CreateLabel("Day", 27, -64, 0.64f);
        body = CreateLabel("StoryBody", 36, 0, 0.88f);
        body.alignment = TextAnchor.UpperLeft;
        body.lineSpacing = 1.55f;
        arrow = CreateLabel("Continue", 22, -184, 0.8f);
        arrow.rectTransform.anchoredPosition = new Vector2(492, -184);
        arrow.text = "▼";
        arrow.enabled = false;
    }

    private Text CreateLabel(string label, int size, float y, float shade)
    {
        Text text = new GameObject(label, typeof(RectTransform)).AddComponent<Text>();
        text.transform.SetParent(transform, false);
        text.rectTransform.sizeDelta = new Vector2(1008, 140);
        text.rectTransform.anchoredPosition = new Vector2(0, y);
        text.font = song;
        text.fontSize = size;
        text.supportRichText = false;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = new Color(shade, shade, shade);
        text.raycastTarget = false;
        return text;
    }

    private IEnumerator PlaySequence(int day, bool isMorning, List<string> pages, string destination)
    {
        yield return Fade(curtain, 0, 1, 0.8f);
        if (isMorning) yield return ShowChapter(day);
        foreach (string page in pages)
            yield return ShowPage(page);

        yield return SceneManager.LoadSceneAsync(destination);
        yield return Fade(curtain, 1, 0, 0.8f);
        Destroy(gameObject);
    }

    private IEnumerator ShowChapter(int day)
    {
        string number = day.ToString();
        if (day >= 1 && day <= 10) number = "一二三四五六七八九十"[day - 1].ToString();
        title.text = "第 " + number + " 天";
        subtitle.text = "D A Y   " + day.ToString("00");
        CanvasGroup chapter = title.gameObject.AddComponent<CanvasGroup>();
        subtitle.transform.SetParent(title.transform, false);
        subtitle.rectTransform.anchoredPosition = new Vector2(0, -90);
        yield return Fade(chapter, 0, 1, 0.8f);
        yield return Pause(1.8f);
        yield return Fade(chapter, 1, 0, 0.8f);
        title.gameObject.SetActive(false);
        yield return Pause(0.5f);
    }

    // 试玩工具也走同一条推进路径。一次输入只完成补全或翻页中的一步。
    public void Advance()
    {
        advanceRequested = true;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)) Advance();
    }

    private IEnumerator ShowPage(string page)
    {
        CanvasGroup pageGroup = body.GetComponent<CanvasGroup>();
        if (pageGroup == null) pageGroup = body.gameObject.AddComponent<CanvasGroup>();
        pageGroup.alpha = 1;
        body.text = page;
        body.rectTransform.sizeDelta = new Vector2(1008, body.preferredHeight);
        body.text = "";
        advanceRequested = false;
        float remaining = 0;
        for (int i = 0; i < page.Length; i++)
        {
            if (advanceRequested || IsFastForwarding()) break;
            body.text = page.Substring(0, i + 1);
            remaining += LetterDelay(page[i]);
            while (remaining > 0 && !advanceRequested && !IsFastForwarding())
            {
                yield return null;
                remaining -= Time.unscaledDeltaTime;
            }
        }

        body.text = page;
        advanceRequested = false;
        arrow.enabled = true;
        float elapsed = 0;
        while (!advanceRequested && !(IsFastForwarding() && elapsed >= 0.12f))
        {
            arrow.canvasRenderer.SetAlpha(0.7f + 0.3f * Mathf.Cos(elapsed * 3.5f));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        arrow.enabled = false;
        yield return Fade(pageGroup, 1, 0, 0.3f);
        body.text = "";
    }

    private float LetterDelay(char letter)
    {
        if (letter == '\n') return 0;
        if (letter == '…') return 0.35f;
        if ("。！？".Contains(letter)) return 0.4f;
        if ("，；：".Contains(letter)) return 0.2f;
        return 0.05f;
    }

    private IEnumerator Pause(float seconds)
    {
        while (seconds > 0 && !IsFastForwarding())
        {
            yield return null;
            seconds -= Time.unscaledDeltaTime;
        }
    }

    private IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        for (float t = 0; t < duration && !IsFastForwarding(); t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.SmoothStep(from, to, t / duration);
            yield return null;
        }
        group.alpha = to;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (song != null) Destroy(song);
    }
}
