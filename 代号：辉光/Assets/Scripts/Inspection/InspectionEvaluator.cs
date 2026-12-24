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
    PermitStamp = 18, CardType = 19, CardDate = 20, PermitType = 21,
    MissingCargo = 22, CargoHolder, CargoContents, CargoQuantity, CargoDate, CargoStamp,
    MissingQuarantine, QuarantineHolder, QuarantineNumber, QuarantineStatus, QuarantineDate, QuarantineStamp,
    MissingArms, ArmsHolder, ArmsItem, ArmsRestriction, ArmsStamp, SpecialPermitType, ForgedFreightSet,
    InkObscured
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
    public string reportReason = "红外下可见身体异常";
    public bool needsInfraredScan;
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
        // 包裹余温只在红外检查时提示，结算保留缺证原因。
        if (visitor.storyVisit?.hidesHeatSignature == true)
            result.reportReason = string.Empty;
        result.needsInfraredScan = rules.inspectArms && visitor.itemVisibility == ItemVisibility.Hidden;
        DocumentData card = visitor.identityCard;
        if (card == null)
        {
            result.AddReason(InspectionReason.MissingCard, "未提交身份证。");
            // 过去的固定案例遇到无身份证时只记这一项。新增证件仍逐项检查。
            CheckSpecialPermits(visitor, rules, currentDate, result);
            return result;
        }

        CheckIdentity(visitor, card, rules, currentDate, result);
        if (rules.inspectEntryPermits)
            CheckPermit(visitor, card, rules, currentDate, result);
        else if (!string.IsNullOrEmpty(rules.localSettlement) && visitor.settlement != rules.localSettlement)
            result.AddReason(InspectionReason.NonLocal, "今天仅限本地居民通行。");
        CheckSpecialPermits(visitor, rules, currentDate, result);
        result.documentsValid = result.reasons.Count == 0;
        return result;
    }

    private static void CheckIdentity(VisitorData visitor, DocumentData card, DocumentRules rules,
        DateTime currentDate, InspectionResult result)
    {
        if (card.documentType != DocumentType.IdentityCard) result.AddReason(InspectionReason.CardType, "未提交正确类型的身份证。");
        if (card.inkObscured) result.AddReason(InspectionReason.InkObscured, "身份证文字被墨迹覆盖，无法核验。");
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

    }

    private static void CheckSpecialPermits(VisitorData visitor, DocumentRules rules, DateTime today,
        InspectionResult result)
    {
        if (visitor.luggageType == LuggageType.BulkCargo)
        {
            if (rules.inspectCargo) CheckCargo(visitor, rules, today, result);
            if (rules.inspectQuarantine) CheckQuarantine(visitor, rules, today, result);
        }
        if (rules.inspectArms && visitor.itemVisibility != ItemVisibility.None)
            CheckArms(visitor, rules, result);
    }

    private static void CheckCargo(VisitorData visitor, DocumentRules rules, DateTime today, InspectionResult result)
    {
        DocumentData cargo = visitor.cargoPermit;
        if (cargo == null)
        {
            result.AddReason(InspectionReason.MissingCargo, "大宗货物缺运货许可证。");
            return;
        }

        if (!CheckType(cargo, DocumentType.CargoPermit, "运货许可证", result)) return;
        if (!MatchesHolder(cargo, visitor))
            result.AddReason(InspectionReason.CargoHolder, "运货许可证持有人与身份证不符。");
        if (cargo.cargoName != visitor.cargoName)
            result.AddReason(InspectionReason.CargoContents, "运货许可证货物与实物不符。");
        if (cargo.cargoQuantity != visitor.cargoQuantity)
            result.AddReason(InspectionReason.CargoQuantity, "运货许可证数量与实物不符。");
        if (!IsInDate(cargo, rules, today))
            result.AddReason(InspectionReason.CargoDate, "运货许可证通行时限无效。");
        if (!HasSeal(cargo, rules))
            result.AddReason(InspectionReason.CargoStamp, "运货许可证审批章无效。");
    }

    private static void CheckQuarantine(VisitorData visitor, DocumentRules rules, DateTime today, InspectionResult result)
    {
        DocumentData certificate = visitor.quarantineCertificate;
        if (certificate == null)
        {
            result.AddReason(InspectionReason.MissingQuarantine, "大宗货物缺检疫认证。");
            return;
        }

        if (!CheckType(certificate, DocumentType.QuarantineCertificate, "检疫认证", result)) return;
        if (!MatchesHolder(certificate, visitor))
            result.AddReason(InspectionReason.QuarantineHolder, "检疫认证持有人与身份证不符。");
        // 没有运货证时已经记录缺证，只有拿得到两份材料时才判号码不一致。
        if (visitor.cargoPermit != null && (string.IsNullOrWhiteSpace(certificate.cargoPermitNumber) ||
            certificate.cargoPermitNumber != visitor.cargoPermit.cargoPermitNumber))
            result.AddReason(InspectionReason.QuarantineNumber, "检疫认证与运货许可证编号不符。");
        if (certificate.quarantineStatus != DocumentRules.PassedQuarantine)
            result.AddReason(InspectionReason.QuarantineStatus, "货物检疫结果不合格。");
        if (!IsInDate(certificate, rules, today))
            result.AddReason(InspectionReason.QuarantineDate, "检疫认证有效期无效。");
        if (!HasSeal(certificate, rules))
            result.AddReason(InspectionReason.QuarantineStamp, "检疫认证公章无效。");
    }

    private static void CheckArms(VisitorData visitor, DocumentRules rules, InspectionResult result)
    {
        DocumentData arms = visitor.armsPermit;
        if (arms == null)
        {
            result.AddReason(InspectionReason.MissingArms, "携带管制物品但未提交持械许可证。");
            return;
        }

        if (!CheckType(arms, DocumentType.ArmsPermit, "持械许可证", result)) return;
        if (!MatchesHolder(arms, visitor))
            result.AddReason(InspectionReason.ArmsHolder, "持械许可证持有人与身份证不符。");
        if (arms.controlledItem != visitor.controlledItem)
            result.AddReason(InspectionReason.ArmsItem, "持械许可证器械类型与实物不符。");
        if (arms.useRestriction != DocumentRules.TransitOnly)
            result.AddReason(InspectionReason.ArmsRestriction, "持械许可证使用限制无效。");
        if (!HasSeal(arms, rules))
            result.AddReason(InspectionReason.ArmsStamp, "持械许可证审批章无效。");
    }

    private static bool CheckType(DocumentData document, DocumentType type, string title, InspectionResult result)
    {
        if (document.documentType == type) return true;
        result.AddReason(InspectionReason.SpecialPermitType, title + "类型不符。");
        return false;
    }

    private static bool MatchesHolder(DocumentData document, VisitorData visitor)
    {
        if (visitor.identityCard != null) return document.personName == visitor.identityCard.personName;
        return document.personName == visitor.visitorName;
    }

    private static bool IsInDate(DocumentData document, DocumentRules rules, DateTime today)
    {
        if (!DateTime.TryParseExact(document.validUntil, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out DateTime end)) return false;
        return end > today || (rules.expiryDateInclusive && end == today);
    }

    private static bool HasSeal(DocumentData document, DocumentRules rules)
    {
        return document.stamp != null && document.stamp == rules.permitStamp &&
            document.stampId == rules.SealIdFor(document.documentType);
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
