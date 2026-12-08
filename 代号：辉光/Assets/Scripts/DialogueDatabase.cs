using System;
using UnityEngine;

public enum DialogueCondition { Continue, DragDocument }

[Serializable]
public class DialogueLine
{
    public string speaker;
    [TextArea] public string text;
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

    public DialogueLine[] FindLines(string triggerId)
    {
        if (sequences == null) return null;
        foreach (DialogueSequence sequence in sequences)
        {
            if (sequence.triggerId == triggerId) return sequence.lines;
        }

        return null;
    }

#if UNITY_EDITOR
    public void ReplaceSequences(DialogueSequence[] importedSequences)
    {
        sequences = importedSequences;
    }
#endif
}
