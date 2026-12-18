using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HomeController : MonoBehaviour
{
    [SerializeField] private TMP_Text dateLabel;
    [SerializeField] private TMP_Text summary;
    [SerializeField] private Button nextDay;

    private void Start()
    {
        dateLabel.text = WorkdayProgress.CompletedDate.Replace("-", ".") + "    夜";
        WorkdaySummary result = new WorkdaySummary(WorkdayProgress.CompletedDay);
        summary.text = $"办理人数　　{result.Count}\n正确判断　　{result.Correct}\n判断失误　　{result.Incorrect}\n今日得分　　{result.TotalScore}";
        nextDay.onClick.AddListener(Continue);
    }

    private void Continue()
    {
        if (!nextDay.interactable) return;
        nextDay.interactable = false;
        WorkdayProgress.StartNextDay();
        SceneManager.LoadScene("CheckPoint");
    }

    private void OnDestroy()
    {
        nextDay.onClick.RemoveListener(Continue);
    }
}
