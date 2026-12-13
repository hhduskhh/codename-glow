using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "CheckPoint";
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Slider volumeSlider;

    private void Start()
    {
        // 打开菜单时，滑块显示当前音量，不额外触发音量修改事件。
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        optionsPanel.SetActive(false);
    }

    // 由“开始”按钮调用，加载已加入构建列表的检查站场景。
    public void StartGame()
    {
        WorkdayProgress.NewGame();
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenOptions()
    {
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
    }

    // 滑块范围为 0～1，统一控制游戏的全局音量。
    public void SetVolume(float volume)
    {
        AudioListener.volume = volume;
    }
}
