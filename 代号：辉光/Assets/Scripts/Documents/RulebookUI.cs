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
    private bool isOpen;
    [SerializeField] private Button nextPageButton;
    private bool showingPermit;
    // 翻回身份证页再关闭时，仍然算本次已查看许可证。
    private bool hasViewedPermit;
    public event System.Action<bool> PageClosed;

    public void Configure(DocumentRules dayRules)
    {
        rules = dayRules;
        // 第一天只有一页，把关闭按钮移到书页中央。
        RectTransform close = closeButton.GetComponent<RectTransform>();
        float center = 355f;
        if (rules.inspectEntryPermits) center = 180.5f;
        close.anchoredPosition = new Vector2(center, close.anchoredPosition.y);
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
        // 范本只供对照。处置按钮的可用状态始终由 InspectionController 管理。
        rulebookPanel.SetActive(true);
        PanelFade.Play(rulebookPanel);
        rulebookPanel.transform.SetAsLastSibling();
        // 打开时先选中关闭按钮，避免回车误触上一次选择的处置。
        if (EventSystem.current != null && closeButton != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        if (rulebookPanel != null) rulebookPanel.SetActive(false);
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
