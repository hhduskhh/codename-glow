using UnityEngine;

// 访客本人和证件分开，才能比较照片；identityCard 留空代表未携带身份证。
[CreateAssetMenu(fileName = "Visitor", menuName = "辉光/测试访客")]
public class VisitorData : ScriptableObject
{
    public string visitorId;
    public string personNumber;
    public string settlement;
    public string visitorName;
    public Sprite appearance;
    public DocumentData identityCard;
    [TextArea] public string testDescription;
}
