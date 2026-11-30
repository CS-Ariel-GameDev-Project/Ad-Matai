using UnityEngine;

// The same shooting range scene supports all four modes.
public enum RangeMode
{
    Tutorial,
    Easy,
    Medium,
    Hard
}

// Carries the selected mode from the base to the shooting range.
public static class RangeSession
{
    // Opening the range directly in the Editor defaults to the tutorial.
    public static RangeMode Mode { get; set; } = RangeMode.Tutorial;

    // Remember where the soldier stood before entering the range.
    public static Vector2 BaseReturnPosition { get; private set; }
    public static bool HasBaseReturnPosition { get; private set; }
    public static bool ReturningToBase { get; set; }

    public static void RememberBasePosition(Vector2 position)
    {
        BaseReturnPosition = position;
        HasBaseReturnPosition = true;
    }

    // Reset the selection whenever a new play session begins.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        Mode = RangeMode.Tutorial;
        BaseReturnPosition = Vector2.zero;
        HasBaseReturnPosition = false;
        ReturningToBase = false;
    }
}
