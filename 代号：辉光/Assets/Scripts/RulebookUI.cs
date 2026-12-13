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
    [SerializeField] private Button nextPageButton;
    private bool showingPermit;
    // 翻回身份证页再关闭时，仍然算本次已查看许可证。
    private bool hasViewedPermit;
    public event System.Action<bool> PageClosed;

    public void Configure(DocumentRules dayRules)
    {
        rules = dayRules;
        if (nextPageButton != null) nextPageButton.gameObject.SetActive(rules.inspectEntryPermits);
    }

    public void TogglePage()
    {
        if (!isOpen || !rules.inspectEntryPermits) return;
        showingPermit = !showingPermit;
        if (showingPermit) hasViewedPermit = true;
        if (showingPermit) sampleView.ShowPermitSample(rules);
        else sampleView.ShowFormatSample(rules);
    }

    private void Awake()
    {
        if (nextPageButton != null) nextPageButton.onClick.AddListener(TogglePage);
        if (openButton != null) openButton.onClick.AddListener(Open);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (rulebookPanel != null) rulebookPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (nextPageButton != null) nextPageButton.onClick.RemoveListener(TogglePage);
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
        showingPermit = false;
        hasViewedPermit = false;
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
        PageClosed?.Invoke(hasViewedPermit);
    }

    // 收班后不再让键盘焦点从结算页切换到桌上的范本。
    public void FinishDay()
    {
        Close();
        openButton.interactable = false;
    }

    private void OnDisable() { Close(); }
}
