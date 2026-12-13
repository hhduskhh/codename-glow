using System;
using System.Globalization;
using UnityEngine;

public static class VisitorDocuments
{
    // 每份证件都是本次工作日的副本。先按规则填对，再只改变抽中的一项。
    public static void Issue(VisitorData visitor, VisitorCaseLibrary library, DocumentRules rules,
        InspectionReason issue, System.Random random)
    {
        DateTime today = DateTime.ParseExact(rules.currentDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        visitor.identityCard = null;
        visitor.entryPermit = null;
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

        string expired = today.AddDays(-random.Next(1, 61)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        switch (issue)
        {
            case InspectionReason.None:
            case InspectionReason.MissingPermit:
                break;
            case InspectionReason.Expired:
                card.validUntil = expired;
                break;
            case InspectionReason.Photo:
                card.photo = library.wrongPhoto;
                if (card.photo == visitor.appearance) card.photo = library.appearances[0].appearance;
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
            default:
                throw new ArgumentException("案例库中尚未支持的证件问题 " + issue);
        }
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
