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

    [Header("证件与范本共用版式")]
    [SerializeField] private RawImage paper;
    [SerializeField] private RawImage strip;
    [SerializeField] private TMP_Text sealCaption;
    private RawImage[] inkMarks;

    // 按实际证件类型换色，槽位可以复用，不能靠上一次的标题判断。
    private void SetPrintStyle(bool isPermit)
    {
        if (paper == null || strip == null || sealCaption == null) return;
        if (isPermit)
        {
            paper.color = new Color32(255, 240, 222, 255);
            strip.color = new Color32(120, 60, 45, 255);
            // 许可证的章号字段自带“审批公章”，相片下只标明身份。
            sealCaption.text = "持证人";
        }
        else
        {
            paper.color = new Color32(245, 255, 249, 255);
            strip.color = new Color32(35, 72, 65, 255);
            sealCaption.text = "";
        }
    }

    public void ShowDocument(DocumentData data)
    {
        HideInkMarks();
        if (data == null)
        {
            ClearDisplay();
            return;
        }
        if (data.documentType == DocumentType.EntryPermit)
        {
            ShowPermit(data);
            return;
        }
        if (data.documentType != DocumentType.IdentityCard)
        {
            ShowSpecialPermit(data);
            return;
        }
        SetPrintStyle(false);
        SetText(typeText, "居民身份证");
        SetText(nameText, "姓名：" + data.personName);
        SetText(numberText, "编号：" + data.personNumber);
        SetText(settlementText, "居住地：" + data.settlement);
        SetText(validUntilText, "有效期至：" + data.validUntil);
        SetText(stampIdText, data.stampId);
        SetImage(photoImage, data.photo);
        SetImage(stampImage, data.stamp);
        if (data.inkObscured) ShowInkMarks();
    }

    private void ShowInkMarks()
    {
        // 被覆盖的印刷值保持在数据里，但玩家只能看到真实墨迹，不会透过墨迹读出原值。
        SetText(nameText, "姓名：");
        SetText(numberText, "编号：");
        SetText(validUntilText, "有效期至：");
        if (inkMarks == null)
        {
            Texture2D ink = Resources.Load<Texture2D>("DocumentInkSmear");
            if (ink == null)
            {
                SetText(numberText, "编号：墨迹覆盖");
                return;
            }
            inkMarks = new[]
            {
                CreateInkMark(nameText, ink, -4f, false, .27f),
                CreateInkMark(numberText, ink, 3f, true, .27f),
                CreateInkMark(validUntilText, ink, -2f, false, .37f)
            };
        }
        foreach (RawImage mark in inkMarks) if (mark != null) mark.gameObject.SetActive(true);
    }

    private static RawImage CreateInkMark(TMP_Text field, Texture2D ink, float angle, bool mirror, float left)
    {
        if (field == null) return null;
        RawImage mark = new GameObject("DocumentInkMark", typeof(RawImage)).GetComponent<RawImage>();
        mark.texture = ink;
        mark.raycastTarget = false;
        RectTransform rect = mark.rectTransform;
        rect.SetParent(field.rectTransform, false);
        rect.anchorMin = new Vector2(left, -.05f);
        rect.anchorMax = new Vector2(.97f, 1.05f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localEulerAngles = new Vector3(0f, 0f, angle);
        // 保留墨迹透明晕染，去掉原素材外围较大的透明空白。
        float x = 155f / 1774f, y = 135f / 887f, w = 1436f / 1774f, h = 542f / 887f;
        mark.uvRect = mirror ? new Rect(x + w, y, -w, h) : new Rect(x, y, w, h);
        return mark;
    }

    private void HideInkMarks()
    {
        if (inkMarks == null) return;
        foreach (RawImage mark in inkMarks) if (mark != null) mark.gameObject.SetActive(false);
    }

    private void ShowSpecialPermit(DocumentData data)
    {
        ClearDisplay();
        SetSpecialStyle(data.documentType);
        SetText(nameText, "持有人：" + data.personName);
        switch (data.documentType)
        {
            case DocumentType.CargoPermit:
                SetText(typeText, "运货许可证");
                SetText(numberText, "证号：" + data.cargoPermitNumber);
                SetText(settlementText, "货物：" + data.cargoName + " ×" + data.cargoQuantity + " 箱");
                SetText(validUntilText, "通行至：" + data.validUntil);
                break;
            case DocumentType.QuarantineCertificate:
                SetText(typeText, "检疫认证");
                SetText(numberText, "货运证号：" + data.cargoPermitNumber);
                SetText(settlementText, "结果：" + data.quarantineStatus);
                SetText(validUntilText, "有效至：" + data.validUntil);
                break;
            case DocumentType.ArmsPermit:
                SetText(typeText, "持械许可证");
                SetText(numberText, "器械：" + data.controlledItem);
                SetText(settlementText, "限制：" + data.useRestriction);
                break;
        }
        SetText(stampIdText, data.stampId);
        SetImage(photoImage, data.photo);
        SetImage(stampImage, data.stamp);
    }

    public void ShowSpecialSample(DocumentType type, DocumentRules rules)
    {
        // 范本使用临时资料，同一版式也用于桌上的实物。
        DocumentData sample = ScriptableObject.CreateInstance<DocumentData>();
        sample.documentType = type;
        sample.personName = "示例姓名";
        sample.cargoPermitNumber = "HY-0000";
        sample.cargoName = "示例货品";
        sample.cargoQuantity = 4;
        sample.validUntil = "2746-12-31";
        sample.quarantineStatus = DocumentRules.PassedQuarantine;
        sample.controlledItem = "示例器械";
        sample.useRestriction = DocumentRules.TransitOnly;
        sample.stampId = rules.SealIdFor(type);
        sample.stamp = rules.permitStamp;
        if (rules.sampleDocument != null) sample.photo = rules.sampleDocument.photo;
        ShowSpecialPermit(sample);
        Destroy(sample);
    }

    private void SetSpecialStyle(DocumentType type)
    {
        SetPrintStyle(true);
        if (paper == null || strip == null) return;
        switch (type)
        {
            case DocumentType.CargoPermit:
                paper.color = new Color32(245, 237, 208, 255);
                strip.color = new Color32(104, 81, 41, 255);
                break;
            case DocumentType.QuarantineCertificate:
                paper.color = new Color32(227, 242, 255, 255);
                strip.color = new Color32(37, 76, 108, 255);
                break;
            case DocumentType.ArmsPermit:
                paper.color = new Color32(237, 226, 246, 255);
                strip.color = new Color32(81, 52, 95, 255);
                break;
        }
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
        SetPrintStyle(false);
        SetText(typeText, "身份证格式示意");
        SetText(nameText, "姓名：示例姓名");
        string exampleNumber = rules.numberPrefix;
        for (int i = 0; i < rules.numberDigitCount; i++) exampleNumber += "0";
        SetText(numberText, "编号：" + exampleNumber);
        SetText(settlementText, "居住地：示例居住地");
        SetText(validUntilText, "有效期至：2746-12-31");
        SetText(stampIdText, rules.validStampId);
        SetImage(stampImage, rules.validStamp);
    }

    public void ShowPermitSample(DocumentRules rules)
    {
        // 许可证范本和身份证范本共用同一张示例照。
        Sprite samplePhoto = null;
        if (rules.sampleDocument != null) samplePhoto = rules.sampleDocument.photo;

        ClearDisplay();
        SetText(typeText, "入境许可证格式示意");
        SetPermitFields("示例姓名", "年-月-日", rules.checkpointDistrict, rules.permitStampId);
        SetImage(photoImage, samplePhoto);
        SetImage(stampImage, rules.permitStamp);
    }

    private void ShowPermit(DocumentData data)
    {
        ClearDisplay();
        SetText(typeText, "入境许可证");
        SetPermitFields(data.personName, data.validUntil, data.permittedDistrict, data.stampId);
        if (data.isAltered) SetText(validUntilText, "可见涂改痕迹");
        SetImage(photoImage, data.photo);
        SetImage(stampImage, data.stamp);
    }

    private void SetPermitFields(string holder, string expiry, string district, string sealId)
    {
        SetPrintStyle(true);
        SetText(nameText, "持有人：" + holder);
        SetText(numberText, "入境期限：" + expiry);
        SetText(settlementText, "准许城区：" + district);
        SetText(stampIdText, "审批公章：" + sealId);
    }

    // 清除旧内容，避免缺证件时残留上一位访客的信息。
    public void ClearDisplay()
    {
        HideInkMarks();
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
