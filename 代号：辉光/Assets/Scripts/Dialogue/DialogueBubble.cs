using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 每侧复用三张纸，换台词时只改文字、尺寸和位置。
public class DialogueBubble
{
    private readonly RectTransform rect;
    private readonly TMP_Text label;
    private readonly CanvasGroup group;
    private readonly GameObject arrow;
    private readonly bool isPlayer;
    private Vector2 target;
    public float Height => rect.sizeDelta.y;

    public DialogueBubble(Transform parent, Sprite sheet, TMP_FontAsset font, bool player)
    {
        isPlayer = player;
        string name = "VisitorBubble";
        if (player) name = "PlayerBubble";
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image));
        rect = (RectTransform)root.transform;
        rect.SetParent(parent, false);
        Vector2 corner = Vector2.one;
        if (player) corner = Vector2.zero;
        rect.anchorMin = rect.anchorMax = corner;
        rect.pivot = new Vector2(corner.x, 1);

        Image image = root.GetComponent<Image>();
        image.sprite = sheet;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 8;
        if (player) image.color = new Color32(198, 231, 218, 255);
        Shadow shadow = root.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(1, -3);
        group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        label = new GameObject("Line", typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        label.rectTransform.SetParent(rect, false);
        label.font = font;
        label.fontSize = 27;
        label.color = new Color32(52, 36, 26, 255);
        if (player) label.color = new Color32(26, 49, 42, 255);
        label.alignment = TextAlignmentOptions.Left;
        label.enableWordWrapping = true;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;

        arrow = new GameObject("Next", typeof(RectTransform), typeof(CanvasRenderer), typeof(DialogueArrow));
        RectTransform tip = (RectTransform)arrow.transform;
        tip.SetParent(rect, false);
        tip.anchorMin = tip.anchorMax = new Vector2(1, 0);
        tip.sizeDelta = new Vector2(15, 20);
        tip.anchoredPosition = new Vector2(-22, 30);
        Hide();
    }

    public void SetText(string text, bool canContinue)
    {
        rect.gameObject.SetActive(true);
        arrow.SetActive(canContinue);
        label.text = text;
        float right = 22;
        if (canContinue) right = 39;
        float width = FitTextWidth(label.GetPreferredValues(text).x, right);
        float height = label.GetPreferredValues(text, width, 1000).y;
        rect.sizeDelta = new Vector2(width + 22 + right, Mathf.Max(62, Mathf.Ceil(height) + 24));
        label.rectTransform.offsetMin = new Vector2(22, 4);
        label.rectTransform.offsetMax = new Vector2(-right, -4);
    }

    public static float FitTextWidth(float textWidth, float rightPadding)
    {
        const float bubbleWidth = 306f;
        const float glyphWidth = 28f;
        float textLimit = bubbleWidth - 22f - rightPadding;
        float wanted = Mathf.Ceil(textWidth) + 2f;
        // 短句只差一个汉字就能排成一行时，让气泡多留一格。长句仍按原来宽度换行。
        if (wanted <= textLimit + glyphWidth) return wanted;
        return textLimit;
    }

    public void Place(float y, bool current)
    {
        float x = -32;
        if (isPlayer) x = 32;
        target = new Vector2(x, y);
        rect.anchoredPosition = target;
        rect.name = "History";
        group.alpha = 0.9f;
        if (current)
        {
            rect.name = "Current";
            group.alpha = 1;
        }
    }

    public void Reveal(float progress)
    {
        if (rect.name != "Current") return;
        group.alpha = Mathf.Lerp(0.25f, 1, progress);
        rect.anchoredPosition = target + Vector2.down * (8 * (1 - progress));
    }

    public void Dim()
    {
        rect.name = "History";
        group.alpha = 0.78f;
        arrow.SetActive(false);
    }

    public void Hide()
    {
        rect.gameObject.SetActive(false);
    }
}
