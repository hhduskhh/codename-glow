using UnityEngine;

// 只有已经被案例判定为伪人的随机名额，才可抽到这里的外貌和演出。
// 不定义剧情顺位、姓名或证件；它们仍由原本的随机案例生成。
[CreateAssetMenu(menuName = "辉光/随机伪人立绘")]
public class RandomImpostorLooks : ScriptableObject
{
    public StoryVisit[] looks;
}
