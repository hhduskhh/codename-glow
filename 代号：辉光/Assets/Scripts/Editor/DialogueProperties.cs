using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// 枚举有限输入域，并用固定种子生成证件。用副本测试，避免写入项目访客预设。
public static class DialogueProperties
{
    public static void Run()
    {
        DialogueDatabase db = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(
            "Assets/StageThree/Dialogue/CheckpointDialogue.asset");
        WorkdayData first = AssetDatabase.LoadAssetAtPath<WorkdayData>("Assets/StageThree/Data/CheckpointWorkday.asset");
        WorkdayData second = AssetDatabase.LoadAssetAtPath<WorkdayData>("Assets/StageFour/DayTwo.asset");
        DateTime firstDate = DateTime.ParseExact(first.rules.currentDate, "yyyy-MM-dd", null);
        DateTime secondDate = DateTime.ParseExact(second.rules.currentDate, "yyyy-MM-dd", null);
        Check(secondDate == firstDate.AddDays(1), "相邻工作日日期没有递增");
        CheckDateBoundary(first);
        CheckDateBoundary(second);
        CheckReasonText();
        CheckDialogue(db);
        CheckRules(first, second);
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception("属性不成立 " + message);
    }

    private static void CheckDateBoundary(WorkdayData day)
    {
        VisitorData visitor = Object.Instantiate(day.visitors[0]);
        DocumentData card = Object.Instantiate(visitor.identityCard);
        visitor.identityCard = card;
        DateTime date = DateTime.ParseExact(day.rules.currentDate, "yyyy-MM-dd", null);
        try
        {
            for (int delta = -30; delta <= 30; delta++)
            {
                card.validUntil = date.AddDays(delta).ToString("yyyy-MM-dd");
                InspectionResult result = InspectionEvaluator.Evaluate(visitor, day.rules);
                Check(result.documentsValid == (delta >= 0), day.workdayId + " 有效期边界错误 " + delta);
            }
            Debug.Log("GLOW PROPERTY PASS expiry offsets=-30..30 date=" + day.rules.currentDate);
        }
        finally
        {
            Object.DestroyImmediate(card);
            Object.DestroyImmediate(visitor);
        }
    }

    private static void CheckReasonText()
    {
        for (int count = 0; count <= 10; count++)
        {
            foreach (bool report in new bool[] { false, true })
            {
                InspectionResult result = new InspectionResult();
                result.shouldReport = report;
                for (int i = 0; i < count; i++)
                {
                    string text = "问题" + i;
                    if (i % 2 == 0) text += "。";
                    result.reasons.Add(text);
                }
                string summary = ScoreTracker.FormatReasons(result);
                Check(summary.EndsWith("。") && summary.IndexOf('。') == summary.Length - 1, "结算句号重复");
                Check(summary.Contains("异常") == report, "结算的上报原因丢失");
                Check(summary.Split('；').Length == Math.Max(count, 1) + Convert.ToInt32(report), "原因分隔有误");
            }
        }
        Debug.Log("GLOW PROPERTY PASS settlement reasons=0..10 report=true/false");
    }

    private static void CheckDialogue(DialogueDatabase db)
    {
        foreach (bool hasDocuments in new[] { true, false })
        {
            DialogueLine request = db.FindLines("P")[0];
            Check(request.isBranch && !request.isPause, "递证分支交给了玩家");
            DialogueLine[] opening = db.SelectDocumentReply(request.nextGroup, hasDocuments);
            Check(opening.Length == 1 && opening[0].isPause, "递证后未等待核验");
            Check((opening[0].occasion == DialogueOccasion.WithDocuments) == hasDocuments, "有证无证混播");
            DialogueLine[] missing = db.SelectLines("PJF", hasDocuments, InspectionReason.MissingCard, 0);
            string expected = "没有证件，不能通行";
            if (hasDocuments) expected = "你的证件材料不全";
            Check(missing[1].text == expected, "无证和材料不全混播");
        }
        DialogueLine[] approval = db.SelectLines("PJT", true, InspectionReason.None, 0);
        Check(approval.Length == 2 && approval[0].type == "player" && approval[1].nextGroup == "END",
            "放行后没有完整回应");
        for (int i = 0; i <= 1000; i++)
        {
            float roll = i / 1000f;
            foreach (InspectionReason reason in Enum.GetValues(typeof(InspectionReason)))
            {
                DialogueLine[] reply = db.SelectLines("PJF", true, reason, roll);
                Check(reply[0].sequence == 1 && reply[reply.Length - 1].nextGroup == "END", "拒绝没有正常结束");
                if (reason == InspectionReason.None)
                {
                    Check(reply.Length == 3 && reply[1].occasion == DialogueOccasion.WrongRejection &&
                        reply[2].occasion == DialogueOccasion.WrongRejection, "误拒时编造错误或求情");
                    continue;
                }
                Check(reply[1].reason == (int)reason && reply[2].occasion == DialogueOccasion.Reaction,
                    "拒绝原因串线 " + reason);
                if (roll < 0.5f) Check(reply.Length == 3, "直接离场后仍有台词");
                else Check(reply.Length == 4 && reply[3].sequence == 4, "求情没有答复 " + roll);
            }
        }
        Debug.Log("GLOW PROPERTY PASS rolls=1001 reasons=22 missing/partial/wrong-rejection/plea/approval");
    }

    private static void CheckRules(WorkdayData first, WorkdayData second)
    {
        var random = new System.Random(501);
        VisitorData visitor = Object.Instantiate(first.visitors[0]);
        DocumentData card = Object.Instantiate(visitor.identityCard);
        DocumentData permit = Object.Instantiate(second.visitors[1].entryPermit);
        visitor.identityCard = card;
        try
        {
            for (int i = 0; i < 256; i++)
            {
                bool local = i % 2 == 0;
                bool hasPermit = i % 4 >= 2;
                visitor.isImpostor = i % 8 >= 4;
                visitor.settlement = first.rules.localSettlement;
                if (!local) visitor.settlement = "外地" + random.Next();
                card.settlement = visitor.settlement;
                card.personNumber = visitor.personNumber = "HG-" + random.Next(10000).ToString("D4");
                visitor.entryPermit = null;
                permit.personName = visitor.visitorName;
                if (hasPermit) visitor.entryPermit = permit;
                InspectionResult one = InspectionEvaluator.Evaluate(visitor, first.rules);
                InspectionResult two = InspectionEvaluator.Evaluate(visitor, second.rules);
                Check(one.documentsValid == local && !one.shouldReport, "第一天仅放本地居民 " + i);
                Check(two.documentsValid == (local || hasPermit), "第二天双证规则 " + i);
                Check(two.shouldReport == visitor.isImpostor, "上报与证件状态耦合 " + i);
                if (!local) Check(one.firstReason == InspectionReason.NonLocal, "外地人解释错误");
                if (!local && !hasPermit) Check(two.firstReason == InspectionReason.MissingPermit, "缺许可证解释错误");

                // 缺失、格式错误与不一致应区别处理，即使同时有第二个问题。
                string number = card.personNumber;
                card.personNumber = new string(' ', i % 5);
                card.validUntil = "2000-01-01";
                InspectionResult invalid = InspectionEvaluator.Evaluate(visitor, first.rules);
                Check(invalid.firstReason == InspectionReason.MissingNumber && invalid.reasons.Count >= 2, "首因或台账丢失");
                card.personNumber = number;
                card.validUntil = first.visitors[0].identityCard.validUntil;
                visitor.identityCard = null;
                Check(InspectionEvaluator.Evaluate(visitor, second.rules).firstReason == InspectionReason.MissingCard,
                    "其他材料不能替代身份证");
                visitor.identityCard = card;
            }
            Debug.Log("GLOW PROPERTY PASS generated=256 seed=501 local/permit/impostor/multiple-errors/missing-card");
        }
        finally
        {
            Object.DestroyImmediate(visitor);
            Object.DestroyImmediate(card);
            Object.DestroyImmediate(permit);
        }
    }
}
