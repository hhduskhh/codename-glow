using UnityEngine;

public class VisitorSpawner : MonoBehaviour
{
    private VisitorData[] visitors;
    private int nextIndex;
    private VisitorQueue generated;
    public int Count => visitors.Length;
    public VisitorData Current => nextIndex > 0 ? visitors[nextIndex - 1] : null;

    public void StartDay(WorkdayData day)
    {
        if (day.caseLibrary == null)
        {
            ResetQueue(day.visitors);
            return;
        }
        generated = new VisitorQueue(day, System.Guid.NewGuid().GetHashCode());
        string previous = WorkdayProgress.PreviousName(day.workdayId);
        ResetQueue(generated.Create(previous));
        foreach (VisitorData visitor in visitors)
        {
            if (!string.IsNullOrEmpty(visitor.storyGroup)) continue;
            WorkdayProgress.RememberName(day.workdayId, visitor.visitorName);
            break;
        }
    }

    private void OnDestroy()
    {
        generated?.Dispose();
    }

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
