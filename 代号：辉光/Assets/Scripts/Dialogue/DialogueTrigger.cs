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
    private bool motherEnteredToday;
    private string toolGroup;
    private InspectionReason reason;
    private Action presentDocuments;
    private Action readyToDecide;
    private Action suspendForToolDialogue;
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
        ShowToolHint();
    }

    private void ShowToolHint()
    {
        if (toolGroup == null || dialogue.CurrentLine == null || !dialogue.CurrentLine.isPause) return;

        // 新剧情的红外反应有专属表情/多句对白，暂时锁定处置，最后一句再恢复核验。
        if (storyGroup == "GMprgm" || storyGroup == "GMcpwt")
        {
            string group = toolGroup;
            toolGroup = null; // 先消耗触发标记，反复按红外不能重播。
            suspendForToolDialogue?.Invoke();
            dialogue.Play(database.FindLines(group), visitorName, GroupEnded, group, allowDocumentOffer: false);
            return;
        }
        // 旧剧情仍然只替换原有核验提示，不改变其逻辑。
        dialogue.ShowInspectionHint(database.FindLines(toolGroup)[0]);
        toolGroup = null;
    }

    public void PlayOpening(VisitorData visitor, string group, bool hasDocuments,
        Action showDocuments, Action ready, Action completed, Action suspendToolDialogue = null)
    {
        visitorName = visitor.visitorName;
        toolGroup = null;
        storyGroup = SelectStoryGroup(visitor.storyGroup);
        if (!string.IsNullOrEmpty(storyGroup)) group = storyGroup;
        submittedDocuments = hasDocuments;
        presentDocuments = showDocuments;
        readyToDecide = ready;
        suspendForToolDialogue = suspendToolDialogue;
        finished = completed;
        reason = InspectionReason.None;
        string fallbackGroup = null;
        if (!string.IsNullOrEmpty(storyGroup)) fallbackGroup = "P";
        PlayGroup(group, fallbackGroup);
    }

    // 保留案例库里的角色标识，只在播放时换成工作簿里的对白组。
    private string SelectStoryGroup(string role)
    {
        switch (role)
        {
            case "Couple_Male": return "Lm";
            case "Couple_Female":
                if (WorkdayProgress.HasMaleLoverEntered) return "LfY";
                return "LfN";
            case "Girl": return "Fd";
            case "Frog": return "MF";
            case "Faker_Relative":
                toolGroup = "FREID";
                return "FR";
            case "LoliFaker":
                toolGroup = "LFEID";
                return "LF";
            case "GMprgm":
                toolGroup = "GMprgmEID";
                return role;
            case "GMcpwt":
                toolGroup = "GMcpwtEID";
                return role;
            case "Family_Mother":
                if (WorkdayProgress.DaughterEntered) return "FmDA";
                return "FmDN";
            case "Faker_Father":
                toolGroup = "FfEID";
                if (motherEnteredToday) return "FfFMADA";
                return "FfFN";
            case "Family_Father":
                if (WorkdayProgress.MotherEntered) return "FfMADA";
                if (WorkdayProgress.DaughterEntered) return "FfMNDA";
                return "FfN";
            default: return role;
        }
    }

    public void PlayBriefing(string[] instructions, Action completed)
    {
        DialogueLine[] lines = new DialogueLine[instructions.Length];
        for (int i = 0; i < instructions.Length; i++)
            lines[i] = SupervisorLine(instructions[i], i + 1, DialogueOccasion.Tutorial);
        lines[lines.Length - 1].nextGroup = "END";
        finished = completed;
        dialogue.Play(lines, supervisor.visitorName, GroupEnded, "Briefing");
    }

    private static DialogueLine SupervisorLine(string text, int number, int occasion)
    {
        return new DialogueLine
        {
            speaker = "Superior", type = "special", sequence = number, occasion = occasion, text = text
        };
    }

    public void PlayAudit(InspectionRecord record, bool isFinalAudit, Action completed)
    {
        if (isFinalAudit)
        {
            PlayFinalAudit(record, completed);
            return;
        }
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
        dialogue.Play(lines, supervisor.visitorName, GroupEnded, group);
    }

    private void PlayFinalAudit(InspectionRecord record, Action completed)
    {
        var lines = new System.Collections.Generic.List<DialogueLine>();
        lines.Add(SupervisorLine("抽查" + record.visitorName + "的记录。" + record.DecisionSummary(),
            1, DialogueOccasion.Audit));
        foreach (string reasonText in record.reasons.TrimEnd('。').Split('；'))
        {
            lines.Add(SupervisorLine(reasonText + "。", lines.Count + 1, DialogueOccasion.Audit));
        }
        string verdict = "这笔处理正确，分数照常。";
        if (record.IsPolicyChoice) verdict = "这笔是通缉令处置，不按异常误判扣分。";
        if (!record.isCorrect) verdict = "这笔处理有误，抽查额外扣 " + record.AuditPenalty + " 分。";
        DialogueLine last = SupervisorLine(verdict, lines.Count + 1, DialogueOccasion.Audit);
        last.nextGroup = "END";
        lines.Add(last);
        finished = completed;
        dialogue.Play(lines.ToArray(), supervisor.visitorName, GroupEnded, "FinalAudit");
    }

    private void PlayGroup(string group, string fallbackGroup = null, string explanation = null, bool beforeAttack = false)
    {
        // 已排班的角色可以先复用核验对白，之后补同名组即可换成专属台词。
        if (fallbackGroup != null && database.FindLines(group) == null) group = fallbackGroup;
        DialogueLine[] lines = database.SelectLines(group, submittedDocuments, reason, UnityEngine.Random.value, explanation);
        if (beforeAttack) lines = DialogueDatabase.SelectAttackLines(lines);
        dialogue.Play(lines, visitorName, GroupEnded, group);
    }

    private void GroupEnded(DialogueLine line)
    {
        if (line.isPause)
        {
            readyToDecide();
            // 玩家可能在认亲过程中提前打开红外，等对话暂停再补上包裹线索。
            if ((storyGroup == "FR" || storyGroup == "GMprgm" || storyGroup == "GMcpwt") &&
                monitor.HasScannedVisitor) ShowToolHint();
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
            dialogue.Play(reply, visitorName, GroupEnded, line.nextGroup);
            return;
        }
        PlayGroup(line.nextGroup);
    }

    public void PlayAttackResponse(InspectionDecision decision, Action attack)
    {
        // 用袭击替换正常离场回调，最后一次点击仍由对话系统处理。
        finished = attack;
        PlayResponse(decision, false, InspectionReason.None, beforeAttack: true);
    }

    public void PlayResponse(InspectionDecision decision, bool isPractice, InspectionReason reasonCode,
        string explanation = null, bool beforeAttack = false)
    {
        toolGroup = null;
        // 假父亲在母亲当天出现，尚未结算，直接看本班的选择。
        if (storyGroup == "FmDA" || storyGroup == "FmDN")
            motherEnteredToday = storyGroup == "FmDA" && decision == InspectionDecision.Approve;

        if (decision == InspectionDecision.Report)
        {
            if (storyGroup == "Pa") PlayGroup("PaJE");
            else if (storyGroup == "GMcpwt" || storyGroup == "V2") PlayGroup(storyGroup + "JE");
            else if (storyGroup == "LF") PlayGroup("LFFEID");
            else if (storyGroup == "FfFMADA" || storyGroup == "FfFN") PlayGroup("FfFEID");
            else if (storyGroup == "MF") PlayGroup("FrogReport", "Report");
            else if (storyGroup == "Fd") PlayGroup("GirlReport", "Report");
            else if (string.IsNullOrEmpty(storyGroup)) PlayGroup("Report");
            else PlayGroup(storyGroup + "Report", "Report");
            return;
        }

        // 普通访客、督察和三姐妹都采用同样的命名规则，JT 放行，JF 拒绝。
        string group = storyGroup;
        if (isPractice) group = "D1S";
        else if (string.IsNullOrEmpty(group)) group = "P";
        reason = reasonCode;
        if (decision == InspectionDecision.Approve) PlayGroup(group + "JT", "PJT", beforeAttack: beforeAttack);
        else PlayGroup(group + "JF", "PJF", explanation, beforeAttack);
    }
}
