using System.Collections.Generic;
using TMPro;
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
    private readonly List<DocumentType> pages = new List<DocumentType>();
    private int page;
    // 翻回身份证页再关闭时，仍然算本次已查看许可证。
    private bool hasViewedPermit;
    public event System.Action<bool> PageClosed;

    public void Configure(DocumentRules dayRules)
    {
        rules = dayRules;
        pages.Clear();
        pages.Add(DocumentType.IdentityCard);
        if (rules.inspectEntryPermits) pages.Add(DocumentType.EntryPermit);
        if (rules.inspectCargo) pages.Add(DocumentType.CargoPermit);
        if (rules.inspectQuarantine) pages.Add(DocumentType.QuarantineCertificate);
        if (rules.inspectArms) pages.Add(DocumentType.ArmsPermit);
        // 第一天只有一页，把关闭按钮移到书页中央。
        RectTransform close = closeButton.GetComponent<RectTransform>();
        float center = 355f;
        if (rules.inspectEntryPermits) center = 180.5f;
        close.anchoredPosition = new Vector2(center, close.anchoredPosition.y);
        if (nextPageButton != null) nextPageButton.gameObject.SetActive(rules.inspectEntryPermits);
    }

    public void TogglePage()
    {
        if (!isOpen || pages.Count < 2) return;
        page = (page + 1) % pages.Count;
        ShowPage();
    }

    private void ShowPage()
    {
        DocumentType type = pages[page];
        if (type == DocumentType.IdentityCard) sampleView.ShowFormatSample(rules);
        else if (type == DocumentType.EntryPermit)
        {
            hasViewedPermit = true;
            sampleView.ShowPermitSample(rules);
        }
        else sampleView.ShowSpecialSample(type, rules);

        if (nextPageButton != null && pages.Count > 1)
        {
            TMP_Text label = nextPageButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = $"翻页  {page + 1}/{pages.Count}";
        }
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
        hasViewedPermit = false;
        page = 0;
        if (sampleView != null && pages.Count > 0) ShowPage();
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
