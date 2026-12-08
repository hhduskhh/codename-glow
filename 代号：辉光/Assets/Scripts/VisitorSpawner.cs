using UnityEngine;

public class VisitorSpawner : MonoBehaviour
{
    private VisitorData[] visitors;
    private int nextIndex;

    public void ResetQueue(VisitorData[] configuredVisitors)
    {
        visitors = configuredVisitors;
        nextIndex = 0;
    }

    public bool TryGetNextVisitor(out VisitorData visitor)
    {
        visitor = null;
        // 跳过 Inspector 中没有绑定数据的槽位，保持其他访客的排列顺序。
        while (visitors != null && nextIndex < visitors.Length)
        {
            visitor = visitors[nextIndex];
            nextIndex++;
            if (visitor != null) return true;
        }

        return false;
    }
}
