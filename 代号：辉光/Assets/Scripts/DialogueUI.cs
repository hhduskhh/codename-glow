using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject documentHelp;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private Button continueArea;
    [SerializeField] private TMP_Text hintText;

    private DialogueTicket ticket;

    public event Action NextRequested;

    private void Awake()
    {
        ticket = panel.GetComponent<DialogueTicket>();
        if (ticket != null) ticket.Initialize(lineText);
        continueArea.onClick.AddListener(NotifyNext);
    }

    private void OnDestroy()
    {
        continueArea.onClick.RemoveListener(NotifyNext);
    }

    public void ShowLine(DialogueLine line, string visitorName)
    {
        bool canContinue = line.condition == DialogueCondition.Continue;
        if (line.type == "player") speakerText.text = "检查员";
        else if (line.occasion == DialogueOccasion.Tutorial || line.occasion == DialogueOccasion.Audit) speakerText.text = "督察";
        else speakerText.text = visitorName;
        lineText.text = line.text;
        lineText.enableAutoSizing = true;
        lineText.fontSizeMin = 18;
        hintText.text = GetHint(line.condition);
        continueArea.interactable = canContinue;
        continueArea.targetGraphic.raycastTarget = canContinue;
        if (ticket != null) ticket.Show(line.type == "player", canContinue);

        // 桌面操作说明和台词占用同一块底栏，任何对话显示期间都不能叠字。
        documentHelp.SetActive(false);
        panel.SetActive(true);
    }

    private string GetHint(DialogueCondition condition)
    {
        switch (condition)
        {
            case DialogueCondition.DragDocument: return "拖动证件并松开";
            case DialogueCondition.ViewIdentity: return "查看并关闭范本";
            case DialogueCondition.ViewPermit: return "翻到许可证再关闭";
            case DialogueCondition.UseInfrared: return "开启红外";
            case DialogueCondition.Decide: return "请核验并处置";
            default: return "点击对话框继续";
        }
    }

    public void Hide()
    {
        panel.SetActive(false);
        documentHelp.SetActive(true);
    }

    private void NotifyNext()
    {
        NextRequested?.Invoke();
    }
}
