using System;
using System.Collections.Generic;
using System.Globalization;

// 只保存本次标准答案，不操作场景和按钮。
public class InspectionResult
{
    public bool documentsValid;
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
            result.reasons.Add("未提交身份证。");
            return result;
        }

        if (card.documentType != DocumentType.IdentityCard) result.reasons.Add("未提交正确类型的身份证。");
        if (string.IsNullOrWhiteSpace(card.personName) || card.personName != visitor.visitorName)
            result.reasons.Add("证件姓名与本人不符。");
        if (string.IsNullOrWhiteSpace(card.personNumber) || card.personNumber != visitor.personNumber)
            result.reasons.Add("证件人员编号与本人不符。");
        if (!IsNumberValid(card.personNumber, rules)) result.reasons.Add("人员编号格式无效。");
        if (string.IsNullOrWhiteSpace(card.settlement) || card.settlement != visitor.settlement)
            result.reasons.Add("证件聚居地与本人不符。");

        // 当前用同一张身份图片引用核对，后续有独立证件照时可改为照片身份 ID。
        if (card.photo == null || visitor.appearance == null || card.photo != visitor.appearance)
            result.reasons.Add("证件照片与本人不符。");

        DateTime expiry;
        if (!DateTime.TryParseExact(card.validUntil, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out expiry))
            result.reasons.Add("身份证有效期格式无效。");
        else if (expiry < currentDate || (!rules.expiryDateInclusive && expiry == currentDate))
            result.reasons.Add("身份证已过期。");

        if (card.stampId != rules.validStampId || card.stamp == null || card.stamp != rules.validStamp)
            result.reasons.Add("身份证核验印章无效。");

        if (rules.inspectEntryPermits)
            CheckPermit(visitor, card, rules, currentDate, result);
        result.documentsValid = result.reasons.Count == 0;
        return result;
    }

    private static void CheckPermit(VisitorData visitor, DocumentData card, DocumentRules rules,
        DateTime today, InspectionResult result)
    {
        DocumentData permit = visitor.entryPermit;
        if (permit == null)
        {
            if (visitor.settlement != rules.localSettlement) result.reasons.Add("外地访客缺入境许可证。");
            return;
        }
        if (permit.documentType != DocumentType.EntryPermit) result.reasons.Add("入境许可证类型不符。");
        if (permit.personName != card.personName) result.reasons.Add("两证持有人不一致。");
        if (permit.isAltered) result.reasons.Add("入境许可证有涂改。");
        if (permit.permittedDistrict != rules.checkpointDistrict) result.reasons.Add("准许城区与本站不符。");
        DateTime end;
        if (!DateTime.TryParseExact(permit.validUntil, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out end) || end < today || (!rules.expiryDateInclusive && end == today))
            result.reasons.Add("入境期限无效。");
        if (permit.stamp == null || permit.stamp != rules.permitStamp || permit.stampId != rules.permitStampId)
            result.reasons.Add("审批公章无效。");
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
