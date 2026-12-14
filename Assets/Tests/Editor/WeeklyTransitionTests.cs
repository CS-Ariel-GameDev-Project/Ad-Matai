using System;
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class WeeklyTransitionTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator Briefing_WaitsBeforeActivationUpdatesFailuresAndSkipsFinishedWeeks()
    {
        foreach (MinigameId game in Enum.GetValues(typeof(MinigameId))) GameProgress.CompleteTutorial(game);
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Easy, new Vector2(0, -6.78f));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        var sequence = WeeklyGameSequence.Instance;
        var view = GameTestTools.Get<WeeklyTransitionView>(sequence, "transitionView");
        GameTestTools.Set(sequence, "transitionDuration", .6f);
        GameTestTools.Set(sequence, "resultPause", 0f);

        // A paused time scale must not freeze the between-game countdown.
        Time.timeScale = 0f;
        sequence.StartWeek();
        Assert.That(sequence.IsLoading, Is.True);
        Assert.That(view.IsVisible, Is.True);
        Assert.That(Text(view, "assignmentNumber"), Is.EqualTo("1 / 4"));
        Assert.That(Text(view, "failureCount"), Is.EqualTo("0 / 2"));
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainScene"));
        yield return new WaitForSecondsRealtime(.12f);
        Assert.That(view.IsVisible, Is.True);
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainScene"), "The next game must not run under the briefing.");
        yield return WaitUntil(() => !sequence.IsLoading);
        Time.timeScale = 1f;
        Assert.That(view.IsVisible, Is.False);
        Assert.That(SceneManager.GetActiveScene().name, Is.Not.EqualTo("MainScene"));
        Assert.That(Object.FindObjectsByType<WeeklyGameSequence>(FindObjectsSortMode.None).Length, Is.EqualTo(1));

        var firstGame = sequence.CurrentRun.CurrentAssignment.Game;
        Assert.That(WeeklyGameSequence.TryCompleteRound(firstGame, false), Is.True);
        yield return WaitUntil(() => view.IsVisible);
        Assert.That(Text(view, "assignmentNumber"), Is.EqualTo("2 / 4"));
        Assert.That(Text(view, "failureCount"), Is.EqualTo("1 / 2"));
        Assert.That(Text(view, "failureMessage"), Does.Contain("עוד פסילה אחת"));
        Assert.That(WeeklyGameSequence.TryCompleteRound(firstGame, false), Is.True);
        Assert.That(sequence.CurrentRun.Failures, Is.EqualTo(1), "Repeated result callbacks must not consume another failure.");
        yield return WaitUntil(() => !sequence.IsLoading);
        Assert.That(view.IsVisible, Is.False);
        Assert.That(WeeklyGameSequence.TryCompleteRound(sequence.CurrentRun.CurrentAssignment.Game, false), Is.True);
        var summary = GameTestTools.Get<WeeklyRunSummaryView>(sequence, "summaryView");
        yield return WaitUntil(() => GameTestTools.Get<GameObject>(summary, "summaryPanel").activeSelf);
        Assert.That(sequence.CurrentRun.IsFinished, Is.True);
        Assert.That(sequence.CurrentRun.CompletedGames, Is.EqualTo(2));
        Assert.That(view.IsVisible, Is.False, "A finished week goes to its summary, not another countdown.");
    }

    private static string Text(WeeklyTransitionView view, string field)
        => GameTestTools.Get<TMP_Text>(view, field).text;

    private static IEnumerator WaitUntil(Func<bool> ready)
    {
        float timeout = Time.realtimeSinceStartup + 25f;
        while (!ready() && Time.realtimeSinceStartup < timeout) yield return null;
        Assert.That(ready(), Is.True, "Weekly transition did not finish in time.");
    }
}
