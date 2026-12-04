using UnityEngine;
using UnityEngine.UI;

// 挂在 EditorOnly 测试物件上；打包时随测试按钮一起剔除，不承担正式访客流程。
public class StageOnePreview : MonoBehaviour
{
    [SerializeField] private VisitorData[] testVisitors;
    [SerializeField] private int initialVisitorIndex;
    [SerializeField] private DocumentDesk documentDesk;
    [SerializeField] private Image visitorPhoto;
    [SerializeField] private Button nextButton;
    private int currentIndex;

    private void Start()
    {
        if (nextButton != null) nextButton.onClick.AddListener(ShowNextVisitor);
        ShowVisitor(initialVisitorIndex);
    }

    private void OnDestroy()
    {
        if (nextButton != null) nextButton.onClick.RemoveListener(ShowNextVisitor);
    }

    public void ShowNextVisitor()
    {
        if (testVisitors == null || testVisitors.Length == 0) return;
        ShowVisitor((currentIndex + 1) % testVisitors.Length);
    }

    public void ShowVisitor(int index)
    {
        if (testVisitors == null || index < 0 || index >= testVisitors.Length) return;
        currentIndex = index;
        VisitorData visitor = testVisitors[index];
        if (documentDesk != null)
        {
            DocumentData document = null;
            if (visitor != null) document = visitor.identityCard;
            documentDesk.ShowDocument(document);
        }
        Sprite appearance = null;
        if (visitor != null) appearance = visitor.appearance;
        ShowVisitorPhoto(visitorPhoto, appearance);
    }

    // 只更新检查窗口里的访客本人，照片核对由玩家直接观察。
    private void ShowVisitorPhoto(Image target, Sprite appearance)
    {
        if (target == null) return;
        target.sprite = appearance;
        target.enabled = appearance != null;
    }
}
