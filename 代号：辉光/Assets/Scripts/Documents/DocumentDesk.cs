using System;
using UnityEngine;

public class DocumentDesk : MonoBehaviour
{
    [SerializeField] private DocumentButton[] documentSlots;
    [SerializeField] private RectTransform inspectionArea;
    [SerializeField] private DocumentData initialDocument;

    private DocumentView[] documentViews;
    private readonly DocumentData[] singleDocument = new DocumentData[1];

    public event Action DocumentDragged;

    private void Start()
    {
        // 测试切换器和正式工作日都可以先设置桌面。
        if (documentViews == null) ShowDocument(initialDocument);
    }

    private void OnDestroy()
    {
        if (documentViews == null) return;
        foreach (DocumentButton slot in documentSlots)
        {
            if (slot != null) slot.DragCompleted -= NotifyDocumentDragged;
        }
    }

    public void ShowDocument(DocumentData data)
    {
        singleDocument[0] = data;
        ShowDocuments(singleDocument);
    }

    public void ShowDocuments(DocumentData[] documents)
    {
        if (documentSlots == null || inspectionArea == null) return;
        if (documentViews == null) InitializeSlots();

        // 放大后的证件可能暂时在另一层级，所以按槽位引用逐一复位。
        for (int i = 0; i < documentSlots.Length; i++)
        {
            DocumentButton slot = documentSlots[i];
            if (slot == null) continue;
            slot.ResetForVisitor();
            if (documentViews[i] != null) documentViews[i].ClearDisplay();
            slot.gameObject.SetActive(false);
        }

        if (documents == null) return;
        int slotIndex = 0;
        foreach (DocumentData document in documents)
        {
            if (document == null) continue;
            while (slotIndex < documentSlots.Length && documentSlots[slotIndex] == null) slotIndex++;
            if (slotIndex == documentSlots.Length) break;

            if (documentViews[slotIndex] != null) documentViews[slotIndex].ShowDocument(document);
            documentSlots[slotIndex].gameObject.SetActive(true);
            slotIndex++;
        }
    }

    private void InitializeSlots()
    {
        documentViews = new DocumentView[documentSlots.Length];
        for (int i = 0; i < documentSlots.Length; i++)
        {
            DocumentButton slot = documentSlots[i];
            if (slot == null) continue;
            slot.Initialize((RectTransform)transform, inspectionArea);
            documentViews[i] = slot.GetComponent<DocumentView>();
            slot.DragCompleted += NotifyDocumentDragged;
        }
    }

    private void NotifyDocumentDragged()
    {
        DocumentDragged?.Invoke();
    }
}
