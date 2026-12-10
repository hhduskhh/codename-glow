using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DocumentView : MonoBehaviour
{
    [SerializeField] private TMP_Text typeText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private TMP_Text settlementText;
    [SerializeField] private TMP_Text validUntilText;
    [SerializeField] private TMP_Text stampIdText;
    [SerializeField] private Image photoImage;
    [SerializeField] private Image stampImage;

    public void ShowDocument(DocumentData data)
    {
        if (data == null)
        {
            ClearDisplay();
            return;
        }
        if (data.documentType == DocumentType.EntryPermit)
        {
            ShowPermit(data.personName, data.validUntil, data.permittedDistrict, data.stampId, data.stamp, data.isAltered);
            return;
        }
        SetText(typeText, "居民身份证");
        SetText(nameText, "姓名：" + data.personName);
        SetText(numberText, "编号：" + data.personNumber);
        SetText(settlementText, "居住地：" + data.settlement);
        SetText(validUntilText, "有效期至：" + data.validUntil);
        SetText(stampIdText, data.stampId);
        SetImage(photoImage, data.photo);
        SetImage(stampImage, data.stamp);
    }

    // 范本只说明字段和格式，不把某个人的姓名或居住地当成正确答案。
    public void ShowFormatSample(DocumentRules rules)
    {
        if (rules == null)
        {
            ClearDisplay();
            return;
        }
        ShowDocument(rules.sampleDocument);
        SetText(typeText, "身份证格式示意");
        SetText(nameText, "姓名：示例姓名");
        string exampleNumber = rules.numberPrefix;
        for (int i = 0; i < rules.numberDigitCount; i++) exampleNumber += "0";
        SetText(numberText, "编号：" + exampleNumber);
        SetText(settlementText, "居住地：示例居住地");
        SetText(validUntilText, "有效期至：2031-12-31");
        SetText(stampIdText, rules.validStampId);
        SetImage(stampImage, rules.validStamp);
    }

    public void ShowPermitSample(DocumentRules rules)
    {
        ShowPermit("示例姓名", "年-月-日", rules.checkpointDistrict, rules.permitStampId, rules.permitStamp, false);
        SetText(typeText, "入境许可证格式示意");
        SetText(validUntilText, "本地免证：" + rules.localSettlement);
    }

    private void ShowPermit(string holder, string expiry, string district, string sealId, Sprite seal, bool altered)
    {
        ClearDisplay();
        SetText(typeText, "入境许可证");
        SetText(nameText, "持有人：" + holder);
        SetText(numberText, "入境期限：" + expiry);
        SetText(settlementText, "准许城区：" + district);
        if (altered) SetText(validUntilText, "可见涂改痕迹");
        SetText(stampIdText, "审批公章：" + sealId);
        SetImage(stampImage, seal);
    }

    // 清除旧内容，避免缺证件时残留上一位访客的信息。
    public void ClearDisplay()
    {
        SetText(typeText, "");
        SetText(nameText, "");
        SetText(numberText, "");
        SetText(settlementText, "");
        SetText(validUntilText, "");
        SetText(stampIdText, "");
        SetImage(photoImage, null);
        SetImage(stampImage, null);
    }

    private void SetText(TMP_Text target, string content)
    {
        if (target != null) target.text = content;
    }

    private void SetImage(Image target, Sprite sprite)
    {
        if (target == null) return;
        target.sprite = sprite;
        target.enabled = sprite != null;
        target.preserveAspect = true;
        // 内容不抢鼠标事件，由父物体 DocumentButton 接收拖动与滚轮。
        target.raycastTarget = false;
    }
}
