using UnityEngine;

[CreateAssetMenu(fileName = "TestRules", menuName = "辉光/证件测试标准")]
public class DocumentRules : ScriptableObject
{
    public string standardName = "身份证格式范本";
    public string numberPrefix = "HG-";
    public int numberDigitCount = 4;
    public string validStampId = "HG-TEST-01";
    public Sprite validStamp;
    public DocumentData sampleDocument;
}
