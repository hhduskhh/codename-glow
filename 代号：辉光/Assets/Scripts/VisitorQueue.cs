using System;
using System.Collections.Generic;
using UnityEngine;

// 只负责本班的名单和临时证件。原始访客、印章、照片等项目资源不随换日销毁。
public sealed class VisitorQueue : IDisposable
{
    private readonly List<VisitorData> created = new List<VisitorData>();
    private readonly System.Random random;
    private readonly VisitorCaseLibrary library;
    private readonly DocumentRules rules;
    private readonly int firstNumber;
    private static readonly string[] Stories = { "Ta", "Tb", "Tc" };

    public VisitorQueue(WorkdayData day, int seed)
    {
        library = day.caseLibrary;
        rules = day.rules;
        random = new System.Random(seed);
        int maxNumber = (int)Math.Pow(10, rules.numberDigitCount);
        firstNumber = random.Next(1, maxNumber - library.slots.Length - Stories.Length);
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
        List<int> candidates = new List<int>();
        for (int i = 0; i < slots.Length; i++)
        {
            VisitorCase slot = slots[i];
            if (slot.possibilities.Length == 0 || (slot.isImpostor && !rules.enableReporting) ||
                (slot.fromOutside && !rules.inspectEntryPermits))
                throw new ArgumentException("案例与本关规则不符 " + slot.label);

            issues[i] = slot.possibilities[random.Next(slot.possibilities.Length)];
            if (!slot.isImpostor && CanAddIssue(issues[i])) candidates.Add(i);
        }
        int selected = -1;
        if (candidates.Count > 0) selected = candidates[random.Next(candidates.Count)];

        int pose = random.Next(library.appearances.Length);
        for (int i = 0; i < slots.Length; i++)
        {
            VisitorCase slot = slots[i];
            VisitorData visitor = NewVisitor(library.appearances[pose], names[i]);
            pose = (pose + 1) % library.appearances.Length;
            visitor.isImpostor = slot.isImpostor;
            if (slot.fromOutside) visitor.settlement = library.outsideSettlement;
            InspectionReason extra = InspectionReason.None;
            if (i == selected) extra = PickExtraIssue(issues[i]);
            visitor.testDescription = slot.label + " " + issues[i];
            if (extra != InspectionReason.None) visitor.testDescription += "+" + extra;
            VisitorDocuments.Issue(visitor, library, rules, issues[i], random, extra);
        }
        return created.ToArray();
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
