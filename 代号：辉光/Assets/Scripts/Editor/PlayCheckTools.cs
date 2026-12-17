using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 试玩窗口和自动验收都从按钮中心发射射线，覆盖遮挡和不可点击的情况。
internal static class PlayCheckTools
{
    internal static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    internal static Button ButtonNamed(string name)
    {
        return GameObject.Find(name).GetComponent<Button>();
    }

    internal static void Click(string name)
    {
        Button button = ButtonNamed(name);
        Require(button.IsInteractable(), name + " 不可点");
        Canvas.ForceUpdateCanvases();
        RectTransform rect = (RectTransform)button.transform;
        PointerEventData ev = new PointerEventData(EventSystem.current);
        ev.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(ev, hits);
        Require(hits.Count > 0, name + " 无射线命中 " + ev.position + " screen " + Screen.width + "x" + Screen.height);
        GameObject hit = hits[0].gameObject;
        Require(hit.GetComponentInParent<Button>() == button, name + " 被遮挡 " + hit.name);
        ExecuteEvents.ExecuteHierarchy(hit, ev, ExecuteEvents.pointerClickHandler);
    }

    internal static float ReadClockMinutes()
    {
        Transform clock = GameObject.Find("Clock").transform;
        float hourAngle = clock.Find("HourHand").localEulerAngles.z;
        float minuteAngle = clock.Find("MinuteHand").localEulerAngles.z;
        float minutes = (360f - hourAngle) * 2f;
        // 旋转角反算有微小浮点误差，避免把 07:59:59.999 当成晚上。
        if (minutes < 480f - 0.001f) minutes += 720f;
        float error = Mathf.DeltaAngle(minuteAngle, -6f * (minutes % 60));
        Require(Mathf.Abs(error) < 0.1f, "时针和分针不同步");
        return minutes;
    }

    internal static string ReadClock()
    {
        int minutes = Mathf.FloorToInt(ReadClockMinutes() + 0.001f);
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }
}
