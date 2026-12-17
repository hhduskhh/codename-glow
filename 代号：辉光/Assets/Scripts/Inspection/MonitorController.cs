using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MonitorController : MonoBehaviour
{
    [SerializeField] private Button infraredButton;
    // 背景与人物分层，访客离开时只留下空窗口。
    [SerializeField] private Image windowImage;
    [SerializeField] private Image backPortrait;
    [SerializeField] private Image silhouette;
    [SerializeField] private TMP_Text screenLabel;
    [SerializeField] private Sprite defaultSilhouette;
    [SerializeField] private RawImage infraredLamp;
    private VisitorData visitor;
    private bool infraredEnabled;
    private bool infrared;
    public event System.Action InfraredEnabled;

    private void Awake() { infraredButton.onClick.AddListener(ToggleInfrared); }
    private void OnDestroy() { infraredButton.onClick.RemoveListener(ToggleInfrared); }

    public void Configure(bool enabledForDay)
    {
        infraredEnabled = enabledForDay;
        ShowVisitor(null);
    }

    public void ShowVisitor(VisitorData nextVisitor)
    {
        // 即使连续两位都是伪人，也要让玩家重新观察这一位。
        visitor = nextVisitor;
        infrared = false;
        Refresh();
    }

    private void ToggleInfrared()
    {
        if (!infraredEnabled || visitor == null) return;
        infrared = !infrared;
        Refresh();
        if (infrared) InfraredEnabled?.Invoke();
    }

    private void Refresh()
    {
        bool hasVisitor = visitor != null;
        infraredButton.interactable = infraredEnabled && hasVisitor;

        if (infraredLamp != null)
        {
            Color32 lamp = new Color32(107, 112, 107, 255);
            if (infraredButton.interactable) lamp = new Color32(234, 197, 133, 255);
            if (infrared) lamp = new Color32(255, 111, 59, 255);
            infraredLamp.color = lamp;
        }

        // 普通画面居中显示背影，红外画面沿用左侧人像、右侧线索的布局。
        windowImage.enabled = !infrared;
        backPortrait.enabled = hasVisitor && !infrared;
        silhouette.enabled = infrared;
        screenLabel.text = string.Empty;

        if (!hasVisitor)
        {
            backPortrait.sprite = null;
            silhouette.sprite = null;
            return;
        }

        backPortrait.sprite = visitor.backPlaceholder;
        if (backPortrait.sprite == null) backPortrait.sprite = defaultSilhouette;
        if (!infrared) return;

        // 没有专用红外姿势时，用这位访客的背影，避免切换后变成其他人。
        silhouette.sprite = visitor.infraredPlaceholder;
        if (silhouette.sprite == null) silhouette.sprite = backPortrait.sprite;
        screenLabel.text = "红外示意";
        if (visitor.isImpostor) screenLabel.text += "\n胸腔有两处心脏热源";
    }
}
