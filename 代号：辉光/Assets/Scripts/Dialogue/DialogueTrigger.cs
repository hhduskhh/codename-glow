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
    private string storyGroup;
    private bool submittedDocuments;
    private InspectionReason reason;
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
        submittedDocuments = hasDocuments;
        presentDocuments = showDocuments;
        readyToDecide = ready;
        finished = completed;
        reason = InspectionReason.None;
        string fallbackGroup = null;
        if (!string.IsNullOrEmpty(storyGroup)) fallbackGroup = "P";
        PlayGroup(group, fallbackGroup);
    }

    public void PlayAudit(InspectionRecord record, Action completed)
    {
        string group = "AuditCorrect";
        if (!record.isCorrect) group = "AuditWrong";
        DialogueLine[] templates = database.FindLines(group);
        // 对话表尚未给出专属台词时，只显示原有台账内容，不编造玩家的选择。
        DialogueLine[] lines;
        if (templates == null)
        {
            string verdict = record.isCorrect ? "正确" : "错误";
            lines = new[]
            {
                new DialogueLine { speaker = "Superior", type = "special", occasion = DialogueOccasion.Audit,
                    sequence = 1, text = record.visitorName + "　" + verdict + "　" + record.DecisionSummary() },
                new DialogueLine { speaker = "Superior", type = "special", occasion = DialogueOccasion.Audit,
                    sequence = 2, text = record.reasons, nextGroup = "END" }
            };
        }
        else
        {
            lines = new DialogueLine[templates.Length];
            for (int i = 0; i < lines.Length; i++) lines[i] = templates[i].ForRecord(record);
        }
        finished = completed;
        dialogue.Play(lines, supervisor.visitorName, GroupEnded);
    }

    private void PlayGroup(string group, string fallbackGroup = null)
    {
        // 已排班的角色可以先复用核验对白，之后补同名组即可换成专属台词。
        if (fallbackGroup != null && database.FindLines(group) == null) group = fallbackGroup;
        DialogueLine[] lines = database.SelectLines(group, submittedDocuments, reason, UnityEngine.Random.value);
        dialogue.Play(lines, visitorName, GroupEnded);
    }

    private void GroupEnded(DialogueLine line)
    {
        if (line.isPause)
        {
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
        if (line.isBranch)
        {
            DialogueLine[] reply = database.SelectDocumentReply(line.nextGroup, submittedDocuments);
            if (submittedDocuments) presentDocuments();
            dialogue.Play(reply, visitorName, GroupEnded);
            return;
        }
        PlayGroup(line.nextGroup);
    }

    public void PlayResponse(InspectionDecision decision, bool isPractice, InspectionReason reasonCode)
    {
        if (decision == InspectionDecision.Report)
        {
            if (string.IsNullOrEmpty(storyGroup)) PlayGroup("Report");
            else PlayGroup(storyGroup + "Report", "Report");
            return;
        }

        // 普通访客、督察和三姐妹都采用同样的命名规则，JT 放行，JF 拒绝。
        string group = storyGroup;
        if (isPractice) group = "D1S";
        else if (string.IsNullOrEmpty(group)) group = "P";
        reason = reasonCode;
        if (decision == InspectionDecision.Approve) PlayGroup(group + "JT", "PJT");
        else PlayGroup(group + "JF", "PJF");
    }
}
