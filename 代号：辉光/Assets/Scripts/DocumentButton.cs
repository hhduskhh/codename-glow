using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 继承 Button，保留按钮的点击反馈，同时接收拖动、滚轮和右键事件。
[RequireComponent(typeof(UnityEngine.UI.Image))]
public class DocumentButton : UnityEngine.UI.Button, IBeginDragHandler, IDragHandler,
    IEndDragHandler, IScrollHandler
{
    [SerializeField] private float enlargedScale = 2f;
    [SerializeField] private float minimumScale = 1f;
    [SerializeField] private float maximumScale = 3f;
    [SerializeField] private float zoomStep = 0.15f;
    [SerializeField, Min(1f)] private float visibleEdgeSize = 24f;

    private RectTransform documentRect;
    private RectTransform desktopArea;
    private RectTransform inspectionArea;
    private RectTransform screenArea;
    private readonly Vector3[] documentCorners = new Vector3[4];
    private Vector2 savedDeskPosition;
    private Vector3 savedDeskScale;
    private Vector2 dragOffset;
    private bool isEnlarged;
    private bool isDragging;
    private bool hasDragged;
    private bool hasMoved;
    private Vector2 initialDeskPosition;
    private Vector3 initialDeskScale;

    public event Action DragCompleted;

    protected override void Awake()
    {
        base.Awake();
        documentRect = (RectTransform)transform;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null) screenArea = (RectTransform)canvas.rootCanvas.transform;
        onClick.AddListener(Enlarge);
    }

    protected override void OnDestroy()
    {
        onClick.RemoveListener(Enlarge);
        base.OnDestroy();
    }

    public void Initialize(RectTransform desktop, RectTransform inspection)
    {
        documentRect = (RectTransform)transform;
        desktopArea = desktop;
        inspectionArea = inspection;
        initialDeskPosition = documentRect.anchoredPosition;
        initialDeskScale = documentRect.localScale;
    }

    public void ResetForVisitor()
    {
        // 跨访客的复位始终回到 Inspector 配置的位置，右键归还则保留本人的摆放位置。
        isDragging = false;
        isEnlarged = false;
        hasDragged = false;
        hasMoved = false;
        documentRect.SetParent(desktopArea, false);
        documentRect.anchoredPosition = initialDeskPosition;
        documentRect.localScale = initialDeskScale;
        transform.SetAsLastSibling();
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            hasDragged = false;
            transform.SetAsLastSibling();
        }
    }

    public override void OnPointerClick(PointerEventData eventData)
    {
        if (!IsActive() || !IsInteractable())
        {
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            ReturnToDesk();
        }
        else if (!hasDragged)
        {
            base.OnPointerClick(eventData);
        }
    }

    public void Enlarge()
    {
        if (isEnlarged || desktopArea == null || inspectionArea == null)
        {
            return;
        }

        // 保存桌面状态，查看时临时移到上层，避免被桌面旁的其他 UI 遮住。
        savedDeskPosition = documentRect.anchoredPosition;
        savedDeskScale = documentRect.localScale;
        isEnlarged = true;
        documentRect.SetParent(inspectionArea, false);
        documentRect.SetAsLastSibling();
        documentRect.anchoredPosition = Vector2.zero;
        SetInspectionScale(enlargedScale);
    }

    public void ReturnToDesk()
    {
        if (!isEnlarged || desktopArea == null)
        {
            return;
        }

        isDragging = false;
        isEnlarged = false;
        documentRect.SetParent(desktopArea, false);
        documentRect.localScale = savedDeskScale;
        documentRect.anchoredPosition = savedDeskPosition;
        documentRect.SetAsLastSibling();
        ClampToArea(desktopArea);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !IsInteractable())
        {
            return;
        }

        RectTransform area = documentRect.parent as RectTransform;
        Vector2 pointerPosition;
        if (area == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            area, eventData.position, eventData.pressEventCamera, out pointerPosition))
        {
            return;
        }

        isDragging = true;
        hasDragged = true;
        hasMoved = false;
        // 保留抓取点到证件中心的偏移，开始拖动时证件不会跳到鼠标中心。
        dragOffset = (Vector2)documentRect.localPosition - pointerPosition;
        eventData.eligibleForClick = false;
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        RectTransform area = documentRect.parent as RectTransform;
        Vector2 pointerPosition;
        if (area != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
            area, eventData.position, eventData.pressEventCamera, out pointerPosition))
        {
            Vector3 previousPosition = documentRect.localPosition;
            documentRect.localPosition = pointerPosition + dragOffset;
            if (isEnlarged)
            {
                ClampToScreen();
            }
            else
            {
                ClampToArea(area);
            }
            if ((documentRect.localPosition - previousPosition).sqrMagnitude > 0.01f) hasMoved = true;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            bool finishedMoving = isDragging && hasMoved;
            isDragging = false;
            if (finishedMoving) DragCompleted?.Invoke();
        }
        // hasDragged 留到下一次左键按下再清除，防止松手被当成单击放大。
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (isEnlarged && !isDragging && IsInteractable())
        {
            SetInspectionScale(documentRect.localScale.x + eventData.scrollDelta.y * zoomStep);
        }
    }

    private void SetInspectionScale(float scale)
    {
        // 查看时允许证件部分超出屏幕，缩放不再受左侧查看区域大小限制。
        float clampedScale = Mathf.Clamp(scale, minimumScale, maximumScale);
        documentRect.localScale = new Vector3(clampedScale, clampedScale, 1f);
        ClampToScreen();
    }

    private void ClampToScreen()
    {
        if (screenArea == null) return;

        // 统一转到根 Canvas 坐标，避免左侧查看区域的位置限制拖动范围。
        documentRect.GetWorldCorners(documentCorners);
        Vector3 bottomLeft = screenArea.InverseTransformPoint(documentCorners[0]);
        Vector3 topRight = screenArea.InverseTransformPoint(documentCorners[2]);
        Rect screenRect = screenArea.rect;
        float visibleWidth = Mathf.Min(visibleEdgeSize, topRight.x - bottomLeft.x, screenRect.width);
        float visibleHeight = Mathf.Min(visibleEdgeSize, topRight.y - bottomLeft.y, screenRect.height);
        Vector3 correction = Vector3.zero;

        // 只在即将整张移出屏幕时推回，留下少量可再次抓住的边缘。
        if (topRight.x < screenRect.xMin + visibleWidth)
            correction.x = screenRect.xMin + visibleWidth - topRight.x;
        else if (bottomLeft.x > screenRect.xMax - visibleWidth)
            correction.x = screenRect.xMax - visibleWidth - bottomLeft.x;

        if (topRight.y < screenRect.yMin + visibleHeight)
            correction.y = screenRect.yMin + visibleHeight - topRight.y;
        else if (bottomLeft.y > screenRect.yMax - visibleHeight)
            correction.y = screenRect.yMax - visibleHeight - bottomLeft.y;

        documentRect.position += screenArea.TransformVector(correction);
    }

    private void ClampToArea(RectTransform area)
    {
        // 本场景的证件使用居中锚点和轴心；按缩放后的半宽、半高限制位置。
        float halfWidth = documentRect.rect.width * documentRect.localScale.x * 0.5f;
        float halfHeight = documentRect.rect.height * documentRect.localScale.y * 0.5f;
        float horizontalRange = Mathf.Max(0f, area.rect.width * 0.5f - halfWidth);
        float verticalRange = Mathf.Max(0f, area.rect.height * 0.5f - halfHeight);
        Vector3 position = documentRect.localPosition;
        position.x = Mathf.Clamp(position.x, -horizontalRange, horizontalRange);
        position.y = Mathf.Clamp(position.y, -verticalRange, verticalRange);
        documentRect.localPosition = position;
    }
}
