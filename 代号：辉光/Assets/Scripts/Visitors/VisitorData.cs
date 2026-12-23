using UnityEngine;

public enum LuggageType { None, Personal, BulkCargo }
public enum ItemVisibility { None, Visible, Hidden }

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
    public DocumentData cargoPermit;
    public DocumentData quarantineCertificate;
    public DocumentData armsPermit;
    // 实物信息单独保存，监控和判定使用同一份，伪造证件不会改变实物。
    public LuggageType luggageType;
    public string cargoName;
    public int cargoQuantity;
    public ItemVisibility itemVisibility;
    public string controlledItem;
    // 窗口正面与核对照片分别配置，切换监控不修改身份数据。
    public Sprite frontPortrait;
    public Sprite backPlaceholder;
    [Tooltip("红外专用剪影，留空时沿用当前背影")]
    public Sprite infraredPlaceholder;
    [Tooltip("从剪影顶部保留的高度比例，半身图填 1")]
    [Range(0.1f, 1f)] public float silhouetteHeight = 1f;
    [Tooltip("躯干中线在剪影中的横向比例，同时用于画面居中和热源定位")]
    [Range(0f, 1f)] public float torsoCenter = 0.5f;
    public bool isImpostor;
    // 空白使用普通对话。剧情只认表里的组名，不根据证件上的姓名猜身份。
    public string storyGroup;
    // 只在本次排班的临时访客上引用剧情配置，不改动原始立绘资源。
    [System.NonSerialized] public StoryVisit storyVisit;
    [TextArea] public string testDescription;

    public DocumentData[] GetPresentedDocuments(DocumentRules rules)
    {
        return new[]
        {
            identityCard,
            rules.inspectEntryPermits ? entryPermit : null,
            rules.inspectCargo ? cargoPermit : null,
            rules.inspectQuarantine ? quarantineCertificate : null,
            rules.inspectArms ? armsPermit : null
        };
    }
}
