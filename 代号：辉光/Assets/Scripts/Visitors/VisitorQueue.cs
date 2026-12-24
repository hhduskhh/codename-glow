using System;
using System.Collections.Generic;
using UnityEngine;

// 只负责本班的名单和临时证件。原始访客、印章、照片等项目资源不随换日销毁。
public sealed class VisitorQueue : IDisposable
{
    private readonly List<VisitorData> created = new List<VisitorData>();
    private readonly System.Random random;
    private readonly System.Random residenceRandom;
    private readonly System.Random portraitRandom;
    private readonly VisitorCaseLibrary library;
    private readonly DocumentRules rules;
    private readonly int firstNumber;
    private static readonly string[] Stories = { "Ta", "Tb", "Tc" };

    public VisitorQueue(WorkdayData day, int seed)
    {
        library = day.caseLibrary;
        rules = day.rules;
        random = new System.Random(seed);
        // 单独抽居住地，避免改变同一随机种子下的货物、证件错误和日期。
        residenceRandom = new System.Random(seed ^ 0x51A7B3);
        portraitRandom = new System.Random(seed ^ 0x6415F);
        int maxNumber = (int)Math.Pow(10, rules.numberDigitCount);
        int total = library.slots.Length + library.storyVisits.Length;
        if (library.tripletAppearance != null) total += Stories.Length;
        firstNumber = random.Next(1, maxNumber - total + 1);
    }

    public VisitorData[] Create(string previousFirstName)
    {
        if (created.Count != 0) throw new InvalidOperationException("同一班只能生成一次名单");
        if (library.slots.Length == 0 || library.appearances.Length == 0 ||
            library.temporaryNames.Length < library.slots.Length)
            throw new ArgumentException("请检查案例数量、立绘和占位姓名");

        // 三姐妹先依次到窗前，避免普通客人占满当日时间，导致故事从中间断掉。
        if (library.tripletAppearance != null)
        {
            if (library.tripletNames.Length != Stories.Length) throw new ArgumentException("请配置三位姐妹");
            for (int i = 0; i < Stories.Length; i++)
            {
                VisitorData sister = NewVisitor(library.tripletAppearance, library.tripletNames[i]);
                sister.storyGroup = Stories[i];
                sister.visitorId = Stories[i];
                VisitorDocuments.Issue(sister, library, rules, InspectionReason.None, random);
            }
        }

        string[] names = (string[])library.temporaryNames.Clone();
        VisitorCase[] slots = (VisitorCase[])library.slots.Clone();
        Shuffle(names);
        Shuffle(slots);
        // 连续重开也能遇到不同的第一位普通访客。
        if (names.Length > 1 && names[0] == previousFirstName)
        {
            string first = names[0];
            names[0] = names[1];
            names[1] = first;
        }
        // 先抽整班的基础案例，再从合适的人中随机选一位。这样不会总是第一个有问题的人中选。
        InspectionReason[] issues = new InspectionReason[slots.Length];
        bool[] impostors = new bool[slots.Length];
        List<int> candidates = new List<int>();
        for (int i = 0; i < slots.Length; i++)
        {
            VisitorCase slot = slots[i];
            if (slot.possibilities.Length == 0 || ((slot.isImpostor || slot.impostorChance > 0) && !rules.enableReporting) ||
                (slot.fromOutside && !rules.inspectEntryPermits))
                throw new ArgumentException("案例与本关规则不符 " + slot.label);

            InspectionReason[] choices = slot.possibilities;
            impostors[i] = slot.isImpostor;
            if (slot.impostorChance > 0f && random.NextDouble() < slot.impostorChance)
            {
                impostors[i] = true;
                choices = slot.impostorPossibilities;
            }
            if (choices == null || choices.Length == 0)
                throw new ArgumentException("伪人案例缺少证件配置 " + slot.label);
            issues[i] = choices[random.Next(choices.Length)];
            if (!impostors[i] && CanAddIssue(issues[i])) candidates.Add(i);
        }
        int selected = -1;
        if (candidates.Count > 0) selected = candidates[random.Next(candidates.Count)];

        ValidateStoryVisits(slots.Length);
        // 每班先打乱人物顺序，用完所有不同面孔才从头再取，拉开重复出场的间隔。
        VisitorData[] regularLooks = GetRegularAppearances().ToArray();
        Shuffle(regularLooks);
        var alternatives = new List<StoryVisit>();
        if (library.randomImpostorLooks != null && library.randomImpostorLooks.looks != null)
            alternatives.AddRange(library.randomImpostorLooks.looks);
        for (int i = 0; i < slots.Length; i++)
        {
            VisitorCase slot = slots[i];
            AddStoryVisits(i);
            // 先决定核验案例，再选外貌。单独的随机数不改变原有错误、货物、姓名和出场顺序。
            VisitorData look = regularLooks[i % regularLooks.Length];
            StoryVisit performance = null;
            if (impostors[i] && alternatives.Count > 0)
            {
                int draw = portraitRandom.Next(regularLooks.Length + alternatives.Count) - regularLooks.Length;
                if (draw >= 0)
                {
                    performance = alternatives[draw];
                    look = performance.appearance;
                    alternatives.RemoveAt(draw);
                }
            }
            VisitorData visitor = NewVisitor(look, names[i]);
            // 新随机外貌只负责动作和表情，普通来客误判仍走原台账，不触发剧情死亡。
            visitor.storyVisit = performance;
            visitor.isImpostor = impostors[i];
            if (slot.fromOutside) visitor.settlement = PickOutsideResidence(OutsideResidence.Random);
            SetBelongings(visitor, slot.luggageType, slot.itemVisibility);
            InspectionReason extra = InspectionReason.None;
            if (i == selected) extra = PickExtraIssue(issues[i]);
            visitor.testDescription = slot.label + " " + issues[i];
            if (extra != InspectionReason.None) visitor.testDescription += "+" + extra;
            VisitorDocuments.Issue(visitor, library, rules, issues[i], random, extra);
        }
        AddStoryVisits(slots.Length);
        return created.ToArray();
    }

    // 同一个角色有多张动作图。即使正面不同，背影相同也要给当天的剧情保留。
    private List<VisitorData> GetRegularAppearances()
    {
        List<VisitorData> looks = new List<VisitorData>();
        // 预留剧情用图。不同动作共用背影或证件照，也只能算一个人。
        List<VisitorData> used = new List<VisitorData>();
        if (library.tripletAppearance != null) used.Add(library.tripletAppearance);
        foreach (StoryVisit story in library.storyVisits) used.Add(story.appearance);
        foreach (VisitorData candidate in library.appearances)
        {
            if (candidate == null) continue;
            bool duplicate = false;
            foreach (VisitorData person in used)
            {
                if (candidate.frontPortrait == person.frontPortrait ||
                    (candidate.appearance != null && candidate.appearance == person.appearance) ||
                    (candidate.backPlaceholder != null && candidate.backPlaceholder == person.backPlaceholder))
                {
                    duplicate = true;
                    break;
                }
            }
            if (duplicate) continue;
            looks.Add(candidate);
            used.Add(candidate);
        }
        if (looks.Count == 0) throw new ArgumentException("当天没有可用的普通访客立绘");
        return looks;
    }

    private void ValidateStoryVisits(int regularCount)
    {
        HashSet<string> seen = new HashSet<string>();
        foreach (VisitorData sister in created) seen.Add(sister.storyGroup);
        foreach (StoryVisit visit in library.storyVisits)
        {
            if (visit == null || visit.appearance == null || string.IsNullOrWhiteSpace(visit.group) ||
                string.IsNullOrWhiteSpace(visit.displayName) || !seen.Add(visit.group))
                throw new ArgumentException("剧情访客缺少资料或重复出场");
            if (visit.afterRegular < 0 || visit.afterRegular > regularCount ||
                (visit.isImpostor && !rules.enableReporting))
                throw new ArgumentException("剧情出场位置或工作日不正确 " + visit.group);
        }
    }

    private void AddStoryVisits(int regularCount)
    {
        foreach (StoryVisit visit in library.storyVisits)
        {
            if (visit.afterRegular != regularCount) continue;
            VisitorData person = NewVisitor(visit.appearance, visit.displayName);
            person.storyVisit = visit;
            person.storyGroup = visit.group;
            person.visitorId = visit.group;
            person.isImpostor = visit.isImpostor;
            if (visit.fromOutside) person.settlement = PickOutsideResidence(visit.outsideResidence);
            SetBelongings(person, visit.luggageType, visit.itemVisibility);
            if (!string.IsNullOrEmpty(visit.cargoDescription))
            {
                person.cargoName = visit.cargoDescription;
                person.cargoQuantity = 1;
            }
            VisitorDocuments.Issue(person, library, rules, visit.issue, random, visit.additionalIssue);
        }
    }

    private string PickOutsideResidence(OutsideResidence choice)
    {
        if (!rules.inspectEntryPermits)
            throw new ArgumentException("未启用入境许可证的工作日不能安排外地访客");

        if (choice == OutsideResidence.WestMine) return VisitorCaseLibrary.WestMine;
        if (choice == OutsideResidence.Random && residenceRandom.Next(2) == 1)
            return VisitorCaseLibrary.WestMine;

        return library.outsideSettlement;
    }

    private void SetBelongings(VisitorData visitor, LuggageType luggageType, ItemVisibility visibility)
    {
        // 普通访客和剧情访客共用当天规则，未解锁的物品不参与后续发证。
        if (!rules.inspectCargo && luggageType == LuggageType.BulkCargo)
            luggageType = LuggageType.None;
        if (!rules.inspectArms)
            visibility = ItemVisibility.None;

        visitor.luggageType = luggageType;
        visitor.itemVisibility = visibility;
        if (luggageType == LuggageType.BulkCargo)
        {
            visitor.cargoName = random.Next(2) == 0 ? "净水滤芯" : "密封口粮";
            visitor.cargoQuantity = random.Next(3, 9);
        }
        if (visibility != ItemVisibility.None)
            visitor.controlledItem = random.Next(2) == 0 ? "管制短棍" : "管制刀具";
    }

    private bool CanAddIssue(InspectionReason issue)
    {
        if (library.additionalCardIssues == null) return false;
        foreach (InspectionReason extra in library.additionalCardIssues)
        {
            if (VisitorDocuments.CanCombine(issue, extra)) return true;
        }
        return false;
    }

    private InspectionReason PickExtraIssue(InspectionReason issue)
    {
        List<InspectionReason> choices = new List<InspectionReason>();
        foreach (InspectionReason extra in library.additionalCardIssues)
        {
            if (VisitorDocuments.CanCombine(issue, extra)) choices.Add(extra);
        }
        return choices[random.Next(choices.Count)];
    }

    private VisitorData NewVisitor(VisitorData appearance, string displayName)
    {
        VisitorData visitor = ScriptableObject.CreateInstance<VisitorData>();
        int number = firstNumber + created.Count;
        created.Add(visitor);
        visitor.personNumber = rules.numberPrefix + number.ToString("D" + rules.numberDigitCount);
        visitor.visitorId = rules.currentDate + "-" + visitor.personNumber;
        visitor.visitorName = displayName;
        visitor.settlement = rules.localSettlement;
        visitor.frontPortrait = appearance.frontPortrait;
        visitor.appearance = appearance.appearance;
        visitor.backPlaceholder = appearance.backPlaceholder;
        visitor.infraredPlaceholder = appearance.infraredPlaceholder;
        visitor.silhouetteHeight = appearance.silhouetteHeight;
        visitor.torsoCenter = appearance.torsoCenter;
        return visitor;
    }

    // 姓名和案例都用同一套洗牌方法，抽过的项目不会被抽第二遍。
    private void Shuffle<T>(T[] items)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int index = random.Next(i + 1);
            T item = items[index];
            items[index] = items[i];
            items[i] = item;
        }
    }

    public void Dispose()
    {
        foreach (VisitorData visitor in created)
        {
            if (visitor == null) continue;
            Release(visitor.identityCard);
            Release(visitor.entryPermit);
            Release(visitor.cargoPermit);
            Release(visitor.quarantineCertificate);
            Release(visitor.armsPermit);
            Release(visitor);
        }
        created.Clear();
    }

    private static void Release(UnityEngine.Object item)
    {
        if (item == null) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(item);
        else UnityEngine.Object.DestroyImmediate(item);
    }
}
