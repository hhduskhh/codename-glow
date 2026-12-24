using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using static PlayCheckTools;
using Object = UnityEngine.Object;

public static class StageTenProperties
{
    private const string Days = "Assets/Data/Workdays/";

    public static void Run()
    {
        StageNineProperties.Run();
        WorkdayData second = AssetDatabase.LoadAssetAtPath<WorkdayData>(ProjectPaths.DayTwo);
        WorkdayData last = CheckRosters(second);
        CheckCouple();
        CheckStoryResidence(second);
        CheckFields(last);
        CheckScanAndAudit(last);
        CheckBubbleWidths();
        Debug.Log("TEN PROPERTIES PASS");
    }

    // 两位访客分别可以放行、拒绝或上报，九种组合只有一种会在检查站死亡。
    private static void CheckCouple()
    {
        var fourth = AssetDatabase.LoadAssetAtPath<WorkdayData>(Days + "DayFour.asset");
        var male = AssetDatabase.LoadAssetAtPath<WorkdayData>(ProjectPaths.DayTwo).caseLibrary.storyVisits[3];
        var female = fourth.nextWorkday.caseLibrary.storyVisits[0];
        var decisions = new[] { InspectionDecision.Approve, InspectionDecision.Reject, InspectionDecision.Report };
        foreach (InspectionDecision first in decisions)
        {
            WorkdayProgress.NewGame();
            Require(!WorkdayProgress.HasMaleLoverEntered, "新游戏保留了云溪氓的进城记录");
            Require(!male.AttacksImmediately(first) && !male.AttacksAtHome(first), "云溪氓不应袭击");
            var record = new InspectionRecord { storyGroup = male.group, decision = first };
            WorkdayProgress.GoHome(fourth.rules.currentDate, new[] { record });
            WorkdayProgress.StartNextDay();
            foreach (InspectionDecision second in decisions)
            {
                bool shouldAttack = first == InspectionDecision.Approve && second == InspectionDecision.Reject;
                Require(female.AttacksImmediately(second) == shouldAttack && !female.AttacksAtHome(second),
                    "江浣娟的袭击条件错误 " + first + " / " + second);
            }
        }
        WorkdayProgress.NewGame();
        Debug.Log("COUPLE MATRIX PASS 9");
    }

    private static void CheckBubbleWidths()
    {
        foreach (int right in new[] { 22, 39 })
        for (int offset = -32; offset <= 32; offset++)
        {
            int max = 306 - 22 - right;
            int wanted = max + offset;
            float actual = DialogueBubble.FitTextWidth(wanted - 2, right);
            if (offset <= 28) Require(actual == wanted, "短句的最后一个字被挤到下一行");
            else Require(actual == max, "长句超出了原有对话宽度");
        }
        Debug.Log("TEN PROPERTY bubble width combinations=130");
    }

    private static WorkdayData CheckRosters(WorkdayData second)
    {
        WorkdayData first = AssetDatabase.LoadAssetAtPath<WorkdayData>(ProjectPaths.DayOne);
        WorkdayData day = first;
        WorkdayData last = null;
        int[] counts = { 3, 8, 7, 8, 7, 8 };
        var allIssues = new HashSet<InspectionReason>();
        int visitors = 0;
        for (int number = 1; number <= counts.Length; number++)
        {
            Require(day != null && day.rules.currentDate == "2745-06-0" + number, "工作日缺失或日期不连续");
            var rules = day.rules;
            Require(rules.inspectCargo == (number >= 3) && rules.inspectQuarantine == (number >= 4)
                && rules.inspectArms == (number >= 5), "新证件提前打开或没有打开");
            int north = 0;
            int west = 0;
            for (int seed = 0; seed < 128; seed++)
            using (var queue = new VisitorQueue(day, seed))
            {
                VisitorData[] roster = queue.Create(null);
                Require(roster.Length == counts[number - 1], "名单人数不对");
                var ids = new HashSet<string>();
                int validFreight = 0;
                int quarantineErrors = 0;
                foreach (VisitorData visitor in roster)
                {
                    visitors++;
                    bool local = visitor.settlement == rules.localSettlement;
                    if (number == 1) Require(local, "第一天出现外地人");
                    if (visitor.identityCard != null)
                        Require(visitor.identityCard.settlement == visitor.settlement, "身份证居住地与本人不一致");
                    if (local) Require(visitor.entryPermit == null, "本地居民多发了入境许可证");
                    else if (visitor.entryPermit == null)
                        Require(visitor.identityCard == null || (!string.IsNullOrEmpty(visitor.testDescription) && visitor.testDescription.Contains("MissingPermit")),
                            "普通外地证件漏发许可证");

                    if (!string.IsNullOrEmpty(visitor.storyGroup))
                    {
                        // 奶大蛙和秋巳来自北岸。
                        string home = rules.localSettlement;
                        if (visitor.storyGroup == "Frog" || visitor.storyGroup == "Faker_Relative" || visitor.storyGroup == "WM") home = day.caseLibrary.outsideSettlement;
                        Require(visitor.settlement == home, "已有剧情角色居住地变化 " + visitor.storyGroup);
                    }
                    else if (!local)
                    {
                        if (visitor.settlement == VisitorCaseLibrary.WestMine) west++;
                        else if (visitor.settlement == day.caseLibrary.outsideSettlement) north++;
                        else Require(false, "未知外地居住地");
                    }
                    Require(ids.Add(visitor.personNumber), "同日重复证件编号");
                    InspectionResult answer = InspectionEvaluator.Evaluate(visitor, rules);
                    if (visitor.storyGroup == "Couple_Male")
                        Require(answer.ExpectedDecision == InspectionDecision.Approve, "云溪氓是证件合规的正常人，应当放行");
                    Require(answer.shouldReport == visitor.isImpostor, "伪人处置受证件状态影响");
                    Require(answer.needsInfraredScan == (number >= 5 && visitor.itemVisibility == ItemVisibility.Hidden),
                        "夹层检查规则应用在错误的访客或日期");
                    if (visitor.luggageType != LuggageType.BulkCargo)
                        Require(visitor.cargoPermit == null && visitor.quarantineCertificate == null, "小件行李发了货运证");
                    if (number < 5) Require(visitor.armsPermit == null, "提前生成持械许可证");
                    if (!rules.inspectArms)
                        Require(visitor.itemVisibility == ItemVisibility.None && string.IsNullOrEmpty(visitor.controlledItem), "提前生成管制物品");
                    if (!rules.inspectCargo) Require(visitor.luggageType != LuggageType.BulkCargo, "提前生成货物");
                    if (!rules.inspectQuarantine) Require(visitor.quarantineCertificate == null, "提前生成检疫认证");
                    if (!visitor.isImpostor && visitor.luggageType == LuggageType.BulkCargo)
                    {
                        if (answer.documentsValid) validFreight++;
                        if (answer.firstReason >= InspectionReason.MissingQuarantine &&
                            answer.firstReason <= InspectionReason.QuarantineStamp) quarantineErrors++;
                    }
                    allIssues.Add(answer.firstReason);
                }
                if (number == 4 || number == 5)
                    Require(validFreight == (number == 4 ? 2 : 1) && quarantineErrors == 1, "缺少合规货运或独立检疫异常");
                if (number == 3)
                    Require(roster[1].storyGroup == "Tb" && roster[2].storyGroup == "Family_Mother" &&
                        roster[5].storyGroup == "Faker_Father" && roster[6].storyGroup == "Frog", "第三天剧情顺序改变");
                if (number == 5)
                    Require(roster[1].storyGroup == "Couple_Female" && roster[1].isImpostor, "江浣娟排班错误");
                if (number == 4)
                    Require(roster[1].storyGroup == "WM" && !roster[1].isImpostor &&
                            roster[2].storyGroup == "Family_Father" && roster[3].storyGroup == "Tc" &&
                            roster[4].storyGroup == "Faker_Relative" && roster[4].cargoPermit == null &&
                            roster[4].quarantineCertificate == null && roster[4].isImpostor &&
                            string.IsNullOrEmpty(roster[5].storyGroup) && string.IsNullOrEmpty(roster[6].storyGroup) &&
                            string.IsNullOrEmpty(roster[7].storyGroup), "第四天剧情顺序改变");
            }
            if (number >= 2) Require(north > 0 && west > 0, "普通外地访客未覆盖两个聚居地");
            Debug.Log("RESIDENCE day=" + number + " north=" + north + " west=" + west);
            last = day;
            day = number == 1 ? second : day.nextWorkday;
        }
        Require(day == null && last == AssetDatabase.LoadAssetAtPath<WorkdayData>(Days + "DaySix.asset"), "第六天未结束");
        foreach (InspectionReason issue in new[] { InspectionReason.MissingCargo, InspectionReason.CargoContents,
            InspectionReason.CargoQuantity, InspectionReason.CargoDate, InspectionReason.MissingQuarantine,
            InspectionReason.QuarantineNumber, InspectionReason.QuarantineDate, InspectionReason.QuarantineStamp,
            InspectionReason.QuarantineStatus, InspectionReason.QuarantineHolder, InspectionReason.MissingArms, InspectionReason.ArmsItem,
            InspectionReason.ArmsRestriction, InspectionReason.ArmsStamp })
            Require(allIssues.Contains(issue), "随机名单没有覆盖 " + issue);
        Debug.Log("TEN PROPERTY roster=768 visitors=" + visitors + " days=6");
        return last;
    }

    // 只在临时副本上切换居住地，不修改正式剧情资源。
    private static void CheckStoryResidence(WorkdayData second)
    {
        WorkdayData day = Object.Instantiate(second);
        day.caseLibrary = Object.Instantiate(second.caseLibrary);
        try
        {
            StoryVisit story = day.caseLibrary.storyVisits[0];
            story.fromOutside = true;
            bool gotNorth = false;
            bool gotWest = false;
            for (int seed = 0; seed < 34; seed++)
            {
                story.outsideResidence = OutsideResidence.Random;
                if (seed == 0) story.outsideResidence = OutsideResidence.NorthBank;
                if (seed == 1) story.outsideResidence = OutsideResidence.WestMine;
                using (var queue = new VisitorQueue(day, seed))
                {
                    foreach (VisitorData visitor in queue.Create(null))
                    {
                        if (visitor.storyVisit != story) continue;
                        bool west = visitor.settlement == VisitorCaseLibrary.WestMine;
                        bool north = visitor.settlement == day.caseLibrary.outsideSettlement;
                        if (seed == 0) Require(north, "指定北岸失败");
                        else if (seed == 1) Require(west, "指定西水失败");
                        else
                        {
                            gotNorth |= north;
                            gotWest |= west;
                        }
                        Require(visitor.entryPermit != null && visitor.entryPermit.personName == visitor.visitorName &&
                            visitor.entryPermit.permittedDistrict == day.rules.checkpointDistrict, "剧情外地双证不匹配");
                    }
                }
            }
            Require(gotNorth && gotWest, "随机剧情居住地未覆盖两个聚居地");
        }
        finally
        {
            Object.DestroyImmediate(day.caseLibrary);
            Object.DestroyImmediate(day);
        }
    }

    private static void CheckFields(WorkdayData last)
    {
        int checkedVisitors = 0;
        for (int seed = 0; seed < 128; seed++)
        using (var queue = new VisitorQueue(last, seed))
        {
            foreach (VisitorData visitor in queue.Create(null))
            {
                if (visitor.isImpostor || visitor.cargoPermit == null) continue;
                checkedVisitors++;
                DocumentData cargo = visitor.cargoPermit;
                DocumentData quarantine = visitor.quarantineCertificate;
                string expiry = cargo.validUntil;
                string number = quarantine.cargoPermitNumber;
                string holder = cargo.personName;
                Require(InspectionEvaluator.Evaluate(visitor, last.rules).documentsValid, "合规货运被拦下");
                int offset = seed % 21 - 10;
                cargo.validUntil = DateTime.ParseExact(last.rules.currentDate, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture).AddDays(offset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                Require(InspectionEvaluator.Evaluate(visitor, last.rules).documentsValid == (offset >= 0),
                    "运货证到期日边界错误");
                cargo.validUntil = expiry;
                quarantine.validUntil = DateTime.ParseExact(last.rules.currentDate, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture).AddDays(offset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                Require(InspectionEvaluator.Evaluate(visitor, last.rules).documentsValid == (offset >= 0),
                    "检疫认证到期日边界错误");
                quarantine.validUntil = expiry;
                cargo.personName = "其他人" + seed;
                quarantine.cargoPermitNumber = "HY-X" + seed;
                quarantine.stamp = null;
                InspectionResult result = InspectionEvaluator.Evaluate(visitor, last.rules);
                Require(result.firstReason == InspectionReason.CargoHolder && result.reasons.Count == 3,
                    "多证拒绝依据遗漏或顺序不对");
                cargo.personName = holder;
                quarantine.cargoPermitNumber = number;
                quarantine.stamp = last.rules.permitStamp;
            }
        }
        Debug.Log("TEN PROPERTY freight field changes=" + checkedVisitors + " offsets=-10..10");
    }

    private static void CheckScanAndAudit(WorkdayData last)
    {
        var host = new GameObject("阶段十临时计分");
        var tracker = host.AddComponent<ScoreTracker>();
        var visitor = ScriptableObject.CreateInstance<VisitorData>();
        visitor.visitorId = "single";
        try
        {
            int combinations = 0;
            foreach (bool needsScan in new[] { false, true })
            foreach (bool scanned in new[] { false, true })
            foreach (bool valid in new[] { false, true })
            foreach (InspectionDecision decision in Enum.GetValues(typeof(InspectionDecision)))
            for (int repeats = 1; repeats <= 12; repeats++)
            {
                combinations++;
                tracker.ClearRecords();
                var answer = new InspectionResult { needsInfraredScan = needsScan, documentsValid = valid };
                for (int i = 0; i < repeats; i++)
                    tracker.RecordDecision("six", visitor, decision, answer, scanned);
                Require(tracker.Records.Count == 1, "连点后同一访客重复入账");
                InspectionRecord row = tracker.Records[0];
                bool missed = needsScan && !scanned && decision == InspectionDecision.Approve;
                Require(row.missedInfrared == missed && row.isCorrect == (answer.ExpectedDecision == decision && !missed),
                    "漏扫处置判定错误");
                if (missed) Require(row.scoreChange == -1 && row.reasons.Contains("夹层"), "漏扫没扣分或未说明");
                var rows = new[] { row, new InspectionRecord { isCorrect = true, scoreChange = 1 } };
                float roll = (repeats - 1) / 11f;
                int index = repeats % 2;
                InspectionRecord drawn = last.DrawAudit(rows, roll, index);
                if (roll < last.finalAuditChance) Require(drawn == rows[index], "抽查未用已办记录");
                else Require(drawn == null, "未抽中却触发问责");
                Require(last.DrawAudit(Array.Empty<InspectionRecord>(), roll, 0) == null, "空班触发抽查");
                int before = new WorkdaySummary(rows).TotalScore;
                for (int i = 0; i < repeats; i++)
                {
                    if (drawn != null) drawn.ApplyAuditPenalty(last.finalAuditPenalty);
                    WorkdaySummary preview = new WorkdaySummary(rows, 9);
                    int penalty = drawn != null && !drawn.isCorrect ? last.finalAuditPenalty : 0;
                    Require(preview.TotalScore == before - penalty && preview.AuditPenalty == penalty &&
                        preview.Balance >= 9, "抽查重复扣分或倒扣既有余额");
                }
            }
            Debug.Log("TEN PROPERTY scan/audit/settlement combinations=" + combinations);
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(visitor);
        }
    }
}
