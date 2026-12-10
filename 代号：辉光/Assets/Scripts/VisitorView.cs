using UnityEngine;
using UnityEngine.UI;

public class VisitorView : MonoBehaviour
{
    [SerializeField] private Image visitorImage;

    [SerializeField] private MonitorController monitor;

    public void ConfigureMonitor(bool enableInfrared)
    {
        if (monitor != null) monitor.Configure(enableInfrared);
    }

    public void ShowVisitor(VisitorData visitor)
    {
        visitorImage.sprite = visitor.frontPortrait != null ? visitor.frontPortrait : visitor.appearance;
        if (monitor != null) monitor.ShowVisitor(visitor);
        visitorImage.preserveAspect = true;
        visitorImage.enabled = visitorImage.sprite != null;
    }

    public void HideVisitor()
    {
        if (monitor != null) monitor.ShowVisitor(null);
        visitorImage.enabled = false;
        visitorImage.sprite = null;
    }
}
