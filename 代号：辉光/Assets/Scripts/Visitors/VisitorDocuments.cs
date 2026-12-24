using System;
using System.Globalization;
using UnityEngine;

public static class VisitorDocuments
{
    // 保留合规、缺证案例。追加的问题只改身份证上能通过日期、范本或本人核实的内容。
    public static bool CanCombine(InspectionReason issue, InspectionReason extra)
    {
        // 新条例的教学案例保留专项证件作为首个问题，不能总被额外的身份证问题抢先。
        // 同一批货物可以同时缺少运货证和检疫证。
        if (issue == InspectionReason.MissingCargo && extra == InspectionReason.MissingQuarantine) return true;
        if (issue == InspectionReason.None || issue == InspectionReason.MissingCard ||
            issue == InspectionReason.MissingPermit || issue >= InspectionReason.MissingCargo ||
            issue == extra) return false;

        switch (extra)
        {
            case InspectionReason.Expired:
            case InspectionReason.WrongNumber:
            case InspectionReason.Photo:
            case InspectionReason.CargoStamp:
                return true;
            case InspectionReason.MissingStamp:
            case InspectionReason.WrongStamp:
                // 同一枚章不能既缺失又是假章。
                return issue != InspectionReason.MissingStamp && issue != InspectionReason.WrongStamp;
            default:
                return false;
        }
    }

    // 证件只生成一次，在同一份资料上依次修改两个不同的字段。
    public static void Issue(VisitorData visitor, VisitorCaseLibrary library, DocumentRules rules,
        InspectionReason issue, System.Random random, InspectionReason extra = InspectionReason.None)
    {
        if (extra != InspectionReason.None && !CanCombine(issue, extra))
            throw new ArgumentException("无法同时展示这两种证件错误 " + issue + " " + extra);
        DateTime today = DateTime.ParseExact(rules.currentDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        visitor.identityCard = null;
        visitor.entryPermit = null;
        visitor.cargoPermit = null;
        visitor.quarantineCertificate = null;
        visitor.armsPermit = null;
        if (issue == InspectionReason.MissingCard) return;

        DocumentData card = NewDocument(visitor, today.AddDays(random.Next(1, 731)));
        visitor.identityCard = card;
        card.stampId = rules.validStampId;
        card.stamp = rules.validStamp;
        if (rules.inspectEntryPermits && visitor.settlement != rules.localSettlement &&
            issue != InspectionReason.MissingPermit)
        {
            DocumentData permit = NewDocument(visitor, today.AddDays(random.Next(1, 61)));
            visitor.entryPermit = permit;
            permit.documentType = DocumentType.EntryPermit;
            permit.permittedDistrict = rules.checkpointDistrict;
            permit.stampId = rules.permitStampId;
            permit.stamp = rules.permitStamp;
        }
        IssueSpecialPermits(visitor, rules, issue, extra, today.AddDays(20));

        string expired = today.AddDays(-random.Next(1, 61)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ApplyIssue(visitor, library, issue, expired);
        if (extra != InspectionReason.None) ApplyIssue(visitor, library, extra, expired);
    }

    private static void IssueSpecialPermits(VisitorData visitor, DocumentRules rules,
        InspectionReason issue, InspectionReason extra, DateTime expiry)
    {
        string cargoNumber = "HY-" + visitor.personNumber.Substring(rules.numberPrefix.Length);
        if (visitor.luggageType == LuggageType.BulkCargo)
        {
            if (rules.inspectCargo && issue != InspectionReason.MissingCargo)
            {
                DocumentData cargo = NewPermit(visitor, rules, DocumentType.CargoPermit, expiry);
                cargo.cargoPermitNumber = cargoNumber;
                cargo.cargoName = visitor.cargoName;
                cargo.cargoQuantity = visitor.cargoQuantity;
                visitor.cargoPermit = cargo;
            }
            if (rules.inspectQuarantine && issue != InspectionReason.MissingQuarantine && extra != InspectionReason.MissingQuarantine)
            {
                DocumentData certificate = NewPermit(visitor, rules, DocumentType.QuarantineCertificate, expiry);
                certificate.cargoPermitNumber = cargoNumber;
                certificate.quarantineStatus = DocumentRules.PassedQuarantine;
                visitor.quarantineCertificate = certificate;
            }
        }
        if (rules.inspectArms && visitor.itemVisibility != ItemVisibility.None && issue != InspectionReason.MissingArms)
        {
            DocumentData permit = NewPermit(visitor, rules, DocumentType.ArmsPermit, expiry);
            permit.controlledItem = visitor.controlledItem;
            permit.useRestriction = DocumentRules.TransitOnly;
            visitor.armsPermit = permit;
        }
    }

    private static DocumentData NewPermit(VisitorData visitor, DocumentRules rules, DocumentType type, DateTime expiry)
    {
        DocumentData document = NewDocument(visitor, expiry);
        document.documentType = type;
        document.stampId = rules.SealIdFor(type);
        document.stamp = rules.permitStamp;
        return document;
    }

    private static void ApplyIssue(VisitorData visitor, VisitorCaseLibrary library,
        InspectionReason issue, string expired)
    {
        DocumentData card = visitor.identityCard;
        switch (issue)
        {
            case InspectionReason.None:
            case InspectionReason.MissingPermit:
            case InspectionReason.MissingCargo:
            case InspectionReason.MissingQuarantine:
            case InspectionReason.MissingArms:
                break;
            case InspectionReason.InkObscured:
                card.inkObscured = true;
                break;
            case InspectionReason.Expired:
                card.validUntil = expired;
                break;
            case InspectionReason.Photo:
                card.photo = FindWrongPhoto(visitor, library);
                break;
            case InspectionReason.MissingStamp:
                card.stampId = "";
                card.stamp = null;
                break;
            case InspectionReason.WrongStamp:
                card.stampId = "HG-000";
                card.stamp = library.wrongStamp;
                break;
            case InspectionReason.WrongNumber:
                // 让玩家可以直接对照范本看出编号缺一位。
                card.personNumber = visitor.personNumber.Substring(0, visitor.personNumber.Length - 1);
                break;
            case InspectionReason.DifferentHolder:
                visitor.entryPermit.personName = library.temporaryNames[0];
                if (visitor.entryPermit.personName == visitor.visitorName)
                    visitor.entryPermit.personName = library.temporaryNames[1];
                break;
            case InspectionReason.Altered:
                visitor.entryPermit.isAltered = true;
                break;
            case InspectionReason.PermitDate:
                visitor.entryPermit.validUntil = expired;
                break;
            case InspectionReason.PermitStamp:
                visitor.entryPermit.stamp = null;
                visitor.entryPermit.stampId = "";
                break;
            case InspectionReason.CargoContents:
                visitor.cargoPermit.cargoName = "工具零件";
                break;
            case InspectionReason.CargoQuantity:
                visitor.cargoPermit.cargoQuantity++;
                break;
            case InspectionReason.CargoDate:
                visitor.cargoPermit.validUntil = expired;
                break;
            case InspectionReason.CargoStamp:
                visitor.cargoPermit.stamp = null;
                visitor.cargoPermit.stampId = "";
                break;
            case InspectionReason.QuarantineHolder:
                visitor.quarantineCertificate.personName = library.temporaryNames[0];
                if (visitor.quarantineCertificate.personName == visitor.visitorName)
                    visitor.quarantineCertificate.personName = library.temporaryNames[1];
                break;
            case InspectionReason.QuarantineNumber:
                visitor.quarantineCertificate.cargoPermitNumber = "HY-0000";
                break;
            case InspectionReason.QuarantineDate:
                visitor.quarantineCertificate.validUntil = expired;
                break;
            case InspectionReason.QuarantineStamp:
                visitor.quarantineCertificate.stamp = null;
                visitor.quarantineCertificate.stampId = "";
                break;
            case InspectionReason.QuarantineStatus:
                visitor.quarantineCertificate.quarantineStatus = "不合格";
                break;
            case InspectionReason.ArmsItem:
                visitor.armsPermit.controlledItem = "管制弩具";
                break;
            case InspectionReason.ArmsRestriction:
                visitor.armsPermit.useRestriction = "允许现场使用";
                break;
            case InspectionReason.ArmsStamp:
                visitor.armsPermit.stamp = library.wrongStamp;
                visitor.armsPermit.stampId = "旧审批章";
                break;
            case InspectionReason.ForgedFreightSet:
                visitor.cargoPermit.stamp = library.wrongStamp;
                visitor.quarantineCertificate.stamp = library.wrongStamp;
                break;
            default:
                throw new ArgumentException("案例库中尚未支持的证件问题 " + issue);
        }
    }

    // 当天指定的错照也可能属于当前访客。改用另一人的证件照，避免生成看不出错误的案例。
    private static Sprite FindWrongPhoto(VisitorData visitor, VisitorCaseLibrary library)
    {
        if (library.wrongPhoto != null && library.wrongPhoto != visitor.appearance)
            return library.wrongPhoto;

        foreach (VisitorData other in library.appearances)
        {
            if (other == null || other.appearance == null) continue;
            if (other.appearance != visitor.appearance) return other.appearance;
        }

        throw new InvalidOperationException("错照案例缺少其他人的证件照，请检查案例库 " + library.name);
    }

    private static DocumentData NewDocument(VisitorData visitor, DateTime expiry)
    {
        DocumentData data = ScriptableObject.CreateInstance<DocumentData>();
        data.personName = visitor.visitorName;
        data.personNumber = visitor.personNumber;
        data.photo = visitor.appearance;
        data.settlement = visitor.settlement;
        data.validUntil = expiry.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return data;
    }
}
