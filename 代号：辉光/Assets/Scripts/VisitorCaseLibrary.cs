using System;
using UnityEngine;

// 每一栏代表一位普通来客。先从栏内任选一种情况，再把各栏打乱。
[Serializable]
public class VisitorCase
{
    public string label;
    public bool fromOutside;
    public bool isImpostor;
    public InspectionReason[] possibilities;
}

[CreateAssetMenu(menuName = "辉光/访客案例库")]
public class VisitorCaseLibrary : ScriptableObject
{
    public VisitorCase[] slots;
    [Tooltip("每班随机选一位有证件问题的普通访客，从这里再选一项不冲突的身份证错误。留空则不追加。")]
    public InspectionReason[] additionalCardIssues;
    public string[] temporaryNames;
    public VisitorData[] appearances;
    public string outsideSettlement;
    public Sprite wrongPhoto;
    public Sprite wrongStamp;
    [Tooltip("有三胞胎剧情的工作日才填写。三人共用外貌，各有独立的证件。")]
    public VisitorData tripletAppearance;
    public string[] tripletNames;
}
