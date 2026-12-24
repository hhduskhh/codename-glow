using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class AttackSettings
{
    [Header("恢复原貌和突进（秒）")]
    [Min(0)] public float revealSeconds = 0.5f;
    [Min(0.01f)] public float rushSeconds = 0.15f;
    [Tooltip("脸部中心在整张立绘中的位置，从左下角开始计算")]
    public Vector2 faceCenter = new Vector2(0.50f, 0.899f);
    [Range(0.03f, 0.5f)] public float faceHeight = 0.10f;
    [Header("贴脸和干扰")]
    [Min(0.1f)] public float shakeSeconds = 0.95f;
    [Range(0, 0.08f)] public float shakeAmount = 0.026f;
    [Range(0, 2)] public int flashes = 2;
    [Range(0, 1)] public float flashOpacity = 0.72f;
    [Min(0)] public float blackSeconds = 0.6f;
    [Min(0.01f)] public float fadeSeconds = 0.8f;

    [Header("音效留空时使用 Resources/Attack 下的同名文件")]
    public Sound reveal = new Sound(0.32f);
    public Sound rush = new Sound(0.25f);
    public Sound pull = new Sound(0.85f);
    public Sound laugh = new Sound(0.45f);
    public Sound cry = new Sound(0.41f);
    public Sound hit = new Sound(0.40f);
    public Sound growl = new Sound(0.29f);
    public Sound glitch = new Sound(0.24f);
    public Sound fall = new Sound(0.35f);
    public Sound noise = new Sound(0.18f);

    [System.Serializable]
    public class Sound
    {
        public AudioClip clip;
        [Range(0, 1)] public float volume;
        public Sound(float level) { volume = level; }

        public void Load(string name)
        {
            if (clip == null) clip = Resources.Load<AudioClip>("Attack/" + name);
        }
    }

    public void LoadSounds()
    {
        reveal.Load("Reveal");
        rush.Load("Rush");
        cry.Load("Cry");
        hit.Load("Hit");
        growl.Load("Growl");
        glitch.Load("Glitch");
        fall.Load("Fall");
        noise.Load("Noise");
    }
}

// 演出使用独立的屏幕画布，脱离检查窗口遮罩，也不改变原场景的布局。
public class AttackSequence : MonoBehaviour
{
    private AttackSettings settings;
    private AudioSource effects;
    private RawImage shade;
    private RawImage interference;
    private RawImage ending;
    private Image face;
    private Vector2 faceCenter;
    private float faceHeight;
    private EventSystem input;
    private bool navigation;

    private static AttackSequence Create(AttackSettings settings)
    {
        GameObject root = new GameObject("Attack", typeof(Canvas), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        AttackSequence sequence = root.AddComponent<AttackSequence>();
        sequence.settings = settings;
        return sequence;
    }

    public static void PlayAtHome(Button sample)
    {
        AttackSequence sequence = Create(new AttackSettings());
        sequence.StartCoroutine(sequence.Perform(null, null, sample));
    }

    public static void Play(AttackSettings settings, Image portrait, StoryVisit visit, Button sample)
    {
        AttackSequence sequence = Create(settings);
        // 每位访客的脸在图上的位置不同。只给本次演出取值，避免改动共用参数。
        sequence.faceCenter = settings.faceCenter;
        sequence.faceHeight = settings.faceHeight;
        if (visit.attackFaceHeight > 0f)
        {
            sequence.faceCenter = visit.attackFaceCenter;
            sequence.faceHeight = visit.attackFaceHeight;
        }
        sequence.StartCoroutine(sequence.Perform(portrait, visit, sample));
    }

    private RawImage Layer(string name, Color color)
    {
        RawImage image = new GameObject(name, typeof(RawImage)).GetComponent<RawImage>();
        RectTransform rect = image.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        image.color = color;
        return image;
    }

    private void PlaySound(AttackSettings.Sound sound)
    {
        if (sound.clip != null) effects.PlayOneShot(sound.clip, sound.volume);
    }

    private IEnumerator Perform(Image portrait, StoryVisit visit, Button sample)
    {
        // 透明遮罩拦截鼠标，关闭键盘导航，原按钮保持原来的颜色。
        input = EventSystem.current;
        if (input != null)
        {
            navigation = input.sendNavigationEvents;
            input.SetSelectedGameObject(null);
            input.sendNavigationEvents = false;
        }
        shade = Layer("Shade", Color.clear);
        effects = gameObject.AddComponent<AudioSource>();
        settings.LoadSounds();
        Texture noise = Resources.Load<Texture2D>("Attack/Static");
        Texture end = Resources.Load<Texture2D>("Attack/End");

        // 快速模式仍进入原失败界面，保留玩家主动重试，不跳过失败判定。
        if (FastMode.Enabled)
        {
            shade.color = Color.black;
            if (GameAudio.Instance != null) GameAudio.Instance.SetMusicLevel(0f);
            yield return FadeEnding(end);
            ShowRestart(sample);
            yield break;
        }

        // 家中没有检查窗，直接切黑，复用死亡画面和重开当天按钮。
        if (portrait == null)
        {
            shade.color = Color.black;
            if (GameAudio.Instance != null) GameAudio.Instance.SetMusicLevel(0f);
            PlaySound(settings.hit);
            yield return new WaitForSecondsRealtime(settings.blackSeconds);
            yield return FadeEnding(end);
            ShowRestart(sample);
            yield break;
        }

        if (visit.useLaughInsteadOfScream) settings.laugh.Load("FrogLaugh");
        if (visit.pullScreenBeforeAttack) yield return PullScreen(portrait);
        else if (visit.attackPortrait != null) yield return Reveal();
        if (GameAudio.Instance != null) GameAudio.Instance.SetMusicLevel(0f);
        // 笑声单独播放，黑屏时停止撞击声和干扰声不会截断第一轮笑声。
        bool laugh = visit.useLaughInsteadOfScream && settings.laugh.clip != null;
        if (laugh)
        {
            AudioSource voice = gameObject.AddComponent<AudioSource>();
            voice.PlayOneShot(settings.laugh.clip, settings.laugh.volume);
        }
        else PlaySound(settings.cry);
        PlaySound(settings.rush);
        yield return Rush(portrait);
        ReleaseScreen();
        PlaySound(settings.hit);
        if (!laugh) PlaySound(settings.growl);
        interference = Layer("Interference", Color.clear);
        interference.texture = noise;
        yield return Shake();

        face.enabled = false;
        interference.enabled = false;
        shade.color = Color.black;
        effects.Stop();
        // 倒地声的尾音可能长于黑屏，单独播放，避免切换白噪声时被 Stop 截断。
        if (settings.fall.clip != null)
        {
            AudioSource fallSource = gameObject.AddComponent<AudioSource>();
            fallSource.PlayOneShot(settings.fall.clip, settings.fall.volume);
        }
        yield return new WaitForSeconds(settings.blackSeconds);
        yield return FadeEnding(end);
        ShowRestart(sample);
    }

    private RawImage pullLayer;
    private Texture2D screenFrame;
    private Material pullMaterial;

    private IEnumerator PullScreen(Image portrait)
    {
        settings.pull.Load("DingPull");
        Shader shader = Resources.Load<Shader>("Attack/FacePull");
        if (shader == null || !shader.isSupported)
        {
            yield return Reveal();
            yield break;
        }

        // 等对白气泡消失后再截取整屏，连同证件和监控一起收缩。
        yield return new WaitForEndOfFrame();
        screenFrame = ScreenCapture.CaptureScreenshotAsTexture();
        RectTransform rect = portrait.rectTransform;
        Vector2 local = rect.rect.min + Vector2.Scale(rect.rect.size, faceCenter);
        Vector2 center = rect.TransformPoint(local);
        pullMaterial = new Material(shader);
        pullMaterial.SetVector("_Center", new Vector4(center.x / Screen.width, center.y / Screen.height, 0, 0));
        pullLayer = Layer("FacePull", Color.white);
        // 保持扭曲背景直到突进遮住画面，避免闪回正常场景。
        shade.transform.SetAsLastSibling();
        pullLayer.texture = screenFrame;
        pullLayer.material = pullMaterial;

        float elapsed = 0f;
        while (elapsed < 0.2f)
        {
            if (GameAudio.Instance != null)
                GameAudio.Instance.SetMusicLevel(Mathf.Lerp(1f, 0.1f, elapsed / 0.2f));
            yield return null;
            elapsed += Time.deltaTime;
        }
        PlaySound(settings.pull);
        elapsed = 0f;
        while (elapsed < 0.6f)
        {
            float progress = elapsed / 0.6f;
            pullMaterial.SetFloat("_Pull", 1.25f * progress * progress);
            yield return null;
            elapsed += Time.deltaTime;
        }
    }

    private void ReleaseScreen()
    {
        if (pullLayer != null) Destroy(pullLayer.gameObject);
        if (pullMaterial != null) Destroy(pullMaterial);
        if (screenFrame != null) Destroy(screenFrame);
    }

    private IEnumerator Reveal()
    {
        PlaySound(settings.reveal);
        float elapsed = 0f;
        while (elapsed < settings.revealSeconds)
        {
            if (GameAudio.Instance != null)
                GameAudio.Instance.SetMusicLevel(Mathf.Lerp(1f, 0.1f, elapsed / 0.3f));
            yield return null;
            elapsed += Time.deltaTime;
        }
    }

    private IEnumerator FadeEnding(Texture end)
    {
        effects.Stop();
        effects.loop = true;
        effects.clip = settings.noise.clip;
        effects.volume = 0f;
        if (effects.clip != null) effects.Play();
        ending = Layer("GameOver", Color.clear);
        ending.texture = end;
        // 保留原图文字比例，宽屏多余部分由黑色底板填充。
        if (end != null)
        {
            AspectRatioFitter fit = ending.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)end.width / end.height;
        }
        float fade = 0f;
        float duration = settings.fadeSeconds;
        if (FastMode.Enabled) duration = 0.1f;
        while (fade < 1f)
        {
            fade = Mathf.Clamp01(fade + Time.deltaTime / duration);
            ending.color = new Color(1, 1, 1, fade);
            effects.volume = settings.noise.volume * fade;
            yield return null;
        }
    }

    private IEnumerator Rush(Image portrait)
    {
        // 窗口画布有缩放，先取四角在屏幕上的位置，避免切到全屏时跳动。
        Canvas.ForceUpdateCanvases();
        Vector3[] corners = new Vector3[4];
        portrait.rectTransform.GetWorldCorners(corners);
        Vector2 size = corners[2] - corners[0];
        Vector2 start = (Vector2)corners[0] + Vector2.Scale(size, faceCenter);
        face = new GameObject("Face", typeof(Image)).GetComponent<Image>();
        face.sprite = portrait.sprite;
        portrait.enabled = false;
        RectTransform rect = face.rectTransform;
        rect.SetParent(transform, false);
        rect.pivot = faceCenter;
        rect.sizeDelta = size;
        float zoom = Screen.height / Mathf.Max(1f, size.y * faceHeight);
        Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
        float progress = 0f;
        while (true)
        {
            float t = progress * progress;
            rect.position = Vector2.Lerp(start, center, t);
            rect.localScale = Vector3.one * Mathf.Lerp(1f, zoom, t);
            shade.color = new Color(0, 0, 0, t);
            if (progress >= 1f) break;
            yield return null;
            progress = Mathf.Clamp01(progress + Time.deltaTime / settings.rushSeconds);
        }
    }

    private IEnumerator Shake()
    {
        float elapsed = 0f;
        int played = 0;
        while (elapsed < settings.shakeSeconds)
        {
            float t = elapsed / settings.shakeSeconds;
            float strength = Screen.height * settings.shakeAmount * (1f - t * 0.6f);
            face.rectTransform.anchoredPosition = Random.insideUnitCircle * strength;
            // 第一次冲击先留出清晰的脸，随后按脉冲同步电流声。
            float phase = t * settings.flashes;
            if (phase >= played + 0.28f)
            {
                played++;
                PlaySound(settings.glitch);
                interference.uvRect = new Rect(0, Random.Range(0f, 0.2f), 1, 0.8f);
            }
            // 每个周期的 28% 开始闪，40% 到峰值，52% 恢复清晰。
            float cycle = phase - Mathf.Floor(phase);
            float alpha = Mathf.Clamp01(1f - Mathf.Abs(cycle - 0.4f) / 0.12f);
            alpha = Mathf.Max(alpha * settings.flashOpacity, Mathf.InverseLerp(0.76f, 1f, t));
            interference.color = new Color(1, 1, 1, alpha);
            yield return null;
            elapsed += Time.deltaTime;
        }
    }

    private void ShowRestart(Button sample)
    {
        RawImage plate = Layer("RestartGame", new Color(0.16f, 0.012f, 0.024f, 0.95f));
        RectTransform rect = plate.rectTransform;
        rect.anchorMin = new Vector2(0.405f, 0.245f);
        rect.anchorMax = new Vector2(0.595f, 0.325f);
        Button button = plate.gameObject.AddComponent<Button>();
        button.targetGraphic = plate;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.76f, 0.76f, 0.76f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = colors.normalColor;
        colors.pressedColor = new Color(0.45f, 0.45f, 0.45f);
        button.colors = colors;
        TextMeshProUGUI label = new GameObject("Label", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.sizeDelta = Vector2.zero;
        TMP_Text sampleText = sample.GetComponentInChildren<TMP_Text>(true);
        if (sampleText != null) label.font = sampleText.font;
        label.text = "重开当天";
        label.color = new Color(1f, 0.74f, 0.69f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 8;
        label.fontSizeMax = Screen.height * 0.038f;
        button.onClick.AddListener(Restart);
        if (input != null)
        {
            input.sendNavigationEvents = navigation;
            input.SetSelectedGameObject(button.gameObject);
        }
    }

    private void Restart()
    {
        // 只重建当天的检查站，保留已结算的工作日、物资和剧情选择。
        SceneManager.LoadScene("CheckPoint");
    }

    private void OnDestroy()
    {
        ReleaseScreen();
        if (input != null) input.sendNavigationEvents = navigation;
        if (GameAudio.Instance != null) GameAudio.Instance.SetMusicLevel(1f);
    }
}
