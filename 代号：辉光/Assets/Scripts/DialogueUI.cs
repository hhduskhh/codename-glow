using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private Button nextButton;
    [SerializeField] private GameObject dragPrompt;

    public event Action NextRequested;

    private void Awake()
    {
        nextButton.onClick.AddListener(NotifyNext);
    }

    private void OnDestroy()
    {
        nextButton.onClick.RemoveListener(NotifyNext);
    }

    public void ShowLine(DialogueLine line)
    {
        bool waitForDrag = line.condition == DialogueCondition.DragDocument;
        speakerText.text = line.speaker;
        lineText.text = line.text;
        nextButton.gameObject.SetActive(!waitForDrag);
        dragPrompt.SetActive(waitForDrag);
        panel.SetActive(true);
    }

    public void Hide()
    {
        panel.SetActive(false);
    }

    private void NotifyNext()
    {
        NextRequested?.Invoke();
    }
}
