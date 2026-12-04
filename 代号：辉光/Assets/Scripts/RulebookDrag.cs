using UnityEngine;
using UnityEngine.EventSystems;

// 只挂在范本纸张 ReferencePage 上，防误触遮挡层不跟着移动。
[RequireComponent(typeof(RectTransform))]
public class RulebookDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField, Min(1f)] private float visibleEdgeSize = 24f;

    private RectTransform pageRect;
    private RectTransform parentRect;
    private RectTransform screenArea;
    private readonly Vector3[] pageCorners = new Vector3[4];
    private Vector2 dragOffset;
    private bool isDragging;

    private void Awake()
    {
        pageRect = (RectTransform)transform;
        parentRect = transform.parent as RectTransform;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null) screenArea = (RectTransform)canvas.rootCanvas.transform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || parentRect == null) return;

        Vector2 pointerPosition;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect, eventData.position, eventData.pressEventCamera, out pointerPosition)) return;

        // 保留抓取点的偏移，开始拖动时纸张不会跳到鼠标中心。
        dragOffset = (Vector2)pageRect.localPosition - pointerPosition;
        isDragging = true;
        eventData.eligibleForClick = false;
        pageRect.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || eventData.button != PointerEventData.InputButton.Left) return;

        Vector2 pointerPosition;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect, eventData.position, eventData.pressEventCamera, out pointerPosition))
        {
            pageRect.localPosition = pointerPosition + dragOffset;
            ClampToScreen();
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) isDragging = false;
    }

    private void OnDisable()
    {
        // 关闭范本时结束本次拖动，重新打开后等待新的鼠标操作。
        isDragging = false;
    }

    private void ClampToScreen()
    {
        if (screenArea == null) return;

        pageRect.GetWorldCorners(pageCorners);
        Vector3 bottomLeft = screenArea.InverseTransformPoint(pageCorners[0]);
        Vector3 topRight = screenArea.InverseTransformPoint(pageCorners[2]);
        Rect screenRect = screenArea.rect;
        float visibleWidth = Mathf.Min(visibleEdgeSize, topRight.x - bottomLeft.x, screenRect.width);
        float visibleHeight = Mathf.Min(visibleEdgeSize, topRight.y - bottomLeft.y, screenRect.height);
        Vector3 correction = Vector3.zero;

        // 与证件相同：允许部分移出屏幕，至少留下可重新抓住的边缘。
        if (topRight.x < screenRect.xMin + visibleWidth)
            correction.x = screenRect.xMin + visibleWidth - topRight.x;
        else if (bottomLeft.x > screenRect.xMax - visibleWidth)
            correction.x = screenRect.xMax - visibleWidth - bottomLeft.x;

        if (topRight.y < screenRect.yMin + visibleHeight)
            correction.y = screenRect.yMin + visibleHeight - topRight.y;
        else if (bottomLeft.y > screenRect.yMax - visibleHeight)
            correction.y = screenRect.yMax - visibleHeight - bottomLeft.y;

        pageRect.position += screenArea.TransformVector(correction);
    }
}
