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

    private AudioSource speaker;
    private AudioClip tick;
    private GameObject selection;

    private void Start()
    {
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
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
        if (optionsPanel.activeSelf || EventSystem.current.currentSelectedGameObject == button.gameObject) return;
        EventSystem.current.SetSelectedGameObject(button.gameObject);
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

    public void SetVolume(float volume)
    {
        AudioListener.volume = volume;
    }
}
