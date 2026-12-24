using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

// 本局周边：共享落盘、检视、收起和桌面再查看流程。保留旧组件类名和场景绑定。
public class MilkFrogBadgeView : MonoBehaviour
{
    [SerializeField] private RectTransform layout;
    [SerializeField] private RectTransform tray;
    [SerializeField] private RectTransform windowFrame;
    [SerializeField] private Sprite badgeArtwork;
    [SerializeField] private Sprite penguinCyan;
    [SerializeField] private Sprite penguinYellow;
    [SerializeField] private Sprite penguinPink;
    [SerializeField] private Sprite lornTeaGift;
    [SerializeField] private TMP_Text fontSource;

    // 原图透明边占约 1/3；BadgeArtwork 放大 1.46 倍，使可见徽章与点击框一致。
    private readonly Vector2 trayOffset = new Vector2(106f, 8f);
    private readonly Vector2 badgeSize = new Vector2(86f, 64.5f);
    // 仅奶蛙和企鹅占两个桌面槽，茶盒始终有独立的铁盘位置。
    private readonly Vector2[] deskLocations =
    {
        new Vector2(0.824f, 0.724f),
        new Vector2(0.917f, 0.724f)
    };
    private const float DeskScale = 1.05f;
    private const float DeskAngle = -7f;
    private const float SlideSeconds = 0.85f;
    private const float BounceSeconds = 0.26f;
    private const float OpenSeconds = 0.60f;
    private const float CloseSeconds = 0.50f;
    private const float PreviewWidthRatio = 0.32f;
    private const float MaxTilt = 12f;
    private const float DimAlpha = 0.72f;

    private sealed class ItemView
    {
        public CollectibleKind kind;
        public string displayName;
        public Vector2 size;
        public float previewWidthRatio;
        public RectTransform rect;
        public RectTransform art;
        public Image artwork;
        public Image hitArea;
        public Button button;
        public UnityAction reopenAction;
    }

    private readonly Dictionary<CollectibleKind, ItemView> items = new Dictionary<CollectibleKind, ItemView>();
    private ItemView activeItem;
    private RectTransform badge => activeItem.rect;
    private RectTransform art => activeItem.art;
    private Image artwork => activeItem.artwork;
    private RectTransform previewLayer;
    private RectTransform previewContents;
    private Image previewDim;
    private Button closeButton;
    private TMP_Text previewTitle;
    private Camera canvasCamera;
    private WorkdayController workday;
    private Transform documentInspectionArea;
    private bool rewardPreview;
    private bool dragging;
    private Vector2 dragPoint;

    // 离场只有在徽章落位后才允许推进，预览中的点击不会落到检查按钮上。
    public bool IsBusy { get; private set; }
    public bool IsPreviewOpen { get; private set; }

    // 铁盘有透视深度，茶盒靠右并稍向后放，给默认左侧证件留空间。
    private Vector2 TeaTrayOffset()
    {
        return new Vector2(tray.rect.width * 0.20f, tray.rect.height * 0.235f);
    }

    private Vector2 RestPoint(CollectibleKind kind)
    {
        if (kind == CollectibleKind.LornTeaGift) return LayoutPoint(tray, TeaTrayOffset());
        int index = WorkdayProgress.CollectibleDeskIndex(kind);
        Vector2 position = deskLocations[Mathf.Clamp(index, 0, deskLocations.Length - 1)];
        return new Vector2(layout.rect.xMin + layout.rect.width * position.x,
            layout.rect.yMax - layout.rect.height * position.y);
    }

    private Vector3 RestScale(ItemView item)
    {
        if (item.kind != CollectibleKind.LornTeaGift) return Vector3.one * DeskScale;
        // 盘内静置呈浅盘透视，约半盘宽；再次拿起时逐轴恢复原图的统一比例。
        return new Vector3(tray.rect.width * 0.43f / item.size.x,
            tray.rect.height * 0.89f / item.size.y, 1f);
    }

    private float RestAngle(CollectibleKind kind) => kind == CollectibleKind.LornTeaGift ? 0f : DeskAngle;

    private float PreviewScale()
    {
        return layout.rect.width * activeItem.previewWidthRatio / activeItem.size.x;
    }

    private void Start()
    {
        CreateViews();
        workday = FindObjectOfType<WorkdayController>();
        documentInspectionArea = layout.Find("DocumentInspectionArea");
        // 换日后只恢复已有周边与取得顺序，不重新播放掉落。
        foreach (CollectibleKind kind in WorkdayProgress.CollectibleOrder)
        {
            ItemView item = GetOrCreateItem(kind);
            if (item == null) continue;
            if (WorkdayProgress.IsCollectibleAvailable(kind))
                WorkdayProgress.TryCollectCollectible(kind);
            AttachToRestingPlace(item);
        }
    }

    // 兼容原奶蛙入口；新周边使用同一指定类型入口。
    public void Drop() => Drop(CollectibleKind.MilkFrogBadge);

    public void Drop(CollectibleKind kind)
    {
        if (previewLayer == null || IsBusy || kind == CollectibleKind.None) return;
        if (kind == CollectibleKind.MilkFrogBadge && badgeArtwork == null) return;
        if (kind == CollectibleKind.PenguinSticker &&
            (penguinCyan == null || penguinYellow == null || penguinPink == null))
        {
            Debug.LogError("企鹅贴纸未配置齐全", this);
            return;
        }
        if (kind == CollectibleKind.LornTeaGift && lornTeaGift == null)
        {
            Debug.LogError("洛恩茶盒未配置", this);
            return;
        }
        if (!WorkdayProgress.TryDropCollectible(kind)) return;
        activeItem = GetOrCreateItem(kind);
        if (activeItem == null) return;
        rewardPreview = true;
        IsBusy = true;
        // 茶盒在第一句对白与证件同时出现时直接居中展示，不做窗口、铁盘和回弹演出。
        if (kind == CollectibleKind.LornTeaGift)
        {
            activeItem.rect.gameObject.SetActive(true);
            activeItem.rect.localScale = Vector3.one;
            activeItem.rect.localRotation = Quaternion.identity;
            SetBadgeClickable(false);
            StartCoroutine(OpenPreview(Vector2.zero));
        }
        else StartCoroutine(SlideIntoTray());
    }

    // 已领取的周边从桌面或铁盘重新检视，不再经过奖励或领取逻辑。
    private void ReopenFromRestingPlace(ItemView item)
    {
        Transform parent = item.kind == CollectibleKind.LornTeaGift ? tray : layout;
        if (IsBusy || !WorkdayProgress.IsCollectibleCollected(item.kind) || item.rect.parent != parent ||
            workday == null || StoryTransition.Current != null) return;
        if (GameObject.Find("RulebookPanel") != null ||
            (documentInspectionArea != null && documentInspectionArea.childCount > 0)) return;
        if (!workday.TryPauseForBadgeInspection()) return;
        activeItem = item;
        rewardPreview = false;
        dragging = false;
        IsBusy = true;
        SetBadgeClickable(false);
        StartCoroutine(OpenPreview(RestPoint(item.kind)));
    }

    private Sprite SelectedSticker()
    {
        switch (WorkdayProgress.PenguinStickerStyle)
        {
            case PenguinStickerVariant.Cyan: return penguinCyan;
            case PenguinStickerVariant.Yellow: return penguinYellow;
            case PenguinStickerVariant.Pink: return penguinPink;
            default: return null;
        }
    }

    private ItemView GetOrCreateItem(CollectibleKind kind)
    {
        if (items.TryGetValue(kind, out ItemView existing)) return existing;

        bool frog = kind == CollectibleKind.MilkFrogBadge;
        bool sticker = kind == CollectibleKind.PenguinSticker;
        bool tea = kind == CollectibleKind.LornTeaGift;
        if (!frog && !sticker && !tea) return null;
        Sprite sprite = frog ? badgeArtwork : sticker ? SelectedSticker() : lornTeaGift;
        if (sprite == null) return null;
        float width = sticker ? 160f : 100f;
        Vector2 size = frog ? badgeSize : new Vector2(width, width * sprite.rect.height / sprite.rect.width);
        var item = new ItemView
        {
            kind = kind,
            displayName = frog ? "奶蛙纪念徽章" : sticker ? "企鹅贴纸" : "洛恩的茶盒",
            size = size,
            previewWidthRatio = frog ? PreviewWidthRatio : sticker ? 0.42f : 0.36f
        };
        string objectName = frog ? "MilkFrogBadge" : sticker ? "PenguinSticker" : "LornTeaGift";
        item.rect = CreateRect(objectName, layout, size);
        item.hitArea = item.rect.gameObject.AddComponent<Image>();
        item.hitArea.color = Color.clear;
        item.button = CreateButton(item.hitArea);
        item.reopenAction = () => ReopenFromRestingPlace(item);
        item.button.onClick.AddListener(item.reopenAction);
        var gestures = item.rect.gameObject.AddComponent<EventTrigger>();
        AddDragEvent(item, gestures, EventTriggerType.BeginDrag);
        AddDragEvent(item, gestures, EventTriggerType.Drag);
        AddDragEvent(item, gestures, EventTriggerType.EndDrag);
        // 奶蛙原图透明边缩放沿用之前的值，贴纸和茶盒保持原生比例，不裁边或拉伸。
        string artworkName = frog ? "BadgeArtwork" : sticker ? "StickerArtwork" : "TeaGiftArtwork";
        item.art = CreateRect(artworkName, item.rect, size * (frog ? 1.46f : 1f));
        item.artwork = item.art.gameObject.AddComponent<Image>();
        item.artwork.sprite = sprite;
        item.artwork.preserveAspect = true;
        item.artwork.raycastTarget = false;
        SetItemClickable(item, false);
        item.rect.gameObject.SetActive(false);
        items.Add(kind, item);
        return item;
    }

    private void CreateViews()
    {
        Canvas canvas = layout.GetComponentInParent<Canvas>();
        canvasCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera : null;

        // 遮罩必须位于根Canvas顶层：待下班按钮是LayoutRoot的兄弟，不应浮在检视上方。
        RectTransform canvasRoot = canvas != null ? (RectTransform)canvas.rootCanvas.transform : (RectTransform)layout.parent;
        previewLayer = CreateRect("MilkFrogBadgePreview", canvasRoot, Vector2.zero);
        previewLayer.anchorMin = Vector2.zero;
        previewLayer.anchorMax = Vector2.one;
        previewLayer.offsetMin = previewLayer.offsetMax = Vector2.zero;
        previewContents = CreateRect("MilkFrogBadgePreviewContents", previewLayer, layout.rect.size);
        SyncPreviewLayout();
        previewDim = previewLayer.gameObject.AddComponent<Image>();
        previewDim.raycastTarget = true;
        closeButton = CreateButton(previewDim);
        closeButton.onClick.AddListener(ClosePreview);
        closeButton.interactable = false;

        previewTitle = CreateLabel("BadgeTitle", "获得：奶蛙纪念徽章",
            new Vector2(860f, 68f), layout.rect.height * 0.34f, 44f);
        SetPreviewFade(0f);
        previewLayer.gameObject.SetActive(false);
    }

    private static RectTransform CreateRect(string itemName, RectTransform parent, Vector2 size)
    {
        GameObject item = new GameObject(itemName, typeof(RectTransform));
        item.layer = parent.gameObject.layer;
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        return rect;
    }

    private static Button CreateButton(Graphic graphic)
    {
        Button button = graphic.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    private TMP_Text CreateLabel(string itemName, string content, Vector2 size, float y, float fontSize)
    {
        RectTransform rect = CreateRect(itemName, previewContents, size);
        rect.anchoredPosition = new Vector2(0f, y);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = fontSource.font;
        label.fontSharedMaterial = fontSource.fontSharedMaterial;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.text = content;
        // 标题本身不触发关闭；真正空白位置才交给遮罩按钮。
        label.raycastTarget = true;
        CreateButton(label);
        return label;
    }

    private Vector2 LayoutPoint(RectTransform source, Vector2 offset)
    {
        return layout.InverseTransformPoint(source.TransformPoint(offset));
    }

    private static void SetItemClickable(ItemView item, bool enabled)
    {
        item.hitArea.raycastTarget = enabled;
        item.button.interactable = enabled;
    }

    private void SetBadgeClickable(bool enabled) => SetItemClickable(activeItem, enabled);

    private void PutInFlightLayer()
    {
        badge.SetParent(layout, false);
        // 桌面上方，但范本和放大证件之下，原落盘演出不抢点击。
        badge.SetSiblingIndex(tray.parent.GetSiblingIndex() + 1);
        SetBadgeClickable(false);
        badge.gameObject.SetActive(true);
    }

    private IEnumerator SlideIntoTray()
    {
        PutInFlightLayer();
        Vector2 start = LayoutPoint(windowFrame, new Vector2(180f, -250f));
        Vector2 destination = LayoutPoint(tray, activeItem.kind == CollectibleKind.MilkFrogBadge ? trayOffset : new Vector2(0f, 8f));
        badge.anchoredPosition = start;
        for (float elapsed = 0f; elapsed < SlideSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(elapsed / SlideSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            badge.anchoredPosition = new Vector2(Mathf.Lerp(start.x, destination.x, eased),
                Mathf.Lerp(start.y, destination.y, t * t) + Mathf.Sin(t * Mathf.PI) * 17f);
            badge.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-12f, 19f, eased));
            badge.localScale = Vector3.one * Mathf.Lerp(0.84f, 1f, eased);
            yield return null;
        }

        // 落盘时保持原来轻微回弹，再从盘中直接进入检视，不需要点取。
        for (float elapsed = 0f; elapsed < BounceSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(elapsed / BounceSeconds);
            badge.anchoredPosition = destination + Vector2.up * (13f * Mathf.Sin(t * Mathf.PI) * (1f - t));
            badge.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(19f, 0f, Mathf.SmoothStep(0f, 1f, t)));
            badge.localScale = Vector3.one;
            yield return null;
        }
        badge.anchoredPosition = destination;
        badge.localScale = Vector3.one;
        badge.localRotation = Quaternion.identity;
        yield return null;
        yield return OpenPreview(destination);
    }

    // 保持实际游戏区域的坐标、比例，在宽屏/窄屏时也不会导致物品飞错位置。
    private void SyncPreviewLayout()
    {
        previewContents.sizeDelta = layout.rect.size;
        previewContents.anchoredPosition = layout.anchoredPosition;
        previewContents.localScale = layout.localScale;
    }

    private void SetPreviewFade(float alpha)
    {
        alpha = Mathf.Clamp01(alpha);
        previewDim.color = new Color(0.045f, 0.038f, 0.028f, DimAlpha * alpha);
        previewTitle.color = new Color(0.93f, 0.85f, 0.66f, alpha);
    }

    private void RaiseInputShield()
    {
        previewLayer.gameObject.SetActive(true);
        previewLayer.SetAsLastSibling();
        SyncPreviewLayout();
        closeButton.interactable = false;
        SetPreviewFade(0f);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previewLayer.gameObject);
    }

    private IEnumerator OpenPreview(Vector2 start)
    {
        Vector3 startScale = badge.localScale;
        Quaternion startRotation = badge.localRotation;
        previewTitle.text = rewardPreview ? "获得：" + activeItem.displayName : activeItem.displayName;
        RaiseInputShield();
        badge.SetParent(previewContents, false);
        badge.SetAsLastSibling();
        badge.anchoredPosition = start;
        badge.localScale = startScale;
        badge.localRotation = startRotation;
        // 模态背景同步压暗；奶蛙和贴纸从铁盘、茶盒直接居中、再次检视从桌面原位置放大。
        float scale = PreviewScale();
        for (float elapsed = 0f; elapsed < OpenSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(elapsed / OpenSeconds);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            badge.anchoredPosition = Vector2.Lerp(start, Vector2.zero, eased);
            badge.localScale = Vector3.Lerp(startScale, Vector3.one * scale, eased);
            badge.localRotation = Quaternion.Slerp(startRotation, Quaternion.identity, eased);
            SetPreviewFade(Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        badge.anchoredPosition = Vector2.zero;
        badge.localScale = Vector3.one * scale;
        badge.localRotation = Quaternion.identity;
        SetPreviewFade(1f);
        SetBadgeClickable(true);
        closeButton.interactable = true;
        IsPreviewOpen = true;
    }

    // 同一套倾斜逻辑响应悬停和实际 UI 拖动事件；拖动离开物品时也会自然回正。
    private void AddDragEvent(ItemView item, EventTrigger gestures, EventTriggerType type)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data =>
        {
            if (!IsPreviewOpen || activeItem != item) return;
            dragging = type != EventTriggerType.EndDrag;
            dragPoint = ((PointerEventData)data).position;
        });
        gestures.triggers.Add(entry);
    }

    private void Update()
    {
        if (previewLayer != null && previewLayer.gameObject.activeSelf) SyncPreviewLayout();
        if (!IsPreviewOpen) return;
        Vector3 target = Vector3.zero;
        float light = 0f;

        // 鼠标在可见徽章区域内移动或拖动，产生细小的双轴倾斜；退出后自然回正。
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(badge,
                dragging ? dragPoint : (Vector2)Input.mousePosition, canvasCamera, out local)
            && badge.rect.Contains(local))
        {
            float x = Mathf.Clamp(local.x / (badge.rect.width * 0.5f), -1f, 1f);
            float y = Mathf.Clamp(local.y / (badge.rect.height * 0.5f), -1f, 1f);
            target = new Vector3(-y * MaxTilt, x * MaxTilt, -x * 3f);
            light = Mathf.Clamp01((1f + x - y) * 0.5f);
        }
        float damping = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
        art.localRotation = Quaternion.Slerp(art.localRotation, Quaternion.Euler(target), damping);
        // 沿用原图材质，只让金色随倾角轻微变化，不引入新纹理、着色器或音频。
        Color highlight = Vector3.SqrMagnitude(target) > 0f
            ? Color.Lerp(new Color(0.94f, 0.90f, 0.82f), Color.white, light) : Color.white;
        artwork.color = Color.Lerp(artwork.color, highlight, damping);
    }

    public void ClosePreview()
    {
        // 首次收起才领取，之后只是把同一个已领取的徽章放回桌面。
        if (!IsPreviewOpen || (rewardPreview && !WorkdayProgress.TryCollectCollectible(activeItem.kind))) return;
        rewardPreview = false;
        IsPreviewOpen = false;
        dragging = false;
        closeButton.interactable = false;
        SetBadgeClickable(false);
        StartCoroutine(FlyToRestingPlace());
    }

    private IEnumerator FlyToRestingPlace()
    {
        Vector2 start = badge.anchoredPosition;
        Vector2 destination = RestPoint(activeItem.kind);
        Vector3 startScale = badge.localScale;
        Vector3 targetScale = RestScale(activeItem);
        float targetAngle = RestAngle(activeItem.kind);
        Quaternion startTilt = art.localRotation;
        Color startColor = artwork.color;

        for (float elapsed = 0f; elapsed < CloseSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(elapsed / CloseSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            badge.anchoredPosition = Vector2.Lerp(start, destination, eased)
                + Vector2.up * (30f * Mathf.Sin(eased * Mathf.PI));
            badge.localScale = Vector3.Lerp(startScale, targetScale, eased);
            badge.localEulerAngles = new Vector3(0f, 0f, targetAngle * eased);
            art.localRotation = Quaternion.Slerp(startTilt, Quaternion.identity, eased);
            artwork.color = Color.Lerp(startColor, Color.white, eased);
            SetPreviewFade(1f - eased);
            yield return null;
        }
        AttachToRestingPlace(activeItem);
        SetPreviewFade(0f);
        previewLayer.gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        activeItem = null;
        IsBusy = false;
    }

    private void AttachToRestingPlace(ItemView item)
    {
        bool inTray = item.kind == CollectibleKind.LornTeaGift;
        // 茶盒是盘的子物体，绘制在铁盘之上、证件区之前；证件覆盖盘时永远优先响应。
        item.rect.SetParent(inTray ? tray : layout, false);
        if (inTray) item.rect.SetAsLastSibling();
        else item.rect.SetSiblingIndex(tray.parent.GetSiblingIndex() + 1);
        item.rect.anchoredPosition = inTray ? TeaTrayOffset() : RestPoint(item.kind);
        item.rect.localScale = RestScale(item);
        item.rect.localEulerAngles = new Vector3(0f, 0f, RestAngle(item.kind));
        item.art.localRotation = Quaternion.identity;
        item.artwork.color = Color.white;
        item.rect.gameObject.SetActive(true);
        SetItemClickable(item, true);
    }

    private void OnDestroy()
    {
        foreach (ItemView item in items.Values)
            if (item.button != null) item.button.onClick.RemoveListener(item.reopenAction);
        if (closeButton != null) closeButton.onClick.RemoveListener(ClosePreview);
    }
}
