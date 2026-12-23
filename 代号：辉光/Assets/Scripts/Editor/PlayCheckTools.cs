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

    internal static void CheckHeatSources(bool expectedDouble)
    {
        Image heat = GameObject.Find("MonitorSilhouette").GetComponent<Image>();
        string label = GameObject.Find("ScreenLabel").GetComponent<TMPro.TMP_Text>().text;
        Require(heat.enabled && heat.sprite != null, "未显示红外人物");
        Require((heat.material.GetFloat("_IsImpostor") > 0.5f) == expectedDouble, "红外热源数量错误");
        Require(!label.Contains("红外") && !label.Contains("两处热源"), "监控仍显示模式或热源提示");
    }

    internal static void CheckMonitorPose(VisitorData visitor)
    {
        Sprite front = GameObject.Find("VisitorPhoto").GetComponent<Image>().sprite;
        Image back = GameObject.Find("MonitorBack").GetComponent<Image>();
        Require(front != null && back.enabled && back.sprite != null, "缺少正面或背影");
        if (front.name == "PonytailGirlArmExtended")
            Require(back.sprite.name == "PonytailGirlArmExtendedBack", "伸手时背影错误");
        else if (front.name == "YellowCreatureLaughing")
            Require(back.sprite.name == "YellowCreatureLaughingBack", "大笑时背影错误");
        else
            Require(back.sprite == visitor.backPlaceholder, "背影与当前访客不一致");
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

    internal static void CheckBubbles(DialogueLine line)
    {
        Canvas.ForceUpdateCanvases();
        Button panel = ButtonNamed("DialoguePanel");
        bool canContinue = line.condition == DialogueCondition.Continue && !line.isPause;
        Require(panel.IsInteractable() == canContinue && panel.targetGraphic.raycastTarget == canContinue,
            "对话点击状态错误");
        string shown = "";
        int arrows = 0;
        var occupied = new System.Collections.Generic.List<Rect>();
        foreach (RectTransform bubble in panel.transform)
        {
            if (!bubble.gameObject.activeSelf) continue;
            if (bubble.name != "Current" && bubble.name != "History") continue;
            var body = bubble.GetComponentInChildren<TMPro.TMP_Text>();
            body.ForceMeshUpdate();
            Require(!body.isTextOverflowing && !body.isTextTruncated, "台词溢出 " + body.text);
            Rect bounds = bubble.rect;
            bounds.position += (Vector2)bubble.localPosition;
            Rect window = ((RectTransform)panel.transform).rect;
            Require(window.Contains(bounds.min) && window.Contains(bounds.max), "气泡越界 " + body.text);
            foreach (Rect other in occupied) Require(!other.Overlaps(bounds), "气泡重叠 " + body.text);
            occupied.Add(bounds);
            if (bubble.Find("Next").gameObject.activeSelf) arrows++;
            if (bubble.name != "Current") continue;
            Require((bubble.anchorMin.x == 0) == (line.type == "player"), "说话人方向错误");
            shown += body.text;
        }
        Require(shown == line.text, "台词不一致 " + shown + " / " + line.text);
        Require(arrows == (canContinue ? 1 : 0), "继续箭头错误");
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
