using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MonitorController : MonoBehaviour
{
    [SerializeField] private Button infraredButton;
    // 背景与人物分层，访客离开时只留下空窗口。
    [SerializeField] private Image windowImage;
    [SerializeField] private Image backPortrait;
    [System.Serializable]
    private class BackPose
    {
        public Sprite front;
        public Sprite back;
        [Tooltip("同一人物的宽窄动作可指定统一高度，0 表示沿用监控框尺寸")]
        [Min(0)] public float displayHeight;
        [Tooltip("按监控人物框宽度调整位置，让伸手等不对称动作的身体保持居中")]
        public float horizontalOffset;
    }

    [SerializeField] private BackPose[] backPoses = new BackPose[0];
    private Vector2 backOrigin;
    private Vector2 normalSize;
    private float poseOffset;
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
        backOrigin = backPortrait.rectTransform.anchoredPosition;
        normalSize = backPortrait.rectTransform.sizeDelta;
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
        silhouette.rectTransform.sizeDelta = normalSize;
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

    public void ShowVisitor(VisitorData nextVisitor, Sprite front = null)
    {
        // 即使连续两位都是伪人，也要让玩家重新观察这一位。
        visitor = nextVisitor;
        infrared = false;
        HasScannedVisitor = false;
        ChangePose(front);
    }

    // 只换动作，不重置红外开关和本次检查记录。普通表情沿用角色自己的背影。
    public void ChangePose(Sprite front)
    {
        Sprite back = null;
        float height = 0f;
        poseOffset = 0f;
        if (visitor != null)
        {
            back = visitor.backPlaceholder;
            if (back == null) back = defaultSilhouette;
            foreach (BackPose pose in backPoses)
            {
                if (pose == null || pose.front == null || pose.front != front || pose.back == null) continue;
                back = pose.back;
                height = pose.displayHeight;
                poseOffset = pose.horizontalOffset;
                break;
            }
        }

        // 伸手图横向更宽，按相同高度等比显示，避免收手时人物突然放大。
        Vector2 size = normalSize;
        if (height > 0f && back != null)
        {
            float width = height * back.rect.width / back.rect.height;
            size = new Vector2(width, height);
        }
        SetBackImage(backPortrait, back, size);

        // 红外沿用普通监控的显示高度。全身剪影只显示上半段，按裁切后的比例计算宽度。
        silhouette.preserveAspect = visitor == null || visitor.infraredPlaceholder == null;
        silhouette.sprite = back;
        silhouette.rectTransform.sizeDelta = size;
        silhouette.rectTransform.anchoredPosition = backPortrait.rectTransform.anchoredPosition;
        if (visitor != null && visitor.infraredPlaceholder != null)
        {
            Sprite shape = visitor.infraredPlaceholder;
            float fraction = Mathf.Clamp(visitor.silhouetteHeight, 0.1f, 1f);
            float width = size.y * shape.rect.width / (shape.rect.height * fraction);
            silhouette.sprite = shape;
            silhouette.rectTransform.sizeDelta = new Vector2(width, size.y);
            float shift = (0.5f - visitor.torsoCenter) * width;
            silhouette.rectTransform.anchoredPosition = backOrigin + Vector2.right * shift;
        }
        Refresh();
    }

    private void SetBackImage(Image image, Sprite back, Vector2 size)
    {
        image.sprite = back;
        image.rectTransform.sizeDelta = size;
        image.rectTransform.anchoredPosition = backOrigin + Vector2.right * (poseOffset * size.x);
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

        if (!hasVisitor) return;
        if (!infrared)
        {
            ShowBelongings();
            return;
        }

        // 热源数量由案件决定，同一剪影可以用于不同身份。
        bool showsTwoSources = visitor.isImpostor && visitor.storyVisit?.hidesHeatSignature != true;
        if (portraitInfrared != null && silhouette.sprite != null)
        {
            Vector4 bounds = UnityEngine.Sprites.DataUtility.GetOuterUV(silhouette.sprite);
            // 热区使用半身坐标，横向按实际宽高比校正，避免双热源随宽图拉开。
            float fraction = 1f;
            if (visitor.infraredPlaceholder != null)
            {
                fraction = Mathf.Clamp(visitor.silhouetteHeight, 0.1f, 1f);
                float span = bounds.z - bounds.x;
                float center = bounds.x + visitor.torsoCenter * span;
                float halfWidth = span * 0.5f * silhouette.sprite.rect.height * fraction / silhouette.sprite.rect.width;
                bounds.x = center - halfWidth;
                bounds.z = center + halfWidth;
            }
            portraitInfrared.SetFloat("_TopFraction", fraction);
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
