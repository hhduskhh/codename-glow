using UnityEngine;

// 全局音频：进入游戏时自动创建，循环播放背景音乐，并提供按钮点击音效。
// 对象在切换场景时不会销毁，所以背景音乐会跨场景连续播放。
public class GameAudio : MonoBehaviour
{
    public static GameAudio Instance { get; private set; }

    // 音量参数集中放在这里，方便以后调整。
    // 背景音乐沿用 NGJ 仓库的 0.12 默认音量，音效也保持较轻。
    private const float BackgroundVolume = 0.12f;
    private const float EffectVolume = 0.3f;

    private AudioSource musicSource;
    private AudioSource effectSource;
    private AudioClip startClip;
    private AudioClip approveClip;
    private AudioClip rejectClip;
    private AudioClip reportClip;

    // 进入运行模式后自动创建一个常驻对象，不需要在每个场景里手动摆放。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateOnGameStart()
    {
        if (Instance != null) return;
        GameObject audioObject = new GameObject("GameAudio");
        DontDestroyOnLoad(audioObject);
        audioObject.AddComponent<GameAudio>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // 背景音乐：EmptyCity（来源 NGJ 仓库，CC0 授权），使用 2D 音源循环播放。
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = BackgroundVolume;
        musicSource.clip = Resources.Load<AudioClip>("Audio/EmptyCity");
        if (musicSource.clip != null)
        {
            musicSource.Play();
        }
        else
        {
            Debug.LogWarning("找不到背景音乐：Resources/Audio/EmptyCity.ogg");
        }

        // 按钮音效共用一个音源；PlayOneShot 允许连续点击时多个短音同时播放。
        effectSource = gameObject.AddComponent<AudioSource>();
        effectSource.playOnAwake = false;
        effectSource.spatialBlend = 0f;
        effectSource.volume = EffectVolume;

        startClip = Resources.Load<AudioClip>("Audio/StartClick");
        approveClip = Resources.Load<AudioClip>("Audio/Approve");
        rejectClip = Resources.Load<AudioClip>("Audio/Reject");
        reportClip = Resources.Load<AudioClip>("Audio/Report");
    }

    public void SetMusicLevel(float fraction)
    {
        musicSource.volume = BackgroundVolume * Mathf.Clamp01(fraction);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 点击主菜单“开始”时调用。
    public static void PlayStart()
    {
        if (Instance == null) return;
        Instance.PlayEffect(Instance.startClip);
    }

    // 点击检查站的“放行 / 拒绝 / 上报”时调用。
    public static void PlayDecision(InspectionDecision decision)
    {
        if (Instance == null) return;
        if (decision == InspectionDecision.Approve) Instance.PlayEffect(Instance.approveClip);
        else if (decision == InspectionDecision.Reject) Instance.PlayEffect(Instance.rejectClip);
        else if (decision == InspectionDecision.Report) Instance.PlayEffect(Instance.reportClip);
    }

    private void PlayEffect(AudioClip clip)
    {
        if (clip == null || effectSource == null) return;
        effectSource.PlayOneShot(clip);
    }
}
