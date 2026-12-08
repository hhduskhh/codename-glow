using UnityEngine;
using UnityEngine.UI;

public class VisitorView : MonoBehaviour
{
    [SerializeField] private Image visitorImage;

    public void ShowVisitor(VisitorData visitor)
    {
        visitorImage.sprite = visitor.appearance;
        visitorImage.preserveAspect = true;
        visitorImage.enabled = visitor.appearance != null;
    }

    public void HideVisitor()
    {
        visitorImage.enabled = false;
        visitorImage.sprite = null;
    }
}
