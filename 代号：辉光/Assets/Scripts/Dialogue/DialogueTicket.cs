using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 只处理存根的显示和按压反馈。是否能继续仍由 DialogueUI 和原来的 Button 决定。
public class DialogueTicket : MonoBehaviour, ITextPreprocessor, IPointerDownHandler, IPointerUpHandler
{
    [System.Serializable]
    private class PortraitCrop
    {
        public Sprite portrait;
        [Range(0, 1)] public float headCenter;
        [Range(0, 1)] public float headTop;
        [Range(0.01f, 1)] public float headWidth;
        [Tooltip("只控制检查窗里头部的显示宽度，数值越大，镜头越近。")]
        [Min(1)] public float windowFaceWidth = 232f;
    }

    [Header("读取窗口里的本人立绘，证件照有可能是假的")]
    [SerializeField] private Image visitorImage;
    [SerializeField] private GameObject photoFrame;
    [SerializeField] private Image photo;
    [SerializeField] private PortraitCrop[] crops = new PortraitCrop[0];

    [Header("存根排版")]
    [SerializeField] private RectTransform nameStamp;
    [SerializeField] private RectTransform continueArrow;
    [SerializeField] private float photoSpace = 120f;

    private RectTransform words;
    private Vector2 stampPosition;
    private Vector2 textStart;

    // 记录场景中设置的默认位置，切换说话人时始终从同一位置计算，避免偏移累积。
    public void Initialize(TMP_Text line)
    {
        words = line.rectTransform;
        stampPosition = nameStamp.anchoredPosition;
        textStart = words.offsetMin;
        line.textPreprocessor = this;
    }

    public void Show(bool isPlayer, bool canContinue)
    {
        // 检查员没有访客照。把印章和正文向左移，正文的右边界保持不变。
        bool showPhoto = !isPlayer && visitorImage != null &&
                         visitorImage.isActiveAndEnabled && visitorImage.sprite != null;
        photoFrame.SetActive(showPhoto);
        float shift = 0f;
        if (showPhoto)
        {
            SetPortrait(visitorImage.sprite);
        }
        else
        {
            shift = photoSpace;
        }

        Vector2 offset = Vector2.left * shift;
        nameStamp.anchoredPosition = stampPosition + offset;
        words.offsetMin = textStart + offset;
        continueArrow.gameObject.SetActive(canContinue);
        continueArrow.localScale = Vector3.one;
    }

    private void SetPortrait(Sprite portrait)
    {
        FramePortrait(photo, portrait, 93f, 64f, 12f);
    }

    // 左窗以头顶和脸部中心对齐。只在换人或换动作时计算，窗口遮罩负责裁掉下半身。
    public void FrameWindowPortrait(Sprite portrait)
    {
        RectTransform window = (RectTransform)visitorImage.rectTransform.parent;
        PortraitCrop crop = FindCrop(portrait);
        float faceWidth = 232f;
        if (crop != null) faceWidth = crop.windowFaceWidth;
        ApplyCrop(visitorImage, portrait, crop, faceWidth, window.rect.width * 0.5f, 36f);
    }

    // 存根、结算和检查窗共用原图的头部位置，各自控制取景大小。
    public void FramePortrait(Image target, Sprite portrait, float faceWidth, float center, float top)
    {
        ApplyCrop(target, portrait, FindCrop(portrait), faceWidth, center, top);
    }

    private PortraitCrop FindCrop(Sprite portrait)
    {
        foreach (PortraitCrop crop in crops)
        {
            if (crop != null && crop.portrait == portrait) return crop;
        }
        return null;
    }

    private void ApplyCrop(Image target, Sprite portrait, PortraitCrop crop, float faceWidth, float center, float top)
    {
        target.sprite = portrait;
        target.preserveAspect = false;
        RectTransform rect = target.rectTransform;
        if (crop != null)
        {
            // 按原图宽高比缩放，保留人物的自然比例。
            float width = faceWidth / Mathf.Max(crop.headWidth, 0.01f);
            float height = width * portrait.rect.height / portrait.rect.width;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(center - width * crop.headCenter, height * crop.headTop - top);
            return;
        }

        // 新立绘没有配置取景时，先完整显示，避免沿用上一位访客的裁切。
        rect.sizeDelta = ((RectTransform)rect.parent).rect.size;
        target.preserveAspect = true;
        rect.anchoredPosition = Vector2.zero;
    }

    // TMP 只用返回值排版，优先在长句中间的标点处换行，保留原始台词。
    public string PreprocessText(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length < 27 || text.Contains("\n")) return text;
        int middle = text.Length / 2;
        int best = -1;
        for (int i = middle - 7; i < Mathf.Min(middle + 10, text.Length - 4); i++)
        {
            if ("，。！？；、：".IndexOf(text[i]) < 0) continue;
            if (best < 0 || Mathf.Abs(i - middle) < Mathf.Abs(best - middle)) best = i;
        }
        if (best < 0) return text;
        return text.Insert(best + 1, "\n");
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            continueArrow.localScale = Vector3.one * 0.83f;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        continueArrow.localScale = Vector3.one;
    }
}
