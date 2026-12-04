using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RulebookUI : MonoBehaviour
{
    [SerializeField] private GameObject rulebookPanel;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private DocumentView sampleView;
    [SerializeField] private DocumentRules rules;
    [SerializeField] private CanvasGroup decisionButtons;
    private bool savedInteractable;
    private bool isOpen;

    private void Awake()
    {
        if (openButton != null) openButton.onClick.AddListener(Open);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (rulebookPanel != null) rulebookPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (openButton != null) openButton.onClick.RemoveListener(Open);
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
    }

    public void Open()
    {
        if (rulebookPanel == null || isOpen) return;
        if (rules != null)
        {
            if (sampleView != null) sampleView.ShowFormatSample(rules);
        }
        isOpen = true;
        if (decisionButtons != null)
        {
            savedInteractable = decisionButtons.interactable;
            decisionButtons.interactable = false;
        }
        rulebookPanel.SetActive(true);
        rulebookPanel.transform.SetAsLastSibling();
        // 转移键盘焦点，防止回车误触背后的处置按钮。
        if (EventSystem.current != null && closeButton != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        if (rulebookPanel != null) rulebookPanel.SetActive(false);
        if (decisionButtons != null) decisionButtons.interactable = savedInteractable;
        if (EventSystem.current != null && openButton != null)
            EventSystem.current.SetSelectedGameObject(openButton.gameObject);
    }

    private void OnDisable() { Close(); }
}
