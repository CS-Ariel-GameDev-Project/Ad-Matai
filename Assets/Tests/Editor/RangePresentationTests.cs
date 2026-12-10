using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class RangePresentationTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator RangeHud_ShowsTheGoalAndActualHitFeedbackThenUsesTheStyledResult()
    {
        MinigameSession.Mode = MinigameMode.Hard;
        yield return SceneManager.LoadSceneAsync("ShootingRangeMG");
        yield return null;
        yield return null;
        yield return null;
        var timer = Object.FindFirstObjectByType<ShootingRangeTimer>();
        Assert.That(GameTestTools.Get<TextMeshProUGUI>(timer, "timerText").color.a, Is.EqualTo(1f), "The clock must remain visible after difficulty setup.");
        timer.StopTimer();
        var score = Object.FindFirstObjectByType<ShootingRangeScore>();
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        var scoreText = score.GetComponent<TMP_Text>();
        Assert.That(scoreText.text, Is.EqualTo($"0 / {spawner.TargetScoreToPass}"));

        TargetEvents.TriggerScoreHit();
        int awarded = GameTestTools.Get<int>(score, "pointsPerRedTarget");
        Assert.That(scoreText.text, Is.EqualTo($"{awarded} / {spawner.TargetScoreToPass}"));
        var pointPopup = GameObject.Find("Canvas/ScorePanel/ScoreHitFeedback").GetComponent<TMP_Text>();
        Assert.That(pointPopup.enabled, Is.True);
        Assert.That(pointPopup.text, Is.EqualTo("+" + awarded));
        Assert.That(pointPopup.color.g, Is.GreaterThan(pointPopup.color.r));

        timer.ConfigureRound(3.5f);
        TargetEvents.TriggerPenaltyHit();
        var timePopup = GameObject.Find("Canvas/TimerPanel/TimePenaltyFeedback").GetComponent<TMP_Text>();
        Assert.That(timePopup.enabled, Is.True);
        Assert.That(timePopup.text, Is.EqualTo("-3.5"));
        Assert.That(timePopup.color.r, Is.GreaterThan(timePopup.color.g));
        Assert.That(timer.GetTimeRemaining(), Is.EqualTo(26.5f));
        GameTestTools.Set(timer, "timeRemaining", 1f);
        timer.DeductTime();
        Assert.That(timePopup.text, Is.EqualTo("-1"), "Feedback must show actual lost time at the end of the clock.");
        float feedbackDeadline = Time.realtimeSinceStartup + 3f;
        while ((timePopup.enabled || pointPopup.enabled) && Time.realtimeSinceStartup < feedbackDeadline)
            yield return null;
        Assert.That(timePopup.enabled || pointPopup.enabled, Is.False);

        GameTestTools.Call(timer, "TriggerTimerExpired");
        var result = GameObject.Find("Canvas/EndPanel/ResultCard");
        Assert.That(result, Is.Not.Null);
        Assert.That(result.transform.Find("FinalScoreLabel").GetComponent<TMP_Text>().text, Is.EqualTo("ניקוד"));
        Assert.That(result.transform.Find("FinalScoreText").GetComponent<TMP_Text>().text,
            Is.EqualTo($"{score.GetCurrentScore()} / {spawner.TargetScoreToPass}"));
        Assert.That(result.transform.Find("ResultTitle").GetComponent<TMP_Text>().text, Is.EqualTo("לא הגעת ליעד"));
        var returnButton = result.transform.Find("ReturnToBaseButton").GetComponent<UnityEngine.UI.Button>();
        Assert.That(returnButton.onClick.GetPersistentTarget(0), Is.TypeOf<MinigameReturnController>());

        result.transform.Find("PlayAgainButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        for (int frame = 0; frame < 120 && timer != null; frame++) yield return null;
        Assert.That(timer == null, Is.True, "Replay must load a fresh round.");
        yield return null;
        yield return null;
        score = Object.FindFirstObjectByType<ShootingRangeScore>();
        Assert.That(score.GetCurrentScore(), Is.Zero);
        Assert.That(score.GetComponent<TMP_Text>().text, Does.StartWith("0 / "));

        MinigameSession.Mode = MinigameMode.Tutorial;
        yield return SceneManager.LoadSceneAsync("ShootingRangeMG");
        yield return null;
        yield return null;
        yield return null;
        score = Object.FindFirstObjectByType<ShootingRangeScore>();
        Assert.That(score.GetComponent<TMP_Text>().text, Is.EqualTo("0"), "The guided demonstration has no pass target.");
        Assert.That(GameObject.Find("Canvas/TutorialInstructionPanel"), Is.Not.Null);
    }
}
