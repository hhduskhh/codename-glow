using System;
using UnityEngine;

public class DialogueController : MonoBehaviour
{
    [SerializeField] private DialogueUI dialogueUI;

    private DialogueLine[] lines;
    private int lineIndex;
    private Action onFinished;

    private void Awake()
    {
        dialogueUI.NextRequested += ContinueDialogue;
    }

    private void OnDestroy()
    {
        dialogueUI.NextRequested -= ContinueDialogue;
    }

    public void Play(DialogueLine[] newLines, Action finished)
    {
        lines = newLines;
        lineIndex = 0;
        onFinished = finished;
        if (lines == null || lines.Length == 0)
        {
            FinishDialogue();
            return;
        }

        dialogueUI.ShowLine(lines[lineIndex]);
    }

    public void NotifyDocumentDragged()
    {
        if (lines != null && lines[lineIndex].condition == DialogueCondition.DragDocument)
            Advance();
    }

    private void ContinueDialogue()
    {
        if (lines != null && lines[lineIndex].condition == DialogueCondition.Continue)
            Advance();
    }

    private void Advance()
    {
        lineIndex++;
        if (lineIndex < lines.Length)
            dialogueUI.ShowLine(lines[lineIndex]);
        else
            FinishDialogue();
    }

    private void FinishDialogue()
    {
        dialogueUI.Hide();
        lines = null;
        Action finished = onFinished;
        onFinished = null;
        finished?.Invoke();
    }
}
