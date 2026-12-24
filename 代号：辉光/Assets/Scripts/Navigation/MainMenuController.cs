using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "CheckPoint";
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Button startButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private RectTransform mainPage;
    // 原画默认选中“开始”，切到“选项”时才显示第二种高亮。
    [SerializeField] private RawImage optionsHighlight;
    [SerializeField] private RawImage[] dust;

    private Toggle fastModeToggle;
    private TMPro.TMP_Text fastModeState;
    private AudioSource speaker;
    private AudioClip tick;
    private GameObject selection;

    private void Start()
    {
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        BuildFastModeOption();
        optionsPanel.SetActive(false);
        speaker = GetComponent<AudioSource>();
        tick = CreateTick();
        Select(startButton.gameObject);
    }

    // 用很短的衰减音模拟终端按键。只生成一次，音量由原有的全局滑块控制。
    private AudioClip CreateTick()
    {
        const int rate = 22050;
        float[] samples = new float[1102];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            samples[i] = Mathf.Sin(t * 880f * 2f * Mathf.PI) * Mathf.Exp(-105f * t) * 0.085f;
        }
        AudioClip clip = AudioClip.Create("Terminal", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (tick != null) Destroy(tick);
    }

    private void Select(GameObject target)
    {
        EventSystem.current.SetSelectedGameObject(target);
        selection = target;
    }

    // 鼠标悬停和方向键使用同一套 EventSystem 焦点。
    public void Hover(Button button)
    {
        if (StoryTransition.Current != null || button == null || optionsPanel.activeSelf) return;
        EventSystem events = EventSystem.current;
        // 过场启动时旧事件系统已关闭，忽略同一次鼠标释放产生的剩余悬停回调。
        if (events == null || events.currentSelectedGameObject == button.gameObject) return;
        events.SetSelectedGameObject(button.gameObject);
    }

    private void Update()
    {
        if (StoryTransition.Current != null) return;
        float time = Time.unscaledTime;
        Drift(time);
        if (optionsPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) CloseOptions();
            return;
        }

        GameObject current = EventSystem.current.currentSelectedGameObject;
        // 点到背景时保留上一次的选中项，回车仍然可用。
        if (current == null) Select(selection);
        else if (current != selection)
        {
            selection = current;
            speaker.PlayOneShot(tick);
        }
        optionsHighlight.enabled = selection == optionsButton.gameObject;
    }

    private void Drift(float time)
    {
        for (int i = 0; i < dust.Length; i++)
        {
            float phase = Mathf.Repeat(i * 0.37f + time * (0.024f + i * 0.001f), 1f);
            float x = (i * 397 % 1400) - 700 + 22f * Mathf.Sin(time * 0.3f + i);
            dust[i].rectTransform.anchoredPosition = new Vector2(x, 390f * phase - 92f);
            dust[i].color = new Color(1f, 0.78f, 0.42f, 0.32f * Mathf.Sin(phase * Mathf.PI));
        }
    }

    public void StartGame()
    {
        GameAudio.PlayStart();
        WorkdayProgress.NewGame();
        StoryTransition.Play(true, gameSceneName);
    }

    public void OpenOptions()
    {
        mainPage.gameObject.SetActive(false);
        optionsPanel.SetActive(true);
        Select(volumeSlider.gameObject);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
        mainPage.gameObject.SetActive(true);
        Select(optionsButton.gameObject);
        optionsHighlight.enabled = true;
    }


    // 复用原选项的字体与配色，只扩展选项面板，不改主菜单布局。
    private void BuildFastModeOption()
    {
        RectTransform content = (RectTransform)volumeSlider.transform.parent;
        TMPro.TMP_Text sample = content.Find("VolumeLabel").GetComponent<TMPro.TMP_Text>();
        Button back = content.Find("BackButton").GetComponent<Button>();
        content.sizeDelta = new Vector2(content.sizeDelta.x, 435);
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, -263);
        ((RectTransform)content.Find("Heading")).anchoredPosition = new Vector2(0, 157);
        sample.rectTransform.anchoredPosition = new Vector2(0, 84);
        ((RectTransform)volumeSlider.transform).anchoredPosition = new Vector2(0, 26);
        ((RectTransform)back.transform).anchoredPosition = new Vector2(0, -156);

        TMPro.TMP_Text label = CreateOptionLabel(sample, content, "FastModeLabel",
            "快速模式", new Vector2(-79, -38), new Vector2(230, 42), 32);
        label.alignment = TMPro.TextAlignmentOptions.Left;
        TMPro.TMP_Text help = CreateOptionLabel(sample, content, "FastModeHint",
            "跳过剧情，保留手动核验", new Vector2(0, -88), new Vector2(430, 36), 23);
        help.color = new Color32(214, 199, 166, 255);

        GameObject root = new GameObject("FastModeToggle", typeof(RectTransform), typeof(Image), typeof(Toggle));
        RectTransform rect = (RectTransform)root.transform;
        rect.SetParent(content, false);
        rect.anchoredPosition = new Vector2(129, -38);
        rect.sizeDelta = new Vector2(123, 47);
        Image background = root.GetComponent<Image>();
        background.color = new Color32(93, 77, 45, 255);

        Image box = new GameObject("CheckBox", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        box.rectTransform.SetParent(rect, false);
        box.rectTransform.anchoredPosition = new Vector2(-30, 0);
        box.rectTransform.sizeDelta = new Vector2(26, 26);
        box.color = new Color32(29, 27, 20, 255);
        box.raycastTarget = false;
        Image mark = new GameObject("CheckMark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        mark.rectTransform.SetParent(box.rectTransform, false);
        mark.rectTransform.sizeDelta = new Vector2(16, 16);
        mark.color = sample.color;
        mark.raycastTarget = false;

        fastModeState = CreateOptionLabel(sample, rect, "FastModeState",
            "关", new Vector2(20, 0), new Vector2(56, 40), 28);
        fastModeToggle = root.GetComponent<Toggle>();
        fastModeToggle.targetGraphic = background;
        fastModeToggle.graphic = mark;
        fastModeToggle.SetIsOnWithoutNotify(FastMode.Enabled);
        SetFastMode(FastMode.Enabled);
        fastModeToggle.onValueChanged.AddListener(SetFastMode);

        // 保留原本的键盘操作，让音量、快速模式、返回可以依次选中。
        Navigation sliderNav = volumeSlider.navigation;
        sliderNav.selectOnDown = fastModeToggle;
        volumeSlider.navigation = sliderNav;
        Navigation backNav = back.navigation;
        backNav.selectOnUp = fastModeToggle;
        back.navigation = backNav;
        Navigation toggleNav = new Navigation();
        toggleNav.mode = Navigation.Mode.Explicit;
        toggleNav.selectOnUp = volumeSlider;
        toggleNav.selectOnDown = back;
        fastModeToggle.navigation = toggleNav;
    }

    private TMPro.TMP_Text CreateOptionLabel(TMPro.TMP_Text sample, RectTransform parent, string name,
        string value, Vector2 position, Vector2 size, float fontSize)
    {
        TMPro.TMP_Text label = Instantiate(sample, parent);
        label.name = name;
        label.text = value;
        label.fontSize = fontSize;
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = size;
        label.raycastTarget = false;
        return label;
    }

    public void SetFastMode(bool enabled)
    {
        FastMode.Enabled = enabled;
        fastModeState.text = enabled ? "开" : "关";
    }

    public void SetVolume(float volume)
    {
        AudioListener.volume = volume;
    }
}


// 仅保留本次游戏会话的设置；重开程序默认关闭，跨天和重试不丢失。
public static class FastMode
{
    public static bool Enabled { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Enabled = false;
    }
}
