using UnityEngine;
using UnityEngine.UI;

// 人数屏只负责显示。当天名单和处置记录都由工作日控制器管理。
public class VisitorCounter : MonoBehaviour
{
    [SerializeField] private Image glass;
    [SerializeField] private Color litTint = new Color(0f, 0f, 0f, 0.42f);
    [SerializeField] private GameObject readout;
    [SerializeField] private RectTransform digits;

    // 七段数码管从顶部开始顺时针排列，最后一段在中间。1 表示点亮。
    private static readonly string[] patterns =
    {
        "1111110", "0110000", "1101101", "1111001", "0110011", // 0 到 4
        "1011011", "1011111", "1110000", "1111111", "1111011"  // 5 到 9
    };

    public void TurnOff()
    {
        // 只遮住玻璃，保留显示器外壳。
        glass.color = Color.black;
        readout.SetActive(false);
    }

    public void ShowRemaining(int remaining)
    {
        glass.color = litTint;
        readout.SetActive(true);
        string number = Mathf.Max(0, remaining).ToString();

        // 第一位是场景中摆好的数字。名单超过九人时才需要复制，后续直接复用。
        while (digits.childCount < number.Length)
            Instantiate(digits.GetChild(0), digits);

        for (int i = 0; i < digits.childCount; i++)
        {
            Transform digit = digits.GetChild(i);
            digit.gameObject.SetActive(i < number.Length);
            if (i >= number.Length) continue;

            int value = number[i] - '0';
            string pattern = patterns[value];
            for (int segment = 0; segment < pattern.Length; segment++)
                digit.GetChild(segment).gameObject.SetActive(pattern[segment] == '1');
        }
    }
}
