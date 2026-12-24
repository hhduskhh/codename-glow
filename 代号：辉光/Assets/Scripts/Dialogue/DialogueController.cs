using System;
using UnityEngine;

public class DialogueController : MonoBehaviour
{
    [SerializeField] private DialogueUI dialogueUI;

    private DialogueLine[] lines;
    private int lineIndex;
    private float nextFastAdvance;
    private string currentGroup;
    // 组名和台词序号一起定位台词，避免修改文案后表情失效。
    public event Action<string, DialogueLine> LineShown;
    private Action<DialogueLine> onFinished;
    private string visitorName;
    public event Action StoryDocumentsOffered;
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

    public void Play(DialogueLine[] newLines, string name, Action<DialogueLine> finished, string group)
    {
        currentGroup = group;
        lines = newLines;
        visitorName = name;
        lineIndex = 0;
        onFinished = finished;
        ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        DialogueLine line = CurrentLine;
        nextFastAdvance = Time.unscaledTime + 0.12f;
        // 云溪氓先打量检查站，第四句才说“给你”。其他剧情访客仍在第二句递证。
        int offerSequence = 2;
        if (currentGroup == "Lm") offerSequence = 4;
        // 处置回应没有暂停句，不能再递一次。
        if (line.occasion == DialogueOccasion.Story && line.sequence == offerSequence && lines[lines.Length - 1].isPause)
            StoryDocumentsOffered?.Invoke();
        LineShown?.Invoke(currentGroup, line);
        dialogueUI.ShowLine(line, visitorName);
        // 暂停句保留在屏幕上，交给核验按钮接管输入。
        if (line.isPause) FinishGroup();
    }

    public void ShowInspectionHint(DialogueLine hint)
    {
        if (CurrentLine == null || !CurrentLine.isPause) return;
        lines = new[] { hint };
        lineIndex = 0;
        dialogueUI.ShowLine(hint, visitorName);
    }

    private void Update()
    {
        // 快速模式只代替点击继续；各句的事件、分支及回调仍按顺序执行。
        if (!FastMode.Enabled || Time.unscaledTime < nextFastAdvance) return;
        DialogueLine line = CurrentLine;
        if (line == null || line.isPause || line.condition != DialogueCondition.Continue) return;
        ContinueDialogue();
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
