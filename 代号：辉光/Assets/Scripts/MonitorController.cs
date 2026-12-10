using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MonitorController : MonoBehaviour
{
    [SerializeField] private Button infraredButton;
    [SerializeField] private Image silhouette;
    [SerializeField] private TMP_Text screenLabel;
    [SerializeField] private Sprite defaultSilhouette;
    [SerializeField] private TMP_Text decisionHint;
    private VisitorData visitor;
    private bool infraredEnabled;
    private bool infrared;

    private void Awake() { infraredButton.onClick.AddListener(ToggleInfrared); }
    private void OnDestroy() { infraredButton.onClick.RemoveListener(ToggleInfrared); }

    public void Configure(bool enabledForDay)
    {
        infraredEnabled = enabledForDay;
        if (enabledForDay && decisionHint != null)
            decisionHint.text = "证件违规拒绝，身体异常上报\n放行、拒绝或上报后结束核验";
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
    }

    private void Refresh()
    {
        infraredButton.interactable = infraredEnabled && visitor != null;
        silhouette.enabled = visitor != null;
        silhouette.sprite = null;
        if (visitor == null)
        {
            screenLabel.text = "监控待机";
            return;
        }
        Sprite view = infrared ? visitor.infraredPlaceholder : visitor.backPlaceholder;
        silhouette.sprite = view != null ? view : defaultSilhouette;
        silhouette.color = infrared ? new Color(1f, 0.56f, 0.2f) : Color.gray;
        screenLabel.text = infrared ? "红外示意" : "背面示意";
        // 占位层呈现一个可观察的身体特征，身份和处置结论留到收班。
        if (infrared && visitor.isImpostor) screenLabel.text += "\n胸腔有两处心脏热源";
    }
}
