using static PlayCheckTools;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class StageSixProperties
{
    // 阶段六、八记录的是当时的两班案例。用运行时副本复查，正式排班可以继续更新。
    internal static WorkdayData CreateFixture(WorkdayData original, bool first)
    {
        WorkdayData day = UnityEngine.Object.Instantiate(original);
        day.caseLibrary = UnityEngine.Object.Instantiate(original.caseLibrary);
        day.nextWorkday = null;
        const string looks = "Assets/Data/Visitors/Looks/";
        day.caseLibrary.appearances = new[]
        {
            AssetDatabase.LoadAssetAtPath<VisitorData>(looks + "RegularLook1.asset"),
            AssetDatabase.LoadAssetAtPath<VisitorData>(looks + "RegularLook2.asset"),
            AssetDatabase.LoadAssetAtPath<VisitorData>(looks + "BriefcaseLook.asset")
        };
        if (first)
        {
            day.caseLibrary.tripletAppearance = day.visitors[1];
            day.caseLibrary.tripletNames = new[] { "子晤日", "子映月", "子晓星" };
        }
        else
        {
            StoryVisit daughter = day.caseLibrary.storyVisits[0];
            var thirdDay = AssetDatabase.LoadAssetAtPath<WorkdayData>("Assets/Data/Workdays/DayThree.asset");
            StoryVisit frog = System.Array.Find(thirdDay.caseLibrary.storyVisits, visit => visit.group == "Frog");
            day.caseLibrary.storyVisits = new[]
            {
                daughter,
                new StoryVisit
                {
                    group = frog.group,
                    displayName = frog.displayName,
                    appearance = frog.appearance,
                    issue = frog.issue,
                    isImpostor = frog.isImpostor,
                    offeringPortrait = frog.offeringPortrait
                }
            };
            daughter.keepRankAtClosing = false;
        }
        return day;
    }

    public static void Run()
    {
        CheckDay(ProjectPaths.DayOne, true);
        CheckDay(ProjectPaths.DayTwo, false);
    }

    private static void CheckDay(string path, bool first)
    {
        WorkdayData day = CreateFixture(AssetDatabase.LoadAssetAtPath<WorkdayData>(path), first);
        try
        {
            CheckCases(day, first);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(day.caseLibrary);
            UnityEngine.Object.DestroyImmediate(day);
        }
    }

    private static void CheckCases(WorkdayData day, bool first)
    {
        if (first)
        {
            var photo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/PonytailGirlIdentityPhoto.png");
            Require(photo && day.visitors[0].appearance == photo && day.visitors[0].identityCard.photo == photo &&
                day.visitors[2].appearance == photo, "单马尾仍使用立绘裁片");
        }
        string previous = "";
        HashSet<string> orders = new HashSet<string>();
        HashSet<InspectionReason> issues = new HashSet<InspectionReason>();
        HashSet<string> pairs = new HashSet<string>();
        HashSet<string> people = new HashSet<string>();
        bool sawTwoDocuments = false;
        string original = EditorJsonUtility.ToJson(day.caseLibrary);
        string[] groups = { "Ta", "Tb", "Tc" };
        for (int seed = 0; seed < 128; seed++)
        {
            using (VisitorQueue batch = new VisitorQueue(day, seed))
            {
                VisitorData[] visitors = batch.Create(previous);
                Require(visitors.Length == 6, "每天六人");
                HashSet<string> ids = new HashSet<string>();
                HashSet<string> numbers = new HashSet<string>();
                HashSet<string> names = new HashSet<string>();
                string order = "";
                List<Sprite> faces = new List<Sprite>();
                int multiple = 0;
                int reports = 0;
                int approvals = 0;
                foreach (VisitorData v in visitors)
                {
                    Require(ids.Add(v.visitorId) && numbers.Add(v.personNumber) && names.Add(v.visitorName), "重复身份");
                    Require(v.frontPortrait && v.backPlaceholder && v.appearance && v.appearance != v.frontPortrait, "缺少独立证件照");
                    InspectionResult result = InspectionEvaluator.Evaluate(v, day.rules);
                    if (result.shouldReport) reports++;
                    if (result.ExpectedDecision == InspectionDecision.Approve) approvals++;
                    if (first) Require(!v.isImpostor && !v.entryPermit, "第一天提前出现第二天内容");
                    if (first && ids.Count <= 3)
                    {
                        Require(v.storyGroup == groups[ids.Count - 1] && v.frontPortrait == visitors[0].frontPortrait,
                            "三胞胎顺序或形象错误");
                        Require(result.documentsValid && !result.shouldReport && v.identityCard.personName == v.visitorName,
                            "三胞胎证件判错");
                        continue;
                    }
                    if (!first && ids.Count <= 2)
                    {
                        Require(v.storyVisit != null && v.identityCard && !v.entryPermit, "第二天剧情或证件缺失");
                        if (ids.Count == 1)
                        {
                            Require(v.storyGroup == "Girl" && result.documentsValid && !result.shouldReport,
                                "女生必须先到，证件合规");
                            Require(v.frontPortrait.name == "PonytailGirlArmExtended" &&
                                v.appearance.name == "PonytailGirlIdentityPhoto" && v.backPlaceholder.name == "PonytailGirlBack" &&
                                v.storyVisit.responsePortrait.name == "PonytailGirlCoverEye", "女生用图错误");
                        }
                        else
                        {
                            Require(v.storyGroup == "Frog" && result.firstReason == InspectionReason.WrongStamp &&
                                result.ExpectedDecision == InspectionDecision.Report, "奶蛙必须第二位，假章且应上报");
                            Require(v.frontPortrait.name == "YellowCreatureStanding" &&
                                v.appearance.name == "YellowCreatureIdentityPhoto" && v.backPlaceholder.name == "YellowCreatureBack" &&
                                v.storyVisit.offeringPortrait.name == "YellowCreatureLaughing", "奶蛙用图错误");
                        }
                        Require(v.identityCard.photo == v.appearance, "剧情照片错误");
                        continue;
                    }
                    Require(string.IsNullOrEmpty(v.storyGroup), "普通人串入剧情");
                    Require(AssetDatabase.GetAssetPath(v.appearance).EndsWith("IdentityPhoto.png"), "证件照引用了立绘切片");
                    if (v.identityCard && !result.reasons.Contains("证件照片与本人不符。") && result.firstReason != InspectionReason.Photo)
                        Require(v.identityCard.photo == v.appearance, "合规照片与本人不符");
                    int last = faces.LastIndexOf(v.backPlaceholder);
                    Require(last < 0 || faces.Count - last >= 3, "已有普通外貌还没用完就重复");
                    faces.Add(v.backPlaceholder);
                    if (order.Length == 0)
                    {
                        Require(v.visitorName != previous, "重开首位普通访客重复");
                        previous = v.visitorName;
                    }
                    order += v.visitorName + " ";
                    if (result.reasons.Count == 2)
                    {
                        multiple++;
                        Require(!v.isImpostor && v.identityCard, "不应给无证访客或伪人追加问题");
                        people.Add(v.visitorName);
                        pairs.Add(ScoreTracker.FormatReasons(result));
                        if (v.entryPermit) sawTwoDocuments = true;
                        StageSevenChecks.CheckPair(v, day.rules, result);
                    }
                    else
                    {
                        Require(result.reasons.Count <= 1 && v.testDescription.EndsWith(" " + result.firstReason),
                            "出错项与实际判定不一致 " + v.testDescription + " " + result.firstReason);
                    }
                    if (v.entryPermit)
                        Require(v.entryPermit != v.identityCard && v.entryPermit.personNumber == v.personNumber,
                            "两证非同一人");
                    if (v.identityCard && result.firstReason == InspectionReason.Photo)
                        Require(v.identityCard.photo != null && v.identityCard.photo != v.appearance, "错照不可辨认");
                    if (v.isImpostor) Require(result.documentsValid && result.shouldReport, "合规伪人应上报");
                    // 合并后最先报出的原因可能不是原先抽取的基础案例。
                    string plan = v.testDescription.Substring(v.testDescription.LastIndexOf(' ') + 1);
                    foreach (string code in plan.Split('+'))
                        issues.Add((InspectionReason)Enum.Parse(typeof(InspectionReason), code));
                }
                Require(multiple == 1, "当前案例库每班应有一位普通访客带两处错误，种子 " + seed);
                Require(approvals == (first ? 4 : 2) && reports == (first ? 0 : 2), "每日案例分布错误");
                orders.Add(order);
            }
        }
        Require(first || sawTwoDocuments, "第二天没有覆盖身份证和许可证同时出错");
        Require(pairs.Count > 1 && people.Count > 1, "多处错误的组合或人选固定");
        Debug.Log($"GLOW SEVEN PROPERTY PASS {day.workdayId} 128 班，{pairs.Count} 种组合，{people.Count} 人，双证={sawTwoDocuments}");
        foreach (VisitorCase slot in day.caseLibrary.slots)
            foreach (InspectionReason reason in slot.possibilities)
                Require(issues.Contains(reason), "未抽到案例 " + reason);
        Require(orders.Count > 20 && original == EditorJsonUtility.ToJson(day.caseLibrary), "名单单一或污染了案例库");
        Debug.Log($"GLOW SIX PROPERTY PASS {day.workdayId} 128 轮，普通名单 {orders.Count} 种，案例结果 {issues.Count} 种");
    }
}
