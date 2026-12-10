using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private Button continueArea;
    [SerializeField] private TMP_Text hintText;

    public event Action NextRequested;

    private void Awake()
    {
        continueArea.onClick.AddListener(NotifyNext);
    }

    private void OnDestroy()
    {
        continueArea.onClick.RemoveListener(NotifyNext);
    }

    public void ShowLine(DialogueLine line)
    {
        bool waitForDrag = line.condition == DialogueCondition.DragDocument;
        speakerText.text = line.speaker;
        lineText.text = line.text;
        hintText.text = waitForDrag ? "拖动证件" : "点击对话框继续";
        continueArea.interactable = !waitForDrag;
        // 拖拽教学时让指针穿过面板，以便拖动面板附近的练习证件。
        continueArea.targetGraphic.raycastTarget = !waitForDrag;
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
