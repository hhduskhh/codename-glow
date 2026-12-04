using UnityEngine;

public class DocumentDesk : MonoBehaviour
{
    [SerializeField] private DocumentButton documentTemplate;
    [SerializeField] private RectTransform inspectionArea;
    [SerializeField] private DocumentData initialDocument;
    private DocumentView documentView;
    private bool isInitialized;

    private void Start()
    {
        // 测试切换器可能先选择材料，避免 Start 再覆盖它。
        if (!isInitialized) ShowDocument(initialDocument);
    }

    public void ShowDocument(DocumentData data)
    {
        if (documentTemplate == null || inspectionArea == null) return;
        if (!isInitialized)
        {
            documentTemplate.Initialize((RectTransform)transform, inspectionArea);
            documentView = documentTemplate.GetComponent<DocumentView>();
            isInitialized = true;
        }
        // 先归还上一张，恢复桌面位置和缩放；缺证件时隐藏整张卡片。
        documentTemplate.ReturnToDesk();
        if (documentView != null) documentView.ShowDocument(data);
        documentTemplate.gameObject.SetActive(data != null);
    }
}
