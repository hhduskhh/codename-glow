using UnityEngine;

using UnityEngine.UI;

// 保留检查窗与结算页共用的人物取景数据。
public class DialogueTicket : MonoBehaviour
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
    [SerializeField] private PortraitCrop[] crops = new PortraitCrop[0];

    // 左窗以头顶和脸部中心对齐。只在换人或换动作时计算，窗口遮罩负责裁掉下半身。
    public void FrameWindowPortrait(Sprite portrait)
    {
        RectTransform window = (RectTransform)visitorImage.rectTransform.parent;
        PortraitCrop crop = FindCrop(portrait);
        float faceWidth = 232f;
        if (crop != null) faceWidth = crop.windowFaceWidth;
        ApplyCrop(visitorImage, portrait, crop, faceWidth, window.rect.width * 0.5f, 36f);
    }

    // 结算和检查窗共用原图的头部位置，各自控制取景大小。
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

}
