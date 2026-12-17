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

    // 结算和存根共用同一组取景数据，避免为两处分别维护人物偏移。
    public void FramePortrait(Image target, Sprite portrait, float faceWidth, float center, float top)
    {
        target.sprite = portrait;
        target.preserveAspect = false;
        RectTransform rect = target.rectTransform;
        for (int i = 0; i < crops.Length; i++)
        {
            PortraitCrop crop = crops[i];
            if (crop == null || crop.portrait != portrait) continue;

            // 根据精灵裁切后的宽高换算。让不同原画的头部在相纸里保持相近的大小。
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
