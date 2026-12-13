using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static StageSixProperties;

// 只用玩家能看到的材料核对问题，不能直接拿生成时的错误编号充当检查结果。
public static class StageSevenChecks
{
    public static void CheckPair(VisitorData visitor, DocumentRules rules, InspectionResult result)
    {
        DocumentData card = visitor.identityCard;
        DocumentData permit = visitor.entryPermit;
        List<InspectionReason> visible = new List<InspectionReason>();
        if (card.personNumber.Length != rules.numberPrefix.Length + rules.numberDigitCount)
        {
            visible.Add(InspectionReason.WrongNumber);
            Require(result.reasons.Contains("人员编号格式无效。"), "编号缺位应按范本说明格式问题");
        }
        if (card.photo != visitor.appearance && card.photo != null) visible.Add(InspectionReason.Photo);
        if (string.CompareOrdinal(card.validUntil, rules.currentDate) < 0) visible.Add(InspectionReason.Expired);
        if (!card.stamp && card.stampId == "") visible.Add(InspectionReason.MissingStamp);
        else if (card.stamp && card.stamp != rules.validStamp && card.stampId != rules.validStampId)
            visible.Add(InspectionReason.WrongStamp);

        if (permit)
        {
            if (card.personName != permit.personName) visible.Add(InspectionReason.DifferentHolder);
            if (permit.isAltered) visible.Add(InspectionReason.Altered);
            if (string.CompareOrdinal(permit.validUntil, rules.currentDate) < 0) visible.Add(InspectionReason.PermitDate);
            if (!permit.stamp && permit.stampId == "") visible.Add(InspectionReason.PermitStamp);
        }
        string plan = visitor.testDescription;
        Require(visible.Count == 2 && visible[0] != visible[1], "证件没有两处可辨认的问题 " + plan);
        Require(plan.EndsWith(" " + visible[0] + "+" + visible[1]) ||
            plan.EndsWith(" " + visible[1] + "+" + visible[0]), "证件与抽取结果不符 " + plan);
        Require(result.ExpectedDecision == InspectionDecision.Reject && result.firstReason == visible[0],
            "拒绝解释不是第一条可观察的错误 " + plan);
        Require(result.reasons.Count == 2 && result.reasons[0] != result.reasons[1], "重复记录同一错误");
    }

    // 实际拖开叠放的证件，避免只检查到被另一张证件挡住的文字。
    public static void SeparateDocuments()
    {
        RectTransform card = GameObject.Find("IdentityCard").GetComponent<RectTransform>();
        RectTransform permit = GameObject.Find("DocumentSlot2").GetComponent<RectTransform>();
        DragDocument(card, Vector2.left);
        DragDocument(permit, Vector2.right);
        Vector3[] corners = new Vector3[4];
        card.GetWorldCorners(corners);
        float right = corners[2].x;
        permit.GetWorldCorners(corners);
        Require(right < corners[0].x, "拖开后身份证仍挡住许可证");
    }

    private static void DragDocument(RectTransform document, Vector2 direction)
    {
        DocumentButton button = document.GetComponent<DocumentButton>();
        PointerEventData pointer = new PointerEventData(EventSystem.current);
        pointer.position = RectTransformUtility.WorldToScreenPoint(null, document.position);
        button.OnBeginDrag(pointer);
        pointer.position += direction * Screen.width * 0.1f;
        button.OnDrag(pointer);
        button.OnEndDrag(pointer);
    }

    // 检查实际显示的文字和图片。许可证的入境期限显示在第二行，涂改提示另占一行。
    public static void CheckDisplay(VisitorData visitor)
    {
        Canvas.ForceUpdateCanvases();
        DocumentData card = visitor.identityCard;
        CheckField("IdentityCard/NumberText", card.personNumber);
        CheckField("IdentityCard/ValidUntilText", card.validUntil);
        CheckField("IdentityCard/NameText", card.personName);
        CheckField("IdentityCard/StampIdText", card.stampId);
        CheckImage("IdentityCard/PhotoImage", card.photo);
        CheckImage("IdentityCard/StampImage", card.stamp);
        DocumentData permit = visitor.entryPermit;
        if (!permit) return;
        CheckField("DocumentSlot2/NameText", permit.personName);
        CheckField("DocumentSlot2/NumberText", permit.validUntil);
        CheckField("DocumentSlot2/StampIdText", "审批公章：" + permit.stampId);
        CheckImage("DocumentSlot2/StampImage", permit.stamp);
        if (permit.isAltered) CheckField("DocumentSlot2/ValidUntilText", "可见涂改痕迹");
    }

    private static void CheckField(string path, string value)
    {
        TMP_Text label = GameObject.Find(path).GetComponent<TMP_Text>();
        Require(label.isActiveAndEnabled && !label.isTextOverflowing && label.text.EndsWith(value),
            "证件内容未完整显示 " + path + " " + label.text);
        if (value == "") Require(label.text == "", "缺章时残留旧章号");
    }

    private static void CheckImage(string path, Sprite sprite)
    {
        Image image = GameObject.Find(path).GetComponent<Image>();
        Require(image.sprite == sprite && image.isActiveAndEnabled == (sprite != null), "图片与证件不符 " + path);
    }
}
