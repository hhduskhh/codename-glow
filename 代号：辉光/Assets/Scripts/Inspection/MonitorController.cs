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
    private bool showArmsClues;
    private bool showCargo;
    public bool HasScannedVisitor { get; private set; }
    public event System.Action InfraredEnabled;

    private Material windowInfrared;
    private Material portraitInfrared;
    private Material normalWindow;

    private void Awake()
    {
        infraredButton.onClick.AddListener(ToggleInfrared);
        normalWindow = windowImage.material;
        Shader shader = Resources.Load<Shader>("Infrared");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogError("红外着色器不可用，保留文字线索。", this);
            return;
        }

        // 窗口和人物共用调色逻辑，只有人物材质需要计算热源。
        windowInfrared = new Material(shader);
        portraitInfrared = new Material(shader);
        portraitInfrared.SetFloat("_IsPortrait", 1f);
        silhouette.material = portraitInfrared;
        silhouette.color = Color.white;
        silhouette.rectTransform.anchorMin = backPortrait.rectTransform.anchorMin;
        silhouette.rectTransform.anchorMax = backPortrait.rectTransform.anchorMax;
        silhouette.rectTransform.pivot = backPortrait.rectTransform.pivot;
        silhouette.rectTransform.anchoredPosition = backPortrait.rectTransform.anchoredPosition;
        silhouette.rectTransform.sizeDelta = new Vector2(285f, 232f);
        screenLabel.rectTransform.anchoredPosition = new Vector2(0f, 108f);
        screenLabel.fontSize = 19f;
        screenLabel.color = new Color32(213, 204, 158, 255);
    }

    private void OnDestroy()
    {
        infraredButton.onClick.RemoveListener(ToggleInfrared);
        Destroy(windowInfrared);
        Destroy(portraitInfrared);
    }

    public void Configure(bool enabledForDay, bool showArmsClues = false, bool showCargo = false)
    {
        infraredEnabled = enabledForDay;
        this.showArmsClues = showArmsClues;
        this.showCargo = showCargo;
        ShowVisitor(null);
    }

    public void ShowVisitor(VisitorData nextVisitor)
    {
        // 即使连续两位都是伪人，也要让玩家重新观察这一位。
        visitor = nextVisitor;
        infrared = false;
        HasScannedVisitor = false;
        Refresh();
    }

    private void ToggleInfrared()
    {
        if (!infraredEnabled || visitor == null) return;
        infrared = !infrared;
        Refresh();
        if (infrared)
        {
            HasScannedVisitor = true;
            InfraredEnabled?.Invoke();
        }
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

        windowImage.material = normalWindow;
        if (infrared && windowInfrared != null) windowImage.material = windowInfrared;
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
        if (!infrared)
        {
            ShowBelongings();
            return;
        }

        // 专用姿势中有全身正面图，统一使用背影让胸口与热源的位置对应。
        bool showsTwoSources = visitor.isImpostor && visitor.storyVisit?.hidesHeatSignature != true;
        silhouette.sprite = backPortrait.sprite;
        if (portraitInfrared != null && silhouette.sprite != null)
        {
            Vector4 bounds = UnityEngine.Sprites.DataUtility.GetOuterUV(silhouette.sprite);
            portraitInfrared.SetVector("_SpriteUV", bounds);
            float impostor = 0f;
            if (showsTwoSources) impostor = 1f;
            portraitInfrared.SetFloat("_IsImpostor", impostor);
        }

        screenLabel.text = "红外";
        if (showsTwoSources) screenLabel.text += "   两处热源";
        if (showArmsClues && visitor.itemVisibility == ItemVisibility.Hidden)
            screenLabel.text += "\n夹层：" + visitor.controlledItem;
        else ShowBelongings();
    }

    private void ShowBelongings()
    {
        string cargo = "";
        if (showCargo && visitor.luggageType == LuggageType.BulkCargo)
        {
            string container = "货箱：";
            if (!string.IsNullOrEmpty(visitor.storyVisit?.cargoDescription)) container = "包裹：";
            cargo = container + visitor.cargoName + " ×" + visitor.cargoQuantity;
        }
        else if (visitor.luggageType == LuggageType.Personal) cargo = "随身小包";
        string item = "";
        if (showArmsClues && visitor.itemVisibility == ItemVisibility.Visible)
            item = "外露：" + visitor.controlledItem;
        string belongings = cargo;
        if (item.Length > 0)
        {
            if (belongings.Length > 0) belongings += "　";
            belongings += item;
        }
        if (belongings.Length == 0) return;
        if (screenLabel.text.Length > 0) screenLabel.text += "\n";
        screenLabel.text += belongings;
    }
}
