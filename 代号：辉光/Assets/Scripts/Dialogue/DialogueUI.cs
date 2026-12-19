using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject documentHelp;
    [SerializeField] private Texture2D paper;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private Button continueArea;
    [SerializeField] private TMP_Text hintText;

    private Sprite sheet;
    private DialogueBubble[] visitor;
    private DialogueBubble[] player;
    private readonly List<string> turn = new List<string>();
    private bool wasPlayer;
    private bool awaitingReply;
    private Coroutine entrance;
    public event Action NextRequested;

    private void Awake()
    {
        // 原来的票根子物体不再显示，只复用中文字体、操作提示和继续按钮。
        foreach (Transform child in panel.transform)
            child.gameObject.SetActive(false);

        // 裁去素材透明留白。九宫格只拉伸纸张中心，长句也能保留四个切角。
        sheet = Sprite.Create(paper, new Rect(12, 75, paper.width - 16, paper.height - 150),
            Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, new Vector4(115, 115, 115, 115));
        visitor = CreateSide(false);
        player = CreateSide(true);
        continueArea.onClick.AddListener(NotifyNext);
    }

    private DialogueBubble[] CreateSide(bool isPlayer)
    {
        DialogueBubble[] side = new DialogueBubble[3];
        for (int i = 0; i < side.Length; i++)
        {
            side[i] = new DialogueBubble(panel.transform, sheet, lineText.font, isPlayer);
        }
        return side;
    }

    private void OnDestroy()
    {
        continueArea.onClick.RemoveListener(NotifyNext);
        if (sheet != null) Destroy(sheet);
    }

    public void ShowLine(DialogueLine line, string visitorName)
    {
        awaitingReply = line.isBranch;
        StopEntrance();
        bool isPlayer = line.type == "player";
        bool canContinue = line.condition == DialogueCondition.Continue && !line.isPause;
        panel.SetActive(true);
        documentHelp.SetActive(false);
        continueArea.interactable = canContinue;
        continueArea.targetGraphic.raycastTarget = canContinue;

        DialogueBubble[] active = visitor;
        if (isPlayer) active = player;
        if (isPlayer != wasPlayer)
        {
            // 换人后只保留对方上一轮，自己更早说过的话全部替换。
            DialogueBubble[] previous = visitor;
            if (wasPlayer) previous = player;
            foreach (DialogueBubble bubble in previous) bubble.Dim();
            turn.Clear();
        }
        wasPlayer = isPlayer;
        int added = AppendLine(line.text);
        LayoutTurn(active, isPlayer, canContinue, added);
        ShowHint(line.condition, canContinue);
        entrance = StartCoroutine(Reveal(active, turn.Count - added, turn.Count));
    }

    // 快速点击时先结束上一段动画，避免旧协程把新台词移回原位。
    private void StopEntrance()
    {
        if (entrance == null) return;
        StopCoroutine(entrance);
        entrance = null;
        foreach (DialogueBubble bubble in player) bubble.Reveal(1);
        foreach (DialogueBubble bubble in visitor) bubble.Reveal(1);
    }

    private System.Collections.IEnumerator Reveal(DialogueBubble[] side, int first, int count)
    {
        float elapsed = 0;
        while (elapsed < 0.12f)
        {
            float progress = Mathf.SmoothStep(0, 1, elapsed / 0.12f);
            for (int i = first; i < count; i++) side[i].Reveal(progress);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        for (int i = first; i < count; i++) side[i].Reveal(1);
        entrance = null;
    }

    // 短分句可以分成几张纸，但仍属于同一次点击。长句保留完整原文交给 TMP 换行。
    private int AppendLine(string text)
    {
        int start = 0;
        List<string> parts = new List<string>();
        for (int i = 0; i < text.Length; i++)
        {
            if ("，。！？；".IndexOf(text[i]) < 0) continue;
            if (i - start < 2 || text.Length - i <= 2) continue;
            parts.Add(text.Substring(start, i - start + 1));
            start = i + 1;
        }
        parts.Add(text.Substring(start));
        if (parts.Count > 3 || text.Length > 24)
        {
            turn.Add(text);
            return 1;
        }
        turn.AddRange(parts);
        return parts.Count;
    }

    private void LayoutTurn(DialogueBubble[] side, bool isPlayer, bool canContinue, int added)
    {
        // 两侧始终给脸部留空。历史消息放不下时先移除最早的一条。
        float height;
        do
        {
            while (turn.Count > side.Length) turn.RemoveAt(0);
            height = 0;
            for (int i = 0; i < turn.Count; i++)
            {
                bool latest = i == turn.Count - 1;
                side[i].SetText(turn[i], latest && canContinue);
                height += side[i].Height + 10;
            }
            if (height <= 390 || turn.Count <= added) break;
            turn.RemoveAt(0);
        } while (true);

        float y = -32;
        if (isPlayer) y = height + 22;
        for (int i = 0; i < side.Length; i++)
        {
            if (i >= turn.Count)
            {
                side[i].Hide();
                continue;
            }
            side[i].Place(y, i >= turn.Count - added);
            y -= side[i].Height + 10;
        }
    }

    private void ShowHint(DialogueCondition condition, bool canContinue)
    {
        hintText.gameObject.SetActive(!canContinue);
        if (canContinue) return;
        hintText.transform.SetAsLastSibling();
        RectTransform rect = hintText.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
        rect.anchoredPosition = new Vector2(-38, 28);
        rect.sizeDelta = new Vector2(300, 44);
        hintText.alignment = TextAlignmentOptions.Right;
        hintText.color = new Color32(255, 234, 185, 255);
        hintText.raycastTarget = false;
        hintText.fontSize = 23;
        hintText.text = GetHint(condition);
    }


    private string GetHint(DialogueCondition condition)
    {
        switch (condition)
        {
            case DialogueCondition.DragDocument: return "拖动证件并松开";
            case DialogueCondition.ViewIdentity: return "查看并关闭范本";
            case DialogueCondition.ViewPermit: return "翻到许可证再关闭";
            case DialogueCondition.UseInfrared: return "开启红外";
            case DialogueCondition.Decide: return "请核验并处置";
            default: return "点击对话框继续";
        }
    }

    public void Hide()
    {
        StopEntrance();
        // 递证分支会在同一帧接上访客的答复，保留检查员刚说的那句。
        if (awaitingReply) return;
        turn.Clear();
        foreach (DialogueBubble bubble in player) bubble.Hide();
        foreach (DialogueBubble bubble in visitor) bubble.Hide();
        panel.SetActive(false);
        documentHelp.SetActive(true);
    }

    private void NotifyNext()
    {
        NextRequested?.Invoke();
    }
}
