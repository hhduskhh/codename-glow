using System;
using UnityEngine;

// 每一栏代表一位普通来客。先从栏内任选一种情况，再把各栏打乱。
[Serializable]
public class VisitorCase
{
    public string label;
    public bool fromOutside;
    public bool isImpostor;
    public LuggageType luggageType;
    public ItemVisibility itemVisibility;
    public InspectionReason[] possibilities;
    [Range(0, 1)] public float impostorChance;
    public InspectionReason[] impostorPossibilities;
}

// 旧剧情没有填写这个选项，默认保留原来的北岸居住地。
public enum OutsideResidence
{
    [InspectorName("北岸聚居地")] NorthBank = 0,
    [InspectorName("西水矿坊")] WestMine = 1,
    [InspectorName("随机外地")] Random = 2
}

public enum AttackTiming { Immediate, AfterHome }

// 固定出场只绑定到某一天的案例库，姓名和普通访客的随机顺序不参与剧情判定。
[Serializable]
public class StoryVisit
{
    [Min(0), Tooltip("在几名普通访客之后出场。同一位置按列表先后顺序出场。")]
    public int afterRegular;
    [Tooltip("到点后继续叫到此人之前的访客，保留策划表指定的出场名次。")]
    public bool keepRankAtClosing;
    public string group;
    public string displayName;
    public VisitorData appearance;
    public InspectionReason issue;
    public InspectionReason additionalIssue;
    public bool isImpostor;
    [Tooltip("仅对需要上报的剧情伪人生效。未指定真身时直接用当前立绘袭击。")]
    public bool attacksOnMistake;
    public AttackTiming approvalAttack;
    public AttackTiming rejectionAttack;
    [Tooltip("隐藏典型热源，实际身份和上报判定不变。")]
    public bool hidesHeatSignature;
    [Min(0), Tooltip("通缉令的政策上报悬赏，仅帕西安使用。")]
    public int reportBounty;
    public string cargoDescription;

    public bool AttacksImmediately(InspectionDecision decision)
    {
        // 木更不是感染者，合法放行；仅拒绝时因剧情动机袭击，上报不会死亡。
        if (group == "GMprgm") return decision == InspectionDecision.Reject;
        if (!isImpostor || decision == InspectionDecision.Report) return false;

        // 江浣娟只有在云溪氓已进城、自己被拒绝时才会失控。其余情况正常记账。
        if (group == "Couple_Female")
            return WorkdayProgress.HasMaleLoverEntered && decision == InspectionDecision.Reject;

        return attacksOnMistake && !AttacksAtHome(decision);
    }

    public bool AttacksAtHome(InspectionDecision decision)
    {
        if (!attacksOnMistake || !isImpostor) return false;
        if (decision == InspectionDecision.Approve) return approvalAttack == AttackTiming.AfterHome;
        if (decision == InspectionDecision.Reject) return rejectionAttack == AttackTiming.AfterHome;
        return false;
    }

    public Sprite attackPortrait;
    [Tooltip("脸部中心在袭击立绘中的比例位置，从左下角起算。")]
    public Vector2 attackFaceCenter;
    [Range(0, 1), Tooltip("贴脸时画面高度占原立绘高度的比例。为 0 时沿用检查站默认取景。")]
    public float attackFaceHeight;
    public bool pullScreenBeforeAttack;
    public bool useLaughInsteadOfScream;
    public bool fromOutside;
    [Tooltip("仅勾选 From Outside 时生效。对白提到具体地名时请选择固定居住地。")]
    public OutsideResidence outsideResidence;
    public LuggageType luggageType;
    public ItemVisibility itemVisibility;
    [Tooltip("没有单独动作时留空，沿用当前姿势。")]
    public Sprite offeringPortrait;
    public Sprite responsePortrait;
}

[CreateAssetMenu(menuName = "辉光/访客案例库")]
public class VisitorCaseLibrary : ScriptableObject
{
    public VisitorCase[] slots;
    public RandomImpostorLooks randomImpostorLooks;
    public StoryVisit[] storyVisits = new StoryVisit[0];
    [Tooltip("每班随机选一位有证件问题的普通访客，从这里再选一项不冲突的身份证错误。留空则不追加。")]
    public InspectionReason[] additionalCardIssues;
    public string[] temporaryNames;
    public VisitorData[] appearances;
    [Tooltip("原有外地居住地，默认北岸聚居地。")]
    public string outsideSettlement;
    public const string WestMine = "西水矿坊";
    public Sprite wrongPhoto;
    public Sprite wrongStamp;
    [Tooltip("有三胞胎剧情的工作日才填写。三人共用外貌，各有独立的证件。")]
    public VisitorData tripletAppearance;
    public string[] tripletNames;
}
