using UnityEngine;

public enum MinigameId { ShootingRange, Kitchen, GuardDuty, Marching }

// Shared mode selection used by minigame station menus.
public enum MinigameMode
{
    Tutorial,
    Easy,
    Medium,
    Hard
}

// Carries a station selection and the soldier's return position between scenes.
public static class MinigameSession
{
    public static MinigameId SelectedGame { get; private set; } = MinigameId.ShootingRange;
    public static bool HasSelection { get; private set; }
    // Menus set the mode before loading a station's game scene.
    public static MinigameMode Mode { get; set; } = MinigameMode.Tutorial;

    // Remember where the soldier stood before entering a minigame.
    public static Vector2 BaseReturnPosition { get; private set; }
    public static bool HasBaseReturnPosition { get; private set; }
    public static bool ReturningToBase { get; set; }

    public static void Select(MinigameId game, MinigameMode mode, Vector2 returnPosition)
    {
        SelectedGame = game;
        Mode = mode;
        HasSelection = true;
        ReturningToBase = false;
        RememberBasePosition(returnPosition);
    }

    public static void RequestReturn(MinigameId game)
    {
        SelectedGame = game;
        ReturningToBase = true;
    }

    public static void RememberBasePosition(Vector2 position)
    {
        BaseReturnPosition = position;
        HasBaseReturnPosition = true;
    }

    // Reset the selection whenever a new play session begins.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        SelectedGame = MinigameId.ShootingRange;
        HasSelection = false;
        Mode = MinigameMode.Tutorial;
        BaseReturnPosition = Vector2.zero;
        HasBaseReturnPosition = false;
        ReturningToBase = false;
    }

    public static void ResetForNewGame() => ResetSession();
}
