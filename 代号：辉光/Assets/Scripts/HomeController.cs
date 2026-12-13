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
        int correct = 0;
        int score = 0;
        foreach (InspectionRecord record in WorkdayProgress.FirstDay)
        {
            if (record.isCorrect) correct++;
            score += record.scoreChange;
        }
        int count = WorkdayProgress.FirstDay.Count;
        summary.text = $"办理人数　　{count}\n正确判断　　{correct}\n判断失误　　{count - correct}\n今日得分　　{score}";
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
