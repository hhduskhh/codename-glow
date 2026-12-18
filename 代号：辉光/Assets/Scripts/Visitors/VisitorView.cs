using UnityEngine;
using UnityEngine.UI;

public class VisitorView : MonoBehaviour
{
    [SerializeField] private Image visitorImage;
    [SerializeField] private DialogueTicket ticket;

    [SerializeField] private MonitorController monitor;

    public void ConfigureMonitor(bool enableInfrared)
    {
        if (monitor != null) monitor.Configure(enableInfrared);
    }

    public void ShowVisitor(VisitorData visitor)
    {
        Sprite portrait = visitor.frontPortrait;
        if (portrait == null) portrait = visitor.appearance;
        visitorImage.enabled = portrait != null;
        if (portrait == null) visitorImage.sprite = null;
        else ChangePose(portrait);
        if (monitor != null) monitor.ShowVisitor(visitor);
    }

    // 只换窗口动作。背影、红外开关和证件照始终属于同一位访客。
    public void ChangePose(Sprite portrait)
    {
        if (portrait == null) return;
        if (ticket != null) ticket.FrameWindowPortrait(portrait);
        else visitorImage.sprite = portrait;
    }

    public void HideVisitor()
    {
        if (monitor != null) monitor.ShowVisitor(null);
        visitorImage.enabled = false;
        visitorImage.sprite = null;
    }
}
