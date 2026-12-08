using System;
using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    [SerializeField] private DialogueDatabase database;
    [SerializeField] private string triggerId = "checkpoint_tutorial";
    [SerializeField] private DialogueController dialogue;
    [SerializeField] private DocumentDesk documentDesk;
    [SerializeField] private DocumentData practiceDocument;

    private Action onTutorialFinished;

    private void OnDestroy()
    {
        documentDesk.DocumentDragged -= dialogue.NotifyDocumentDragged;
    }

    public void PlayTutorial(Action finished)
    {
        onTutorialFinished = finished;
        documentDesk.ShowDocument(practiceDocument);
        documentDesk.DocumentDragged += dialogue.NotifyDocumentDragged;
        DialogueLine[] lines = database != null ? database.FindLines(triggerId) : null;
        if (lines == null || lines.Length == 0) Debug.LogError("督察教程没有可播放的台词。", this);
        dialogue.Play(lines, FinishTutorial);
    }

    private void FinishTutorial()
    {
        // 先清除练习材料，再通知工作日开始。练习材料从未进入核验记录。
        documentDesk.DocumentDragged -= dialogue.NotifyDocumentDragged;
        documentDesk.ShowDocument(null);
        Action finished = onTutorialFinished;
        onTutorialFinished = null;
        finished?.Invoke();
    }
}
