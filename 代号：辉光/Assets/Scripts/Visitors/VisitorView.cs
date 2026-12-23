using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class VisitorView : MonoBehaviour
{
    [SerializeField] private Image visitorImage;
    [SerializeField] private DialogueTicket ticket;

    [SerializeField] private MonitorController monitor;

    [System.Serializable]
    private class ExpressionCue
    {
        public string group;
        [Tooltip("对应对话表的 sequence，0 表示入场")]
        public int sequence;
        [Tooltip("普通访客共用台词，用默认正面图区分。剧情专属组可留空")]
        public Sprite defaultPortrait;
        [Tooltip("同一句有多个分支时按 occasion 区分，0 表示不限")]
        public int occasion;
        public Sprite portrait;
        [Tooltip("眨眼、张嘴等短动作结束后换回的表情，留空则保持")]
        public Sprite restingPortrait;
        [Min(0)] public float holdSeconds;
    }

    [Header("剧情表情")]
    [SerializeField] private DialogueController dialogue;
    [SerializeField, Range(0f, 0.3f)] private float fadeSeconds = 0.12f;
    [SerializeField] private ExpressionCue[] expressions = new ExpressionCue[0];

    private Sprite defaultPortrait;
    private Image previousImage;
    private Coroutine transition;
    private Coroutine resting;

    private void OnEnable()
    {
        if (dialogue != null) dialogue.LineShown += ShowExpression;
    }

    private void OnDisable()
    {
        if (dialogue != null) dialogue.LineShown -= ShowExpression;
        StopPose();
    }

    public bool HasScannedVisitor => monitor != null && monitor.HasScannedVisitor;

    public void ConfigureMonitor(bool enableInfrared, bool showArmsClues = false, bool showCargo = false)
    {
        if (monitor != null) monitor.Configure(enableInfrared, showArmsClues, showCargo);
    }

    public void ShowVisitor(VisitorData visitor)
    {
        StopPose();
        defaultPortrait = visitor.frontPortrait;
        Sprite portrait = defaultPortrait;
        // 三姐妹共用证件模板，入场时先按剧情组选择对应胸针。
        ExpressionCue arrival = FindCue(visitor.storyGroup, 0, 0);
        if (arrival != null) portrait = arrival.portrait;
        if (portrait == null) portrait = visitor.appearance;
        visitorImage.enabled = portrait != null;
        SetPortrait(portrait, visitor);
    }

    private ExpressionCue FindCue(string group, int sequence, int occasion)
    {
        ExpressionCue fallback = null;
        foreach (ExpressionCue cue in expressions)
        {
            if (cue == null || cue.portrait == null) continue;
            if (cue.group != group || cue.sequence != sequence) continue;
            if (cue.defaultPortrait != null && cue.defaultPortrait != defaultPortrait) continue;
            // 同一序号可能对应正常拒绝或误拒，优先使用分支专属表情。
            if (cue.occasion == occasion) return cue;
            if (cue.occasion == 0) fallback = cue;
        }
        return fallback;
    }

    private void ShowExpression(string group, DialogueLine line)
    {
        if (!visitorImage.enabled) return;
        ExpressionCue cue = FindCue(group, line.sequence, line.occasion);
        if (cue == null) return;

        ChangePose(cue.portrait);
        if (cue.restingPortrait != null)
            resting = StartCoroutine(ReturnToRest(cue));
    }

    private IEnumerator ReturnToRest(ExpressionCue cue)
    {
        yield return new WaitForSecondsRealtime(cue.holdSeconds);
        resting = null;
        ChangePose(cue.restingPortrait);
    }

    // 正面和监控在同一帧换动作，证件照保持不变。
    public void ChangePose(Sprite portrait)
    {
        if (portrait == null) return;
        if (resting != null) StopCoroutine(resting);
        resting = null;
        if (visitorImage.sprite == portrait) return;

        // 新图始终不透明，只淡出上层旧图，防止背景透过人物。
        if (fadeSeconds > 0 && visitorImage.sprite != null && isActiveAndEnabled)
        {
            if (previousImage == null)
            {
                previousImage = Instantiate(visitorImage, visitorImage.transform.parent);
                previousImage.transform.SetSiblingIndex(visitorImage.transform.GetSiblingIndex() + 1);
                previousImage.raycastTarget = false;
            }
            if (transition != null) StopCoroutine(transition);
            // 连点时保留画面中占比更大的那一层，跳过刚出现的中间表情。
            if (!previousImage.enabled || previousImage.color.a <= 0.5f || transition == null)
            {
                previousImage.sprite = visitorImage.sprite;
                previousImage.rectTransform.sizeDelta = visitorImage.rectTransform.sizeDelta;
                previousImage.rectTransform.anchoredPosition = visitorImage.rectTransform.anchoredPosition;
                previousImage.preserveAspect = visitorImage.preserveAspect;
            }
            transition = StartCoroutine(FadePrevious());
        }
        SetPortrait(portrait);
    }

    private IEnumerator FadePrevious()
    {
        previousImage.enabled = true;
        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            Color color = visitorImage.color;
            color.a *= 1f - Mathf.SmoothStep(0f, 1f, elapsed / fadeSeconds);
            previousImage.color = color;
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        previousImage.enabled = false;
        previousImage.sprite = null;
        transition = null;
    }

    private void StopPose()
    {
        StopAllCoroutines();
        resting = null;
        transition = null;
        if (previousImage != null)
        {
            previousImage.enabled = false;
            previousImage.sprite = null;
        }
    }

    // 入场、对话、恢复表情和袭击都从这里更新两个窗口。只有换人才清空扫描记录。
    private void SetPortrait(Sprite portrait, VisitorData arrivingVisitor = null)
    {
        if (portrait != null && ticket != null) ticket.FrameWindowPortrait(portrait);
        else visitorImage.sprite = portrait;

        if (monitor == null) return;
        if (arrivingVisitor != null) monitor.ShowVisitor(arrivingVisitor, portrait);
        else monitor.ChangePose(portrait);
    }

    // 停止眨眼和旧图淡出，保证真身不会被未结束的表情协程换回去。
    public Image RevealAttacker(Sprite portrait)
    {
        StopPose();
        if (portrait != null) SetPortrait(portrait);
        return visitorImage;
    }

    public void HideVisitor()
    {
        StopPose();
        if (monitor != null) monitor.ShowVisitor(null);
        visitorImage.enabled = false;
        visitorImage.sprite = null;
    }
}
