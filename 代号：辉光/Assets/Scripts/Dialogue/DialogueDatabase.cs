using System;
using System.Collections.Generic;
using UnityEngine;

public enum DialogueCondition { Continue, DragDocument, ViewIdentity, ViewPermit, UseInfrared, Decide }

// 对应工作簿的 occasion 页。时机编号只在这里定义，避免教学和剧情再次混用。
public static class DialogueOccasion
{
    public const int Opening = 1;
    public const int WithDocuments = 2;
    public const int WithoutDocuments = 3;
    public const int Reject = 5;
    public const int Reaction = 7;
    public const int WrongRejection = 8;
    public const int Story = 9;
    public const int Tutorial = 10;
    public const int Audit = 13;
}

[Serializable]
public class DialogueLine
{
    public string speaker;
    public string type;
    public int sequence;
    public int occasion;
    public int reason = -1;
    public float weight;
    [TextArea] public string text;
    public string nextGroup;
    public bool isPause;
    public bool isBranch;
    public DialogueCondition condition;

    public DialogueLine AsEnding()
    {
        // 对话数据会跨局复用，不能直接改表中的跳转目标。
        DialogueLine copy = (DialogueLine)MemberwiseClone();
        copy.nextGroup = "END";
        return copy;
    }

    // 每次只替换本次抽查的显示文字，不把姓名和判定写回共用表。
    public DialogueLine ForRecord(InspectionRecord record)
    {
        DialogueLine copy = (DialogueLine)MemberwiseClone();
        copy.text = text.Replace("{访客}", record.visitorName);
        copy.text = copy.text.Replace("{处置}", InspectionRecord.DecisionText(record.decision));
        copy.text = copy.text.Replace("{应当}", InspectionRecord.DecisionText(record.expectedDecision));
        copy.text = copy.text.Replace("{原因}", record.reasons);
        return copy;
    }
}

[Serializable]
public class DialogueSequence
{
    public string triggerId;
    public DialogueLine[] lines;
}

public class DialogueDatabase : ScriptableObject
{
    [SerializeField] private DialogueSequence[] sequences;

    public DialogueLine[] FindLines(string group)
    {
        if (sequences == null) return null;
        foreach (DialogueSequence sequence in sequences)
        {
            if (sequence.triggerId == group) return sequence.lines;
        }
        return null;
    }

    // 开场句用 isBranch 指向递证组，电脑按桌面上是否有材料选一句。
    public DialogueLine[] SelectDocumentReply(string group, bool hasDocuments)
    {
        int occasion = DialogueOccasion.WithoutDocuments;
        if (hasDocuments) occasion = DialogueOccasion.WithDocuments;
        foreach (DialogueLine line in FindLines(group))
        {
            if (line.occasion == occasion) return new[] { line };
        }
        throw new ArgumentException("缺少递证回应 " + occasion);
    }

    public static DialogueLine[] SelectAttackLines(DialogueLine[] lines)
    {
        // 安叙曦的两条演出提示由画面表现。拒绝分支在异变提示后还有一句威胁，不能提前结束。
        List<DialogueLine> spoken = new List<DialogueLine>();
        foreach (DialogueLine line in lines)
        {
            if (line.text == "（异变突生）" || line.text == "（视线渐渐染上红色）") continue;
            // 丁替和奶大蛙的演出说明不作为角色发言，保留包含动作的实际台词。
            if (line.text == "（待检人的面部渐渐发生扭曲）" || line.text == "（你应该将其上报异常）") continue;
            spoken.Add(line);
        }
        if (spoken.Count == 0) throw new ArgumentException("缺少袭击前的处置对白");
        int last = spoken.Count - 1;
        spoken[last] = spoken[last].AsEnding();
        return spoken.ToArray();
    }

    public DialogueLine[] SelectLines(string group, bool hasDocuments, InspectionReason reason, float roll,
        string explanation = null)
    {
        DialogueLine[] lines = FindLines(group);
        if (lines == null) throw new ArgumentException("找不到对话组 " + group);
        if (group != "PJF") return lines;

        List<DialogueLine> selected = new List<DialogueLine>();
        bool firstMissing = true;
        bool chooseReaction = false;
        float total = 0f;
        foreach (DialogueLine line in lines)
        {
            // 第一行共用，后面只有证件合规的访客才会抗议误拒。
            if (line.occasion == DialogueOccasion.WrongRejection)
            {
                if (reason != InspectionReason.None) continue;
            }
            else if (reason == InspectionReason.None && line.sequence > 1) continue;

            if (line.reason >= 0 && line.reason != (int)reason) continue;
            // 原表原因 1 的第一句是两手空空，第二句是只交了部分材料。
            if (line.reason == (int)InspectionReason.MissingCard)
            {
                bool matches = firstMissing && !hasDocuments || !firstMissing && hasDocuments;
                firstMissing = false;
                if (!matches) continue;
            }
            // 原因句的 isBranch 表示接下来由电脑抽一次回应，玩家不用再做选择。
            if (line.weight > 0f)
            {
                if (!chooseReaction) continue;
                total += line.weight;
                if (roll >= total && total < 1f) continue;
            }
            selected.Add(line);
            chooseReaction = line.isBranch;
            if (line.sequence == 1 && reason >= InspectionReason.MissingCargo && !string.IsNullOrEmpty(explanation))
            {
                // 新证件的解释来自本次核验，沿用原有的离场和求情回应。
                selected.Add(new DialogueLine
                {
                    speaker = "Player", type = "player", sequence = 2, occasion = DialogueOccasion.Reject,
                    reason = (int)reason, text = explanation
                });
                chooseReaction = true;
            }
            if (line.nextGroup == "END") break;
        }
        return selected.ToArray();
    }

#if UNITY_EDITOR
    public void ReplaceSequences(DialogueSequence[] importedSequences)
    {
        sequences = importedSequences;
    }
#endif
}
