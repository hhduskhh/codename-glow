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
    public DocumentData entryPermit;
    // 窗口正面与核对照片分别配置，切换监控不修改身份数据。
    public Sprite frontPortrait;
    public Sprite backPlaceholder;
    public Sprite infraredPlaceholder;
    public bool isImpostor;
    // 空白使用普通对话。剧情只认表里的组名，不根据证件上的姓名猜身份。
    public string storyGroup;
    [TextArea] public string testDescription;
}
