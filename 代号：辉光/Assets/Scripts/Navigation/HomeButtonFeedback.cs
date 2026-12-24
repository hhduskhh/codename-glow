using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// 家中按钮的可见正面反馈，不参与业务点击或修改命中区域。
public sealed class HomeButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    private enum Phase { Normal, Hover, Pressed }

    private const float TransitionSeconds = .15f;

    private Button button;
    private RectTransform visual;
    private Image rim;
    private RawImage surface;
    private Image bevel;
    private TMP_Text label;
    private Color baseRim, baseSurface, baseBevel, baseLabel;
    private Color startRim, startSurface, startBevel, startLabel;
    private Color targetRim, targetSurface, targetBevel, targetLabel;
    private float startScale, targetScale, elapsed;
    private bool dark, hovered, pressed;
    private Phase currentPhase;

    public void Initialize(Button owner, RectTransform face, Image border, RawImage paper, Image shine,
        TMP_Text text, bool darkButton)
    {
        button = owner;
        visual = face;
        rim = border;
        surface = paper;
        bevel = shine;
        label = text;
        dark = darkButton;
        baseRim = rim.color;
        baseSurface = surface.color;
        baseBevel = bevel.color;
        baseLabel = label.color;
        ResetFeedback();
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = button.IsInteractable(); }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !button.IsInteractable()) return;
        hovered = pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) pressed = false;
    }

    private void Update()
    {
        if (button == null) return;
        // 包括父账本CanvasGroup被商店禁用的情况，禁用时不保留旧悬停颜色。
        if (!button.IsInteractable())
        {
            ResetFeedback();
            return;
        }

        Phase nextPhase = hovered ? (pressed ? Phase.Pressed : Phase.Hover) : Phase.Normal;
        if (nextPhase != currentPhase) BeginTransition(nextPhase);
        if (elapsed >= TransitionSeconds) return;

        elapsed = Mathf.Min(TransitionSeconds, elapsed + Time.unscaledDeltaTime);
        float t = Mathf.SmoothStep(0f, 1f, elapsed / TransitionSeconds);
        rim.color = Color.Lerp(startRim, targetRim, t);
        surface.color = Color.Lerp(startSurface, targetSurface, t);
        bevel.color = Color.Lerp(startBevel, targetBevel, t);
        label.color = Color.Lerp(startLabel, targetLabel, t);
        visual.localScale = new Vector3(Mathf.Lerp(startScale, targetScale, t),
            Mathf.Lerp(startScale, targetScale, t), 1f);
    }

    private void BeginTransition(Phase phase)
    {
        currentPhase = phase;
        elapsed = 0f;
        startRim = rim.color;
        startSurface = surface.color;
        startBevel = bevel.color;
        startLabel = label.color;
        startScale = visual.localScale.x;

        targetRim = baseRim;
        targetSurface = baseSurface;
        targetBevel = baseBevel;
        targetLabel = baseLabel;
        targetScale = 1f;
        if (phase == Phase.Hover)
        {
            targetRim = new Color32(188, 141, 75, 255);
            targetSurface = dark ? new Color32(112, 116, 66, 255) : new Color32(246, 215, 160, 255);
            targetBevel = new Color32(255, 229, 166, 255);
            if (dark) targetLabel = new Color32(255, 239, 203, 255);
            targetScale = 1.01f;
        }
        else if (phase == Phase.Pressed)
        {
            targetRim = new Color32(126, 91, 47, 255);
            targetSurface = dark ? new Color32(65, 66, 40, 255) : new Color32(190, 147, 93, 255);
            targetBevel = new Color32(172, 133, 73, 255);
            targetScale = .97f;
        }
    }

    private void OnDisable() { if (button != null) ResetFeedback(); }

    private void ResetFeedback()
    {
        hovered = pressed = false;
        currentPhase = Phase.Normal;
        elapsed = TransitionSeconds;
        visual.localScale = Vector3.one;
        rim.color = baseRim;
        surface.color = baseSurface;
        bevel.color = baseBevel;
        label.color = baseLabel;
    }
}
