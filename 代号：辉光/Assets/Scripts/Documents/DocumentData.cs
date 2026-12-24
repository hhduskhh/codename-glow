using UnityEngine;

public enum DocumentType { IdentityCard, EntryPermit, CargoPermit, QuarantineCertificate, ArmsPermit }

// 数据卡片只保存内容，操作和显示交给其他组件。
[CreateAssetMenu(fileName = "IdentityCard", menuName = "辉光/身份证数据")]
public class DocumentData : ScriptableObject
{
    public DocumentType documentType = DocumentType.IdentityCard;
    public string personName;
    public string personNumber;
    public string settlement;
    public string permittedDistrict;
    public bool isAltered;
    // 仅默?墨?的身份证使用，真实文字被墨水遮挡，不伪造其他字段。
    public bool inkObscured;
    public Sprite photo;
    [Tooltip("游戏日期，使用 yyyy-MM-dd，例如 2745-12-31。")]
    public string validUntil;
    public string stampId;
    public Sprite stamp;

    public string cargoPermitNumber;
    public string cargoName;
    public int cargoQuantity;
    public string quarantineStatus;
    public string controlledItem;
    public string useRestriction;
}
