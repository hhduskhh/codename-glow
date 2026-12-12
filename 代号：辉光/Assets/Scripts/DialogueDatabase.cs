using System;
using System.Collections.Generic;
using UnityEngine;

public enum DialogueCondition { Continue, DragDocument, ViewIdentity, ViewPermit, UseInfrared, Decide }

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

    // 同序号表示候选句。只在进入一个组时抽一次，重复点击不会重新抽签。
    public DialogueLine[] SelectLines(string group, int occasion, int reason, float roll)
    {
        DialogueLine[] lines = FindLines(group);
        if (lines == null) throw new ArgumentException("找不到对话组 " + group);
        List<DialogueLine> selected = new List<DialogueLine>();
        float total = 0f;
        foreach (DialogueLine line in lines)
        {
            if (line.reason >= 0 && line.reason != reason) continue;
            if (group == "N1" || group == "P2")
            {
                if (line.occasion != occasion) continue;
            }
            if (line.weight > 0f)
            {
                total += line.weight;
                if (roll >= total && line != lines[lines.Length - 1]) continue;
                selected.Add(line);
                break;
            }
            selected.Add(line);
        }
        if (selected.Count == 0) throw new ArgumentException("没有符合条件的台词 " + group);
        return selected.ToArray();
    }

#if UNITY_EDITOR
    public void ReplaceSequences(DialogueSequence[] importedSequences)
    {
        sequences = importedSequences;
    }
#endif
}
