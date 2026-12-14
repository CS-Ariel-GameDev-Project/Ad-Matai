using UnityEngine;

// Scene-local button target; the sequence itself survives scene changes.
public class WeeklyAssignmentsEntry : MonoBehaviour
{
    public void StartWeek()
    {
        if (WeeklyGameSequence.Instance != null)
            WeeklyGameSequence.Instance.StartWeek();
    }
}
