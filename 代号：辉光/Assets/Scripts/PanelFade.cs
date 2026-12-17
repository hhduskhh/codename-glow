using UnityEngine;

// 范本和结算只改变透明度，不拦截原按钮的点击，也不依赖游戏时间。
[RequireComponent(typeof(CanvasGroup))]
public class PanelFade : MonoBehaviour
{
    private CanvasGroup group;
    private const float Duration = 0.14f;

    public static void Play(GameObject panel)
    {
        PanelFade fade = panel.GetComponent<PanelFade>();
        if (fade == null) fade = panel.AddComponent<PanelFade>();
        fade.group = panel.GetComponent<CanvasGroup>();
        fade.group.alpha = 0.12f;
        fade.enabled = true;
    }

    private void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / Duration);
        if (group.alpha >= 1f) enabled = false;
    }
}
