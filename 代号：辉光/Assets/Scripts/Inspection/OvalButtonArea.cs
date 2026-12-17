using UnityEngine;

// 面板图包含斜边、底板和间隙。只让按钮矩形内接的椭圆接收点击。
[RequireComponent(typeof(RectTransform))]
public class OvalButtonArea : MonoBehaviour, ICanvasRaycastFilter
{
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        RectTransform button = (RectTransform)transform;
        Rect bounds = button.rect;
        if (bounds.width <= 0f || bounds.height <= 0f) return false;

        // 转到按钮自身坐标，画布缩放后仍能对准原图。
        Vector2 localPoint;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            button, screenPoint, eventCamera, out localPoint)) return false;

        // 横纵距离分别除以半径，椭圆就变成了半径为 1 的圆。
        Vector2 offset = localPoint - bounds.center;
        float x = offset.x / (bounds.width * 0.5f);
        float y = offset.y / (bounds.height * 0.5f);
        return x * x + y * y <= 1f;
    }
}
