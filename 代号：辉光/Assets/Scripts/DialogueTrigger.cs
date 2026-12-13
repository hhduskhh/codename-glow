using System;
using UnityEngine;

// 核验系统只决定何时开始和结束对话。这里根据访客、处置和表格选择台词。
public class DialogueTrigger : MonoBehaviour
{
    [SerializeField] private DialogueDatabase database;
    [SerializeField] private DialogueController dialogue;
    [SerializeField] private DocumentDesk documentDesk;
    [SerializeField] private VisitorData supervisor;
    [SerializeField] private RulebookUI rulebook;
    [SerializeField] private MonitorController monitor;

    public VisitorData Supervisor => supervisor;
    private string visitorName;
    private string pausedNextGroup;
    private string storyGroup;
    private int occasion;
    private int reason;
    private Action presentDocuments;
    private Action readyToDecide;
    private Action finished;

    private void OnEnable()
    {
        documentDesk.DocumentDragged += DocumentDragged;
        dialogue.StoryDocumentsOffered += ShowStoryDocuments;
        rulebook.PageClosed += PageClosed;
        monitor.InfraredEnabled += InfraredEnabled;
    }

    private void OnDisable()
    {
        documentDesk.DocumentDragged -= DocumentDragged;
        dialogue.StoryDocumentsOffered -= ShowStoryDocuments;
        rulebook.PageClosed -= PageClosed;
        monitor.InfraredEnabled -= InfraredEnabled;
    }

    private void ShowStoryDocuments()
    {
        presentDocuments?.Invoke();
    }

    private void DocumentDragged()
    {
        dialogue.NotifyAction(DialogueCondition.DragDocument);
    }

    private void PageClosed(bool wasPermit)
    {
        if (wasPermit) dialogue.NotifyAction(DialogueCondition.ViewPermit);
        else dialogue.NotifyAction(DialogueCondition.ViewIdentity);
    }

    private void InfraredEnabled()
    {
        dialogue.NotifyAction(DialogueCondition.UseInfrared);
    }

    public void PlayOpening(VisitorData visitor, string group, bool hasDocuments,
        Action showDocuments, Action ready, Action completed)
    {
        visitorName = visitor.visitorName;
        storyGroup = visitor.storyGroup;
        pausedNextGroup = null;
        presentDocuments = showDocuments;
        readyToDecide = ready;
        finished = completed;
        reason = -1;
        occasion = 9;
        if (hasDocuments) occasion = 3;
        PlayGroup(group);
    }

    private void PlayGroup(string group)
    {
        if (group == "N1") presentDocuments();
        DialogueLine[] lines = database.SelectLines(group, occasion, reason, UnityEngine.Random.value);
        dialogue.Play(lines, visitorName, GroupEnded);
    }

    private void GroupEnded(DialogueLine line)
    {
        if (line.isPause)
        {
            pausedNextGroup = line.nextGroup;
            readyToDecide();
            return;
        }
        if (line.nextGroup == "END")
        {
            Action completed = finished;
            finished = null;
            completed();
            return;
        }
        // 只有拒绝解释分支才需要按核验原因筛选下一组。
        if (!line.isBranch) reason = -1;
        PlayGroup(line.nextGroup);
    }

    public void PlayResponse(InspectionDecision decision, bool isPractice, int reasonCode)
    {
        if (decision == InspectionDecision.Report)
        {
            PlayGroup("Report");
            return;
        }
        if (!string.IsNullOrEmpty(storyGroup))
        {
            // 三姐妹的暂停句没有 nextGroup。按表中约定，JT 是放行，JF 是拒绝。
            if (decision == InspectionDecision.Approve) PlayGroup(storyGroup + "JT");
            else PlayGroup(storyGroup + "JF");
            return;
        }
        if (decision == InspectionDecision.Approve)
        {
            occasion = 4;
            if (isPractice) PlayGroup("D1SJT");
            else PlayGroup("P2");
            return;
        }

        occasion = 5;
        reason = reasonCode;
        if (isPractice) PlayGroup("D1SJF");
        else PlayGroup(pausedNextGroup);
    }
}
