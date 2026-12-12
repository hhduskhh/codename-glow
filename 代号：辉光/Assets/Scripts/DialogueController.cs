using System;
using UnityEngine;

public class DialogueController : MonoBehaviour
{
    [SerializeField] private DialogueUI dialogueUI;

    private DialogueLine[] lines;
    private int lineIndex;
    private Action<DialogueLine> onFinished;
    private string visitorName;
    public DialogueLine CurrentLine
    {
        get
        {
            if (lines == null) return null;
            return lines[lineIndex];
        }
    }

    private void Awake()
    {
        dialogueUI.NextRequested += ContinueDialogue;
    }

    private void OnDestroy()
    {
        dialogueUI.NextRequested -= ContinueDialogue;
    }

    public void Play(DialogueLine[] newLines, string name, Action<DialogueLine> finished)
    {
        lines = newLines;
        visitorName = name;
        lineIndex = 0;
        onFinished = finished;
        ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        DialogueLine line = CurrentLine;
        dialogueUI.ShowLine(line, visitorName);
        // 暂停句保留在屏幕上，交给核验按钮接管输入。
        if (line.isPause) FinishGroup();
    }

    private void ContinueDialogue()
    {
        NotifyAction(DialogueCondition.Continue);
    }

    public void NotifyAction(DialogueCondition action)
    {
        if (lines == null || CurrentLine.condition != action || CurrentLine.isPause) return;
        if (lineIndex + 1 == lines.Length)
        {
            FinishGroup();
            return;
        }
        lineIndex++;
        ShowCurrentLine();
    }

    private void FinishGroup()
    {
        DialogueLine last = CurrentLine;
        Action<DialogueLine> finished = onFinished;
        onFinished = null;
        if (!last.isPause)
        {
            dialogueUI.Hide();
            lines = null;
        }
        finished?.Invoke(last);
    }
}
