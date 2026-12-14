using System;

public struct WeeklyAssignment
{
    public MinigameId Game { get; }
    public MinigameMode Mode { get; }

    public WeeklyAssignment(MinigameId game, MinigameMode mode)
    {
        Game = game;
        Mode = mode;
    }
}

// Builds one fixed plan at the start of a week. Game order and difficulty assignment
// are shuffled independently, so difficulty does not depend on the position in the sequence.
public static class WeeklyAssignmentGenerator
{
    public static WeeklyAssignment[] Generate(SoldierRank rank, Random random)
    {
        var games = new[] { MinigameId.ShootingRange, MinigameId.Kitchen, MinigameId.GuardDuty, MinigameId.Marching };
        MinigameMode[] modes;
        switch (rank)
        {
            case SoldierRank.RavTurai:
                modes = new[] { MinigameMode.Easy, MinigameMode.Easy, MinigameMode.Medium, MinigameMode.Medium };
                break;
            case SoldierRank.Samal:
                modes = new[] { MinigameMode.Easy, MinigameMode.Medium, MinigameMode.Medium, MinigameMode.Hard };
                break;
            case SoldierRank.SamalRishon:
                modes = new[] { MinigameMode.Medium, MinigameMode.Medium, MinigameMode.Hard, MinigameMode.Hard };
                break;
            default:
                modes = new[] { MinigameMode.Easy, MinigameMode.Easy, MinigameMode.Easy, MinigameMode.Easy };
                break;
        }
        Shuffle(games, random);
        Shuffle(modes, random);
        var result = new WeeklyAssignment[games.Length];
        for (int i = 0; i < result.Length; i++) result[i] = new WeeklyAssignment(games[i], modes[i]);
        return result;
    }

    private static void Shuffle<T>(T[] items, Random random)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            T item = items[i];
            items[i] = items[other];
            items[other] = item;
        }
    }
}

// Tracks results and rewards for one attempt, without loading scenes or saving progress.
public class WeeklyRun
{
    private readonly WeeklyAssignment[] assignments;
    public int CompletedGames { get; private set; }
    public int Successes { get; private set; }
    public int Failures { get; private set; }
    public int ExperienceEarned { get; private set; }
    public int GameCount => assignments.Length;
    public bool IsFinished => Failures >= 2 || CompletedGames == assignments.Length;
    public bool HasEarnedLeave => IsFinished && Successes >= 3;
    public WeeklyAssignment CurrentAssignment => assignments[CompletedGames];

    public WeeklyRun(SoldierRank rank, Random random)
    {
        assignments = WeeklyAssignmentGenerator.Generate(rank, random);
    }

    // Returns only the new XP from this result, including a once-only final bonus.
    public int CompleteCurrentGame(bool passed)
    {
        if (IsFinished) return 0;
        int reward = passed ? 10 : 0;
        if (passed) Successes++;
        else Failures++;
        CompletedGames++;
        if (IsFinished && Successes >= 3) reward += Successes == 4 ? 60 : 20;
        ExperienceEarned += reward;
        return reward;
    }
}
