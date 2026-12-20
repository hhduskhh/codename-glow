using UnityEngine;

[CreateAssetMenu(fileName = "TestRules", menuName = "辉光/证件测试标准")]
public class DocumentRules : ScriptableObject
{
    [Tooltip("测试游戏日期，使用 yyyy-MM-dd；不是电脑的现实日期。")]
    public string currentDate = "2745-06-01";
    public bool expiryDateInclusive = true;
    public string standardName = "身份证格式范本";
    public string numberPrefix = "HG-";
    public int numberDigitCount = 4;
    public string validStampId = "HG-TEST-01";
    public Sprite validStamp;
    public DocumentData sampleDocument;
    public bool inspectEntryPermits;
    public bool enableReporting;
    public string localSettlement;
    public string checkpointDistrict;
    public string permitStampId;
    public Sprite permitStamp;

    [Header("新增证件按工作日开放")]
    public bool inspectCargo;
    public bool inspectQuarantine;
    public bool inspectArms;
    public const string PassedQuarantine = "合格";
    public const string TransitOnly = "仅限封存运输";

    public string SealIdFor(DocumentType type)
    {
        switch (type)
        {
            case DocumentType.CargoPermit: return "货运审批章";
            case DocumentType.QuarantineCertificate: return "检疫机构章";
            case DocumentType.ArmsPermit: return "持械审批章";
            default: return permitStampId;
        }
    }
}
