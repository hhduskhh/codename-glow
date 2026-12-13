using System;
using System.Collections.Generic;
using System.Globalization;

// 数值与 Dialog.csv 和 Supplement.csv 中 PJF 的 reason 对应。0 表示玩家误拒，不能编造证件问题。
public enum InspectionReason
{
    None = 0, MissingCard = 1, Expired = 2, Photo = 3, MissingStamp = 4,
    MissingNumber = 5, MissingName = 6, MissingSettlement = 7, MissingPermit = 8,
    WrongStamp = 9, WrongNumber = 10, WrongName = 11, WrongSettlement = 12,
    NonLocal = 13, DifferentHolder = 14, Altered = 15, District = 16, PermitDate = 17,
    PermitStamp = 18, CardType = 19, CardDate = 20, PermitType = 21
}

// 只保存本次标准答案，不操作场景和按钮。
public class InspectionResult
{
    public InspectionReason firstReason;
    public bool documentsValid;

    // 拒绝时只说首个明确原因，收班台账仍保留全部问题。
    public void AddReason(InspectionReason code, string description)
    {
        if (reasons.Count == 0) firstReason = code;
        reasons.Add(description);
    }

    public bool shouldReport;
    public InspectionDecision ExpectedDecision
    {
        get
        {
            if (shouldReport) return InspectionDecision.Report;
            return documentsValid ? InspectionDecision.Approve : InspectionDecision.Reject;
        }
    }
    public List<string> reasons = new List<string>();
}

public static class InspectionEvaluator
{
    public static InspectionResult Evaluate(VisitorData visitor, DocumentRules rules)
    {
        if (visitor == null || rules == null)
            throw new ArgumentException("请配置固定访客和核验规则。");

        DateTime currentDate;
        if (!DateTime.TryParseExact(rules.currentDate, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out currentDate))
            throw new ArgumentException("核验规则的当前日期须使用 yyyy-MM-dd。");

        InspectionResult result = new InspectionResult();
        result.shouldReport = rules.enableReporting && visitor.isImpostor;
        DocumentData card = visitor.identityCard;
        if (card == null)
        {
            result.AddReason(InspectionReason.MissingCard, "未提交身份证。");
            return result;
        }

        if (card.documentType != DocumentType.IdentityCard) result.AddReason(InspectionReason.CardType, "未提交正确类型的身份证。");
        if (string.IsNullOrWhiteSpace(card.personName))
            result.AddReason(InspectionReason.MissingName, "身份证缺少姓名。");
        else if (card.personName != visitor.visitorName)
            result.AddReason(InspectionReason.WrongName, "证件姓名与本人不符。");
        if (string.IsNullOrWhiteSpace(card.personNumber))
            result.AddReason(InspectionReason.MissingNumber, "身份证缺少人员编号。");
        // 缺位时，玩家能从范本看出格式错误。先报可见原因，同一个编号只记录一次。
        else if (!IsNumberValid(card.personNumber, rules))
            result.AddReason(InspectionReason.WrongNumber, "人员编号格式无效。");
        else if (card.personNumber != visitor.personNumber)
            result.AddReason(InspectionReason.WrongNumber, "证件人员编号与本人不符。");
        if (string.IsNullOrWhiteSpace(card.settlement))
            result.AddReason(InspectionReason.MissingSettlement, "身份证缺少居住地。");
        else if (card.settlement != visitor.settlement)
            result.AddReason(InspectionReason.WrongSettlement, "证件聚居地与本人不符。");

        // 当前用同一张身份图片引用核对，后续有独立证件照时可改为照片身份 ID。
        if (card.photo == null || visitor.appearance == null || card.photo != visitor.appearance)
            result.AddReason(InspectionReason.Photo, "证件照片与本人不符。");

        DateTime expiry;
        if (!DateTime.TryParseExact(card.validUntil, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out expiry))
            result.AddReason(InspectionReason.CardDate, "身份证有效期格式无效。");
        else if (expiry < currentDate || (!rules.expiryDateInclusive && expiry == currentDate))
            result.AddReason(InspectionReason.Expired, "身份证已过期。");

        if (card.stamp == null || string.IsNullOrWhiteSpace(card.stampId))
            result.AddReason(InspectionReason.MissingStamp, "身份证缺少核验印章。");
        else if (card.stampId != rules.validStampId || card.stamp != rules.validStamp)
            result.AddReason(InspectionReason.WrongStamp, "身份证核验印章无效。");

        if (rules.inspectEntryPermits)
            CheckPermit(visitor, card, rules, currentDate, result);
        else if (!string.IsNullOrEmpty(rules.localSettlement) && visitor.settlement != rules.localSettlement)
            result.AddReason(InspectionReason.NonLocal, "今天仅限本地居民通行。");
        result.documentsValid = result.reasons.Count == 0;
        return result;
    }

    private static void CheckPermit(VisitorData visitor, DocumentData card, DocumentRules rules,
        DateTime today, InspectionResult result)
    {
        DocumentData permit = visitor.entryPermit;
        if (permit == null)
        {
            if (visitor.settlement != rules.localSettlement) result.AddReason(InspectionReason.MissingPermit, "外地访客缺入境许可证。");
            return;
        }
        if (permit.documentType != DocumentType.EntryPermit) result.AddReason(InspectionReason.PermitType, "入境许可证类型不符。");
        if (permit.personName != card.personName) result.AddReason(InspectionReason.DifferentHolder, "两证持有人不一致。");
        if (permit.isAltered) result.AddReason(InspectionReason.Altered, "入境许可证有涂改。");
        if (permit.permittedDistrict != rules.checkpointDistrict) result.AddReason(InspectionReason.District, "准许城区与本站不符。");
        DateTime end;
        if (!DateTime.TryParseExact(permit.validUntil, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out end) || end < today || (!rules.expiryDateInclusive && end == today))
            result.AddReason(InspectionReason.PermitDate, "入境期限无效。");
        if (permit.stamp == null || permit.stamp != rules.permitStamp || permit.stampId != rules.permitStampId)
            result.AddReason(InspectionReason.PermitStamp, "审批公章无效。");
    }

    private static bool IsNumberValid(string number, DocumentRules rules)
    {
        if (string.IsNullOrEmpty(number) || string.IsNullOrEmpty(rules.numberPrefix) || rules.numberDigitCount < 1)
            return false;
        if (!number.StartsWith(rules.numberPrefix, StringComparison.Ordinal)
            || number.Length != rules.numberPrefix.Length + rules.numberDigitCount)
            return false;
        for (int i = rules.numberPrefix.Length; i < number.Length; i++)
        {
            if (number[i] < '0' || number[i] > '9') return false;
        }
        return true;
    }
}
