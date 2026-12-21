using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CommanderWeeklyDialogueTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator CompletedTraining_OffersAssignmentsAndAllowsReturningToPractice()
    {
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Easy, new Vector2(0, -6.78f));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        var board = Object.FindFirstObjectByType<CommanderTrainingChecklist>();
        var dialogue = Object.FindFirstObjectByType<CommanderWeeklyDialogue>();
        var panel = GameTestTools.Get<GameObject>(dialogue, "dialoguePanel");
        var lines = GameTestTools.Get<TMP_Text[]>(dialogue, "dialogueLines");
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        // This test covers the conversation; the sequence has its own scene integration tests.
        GameTestTools.Set(dialogue, "onAssignmentsAccepted", new UnityEvent());

        foreach (var row in GameTestTools.Get<TrainingChecklistEntry[]>(board, "entries"))
            GameProgress.ResetTutorial(row.game);
        dialogue.BeginDialogue();
        Assert.That(panel.activeSelf, Is.False, "Incomplete training cannot start the offer.");

        foreach (var row in GameTestTools.Get<TrainingChecklistEntry[]>(board, "entries"))
            GameProgress.CompleteTutorial(row.game);
        board.OpenChecklist();
        board.CloseChecklist();
        Assert.That(panel.activeSelf, Is.True);
        Assert.That(player.enabled, Is.False);
        Assert.That(lines[0].text, Is.EqualTo("יפה, חייל. עברת את כל ההדרכות."));
        Assert.That(lines[1].text, Is.EqualTo("משימות השבוע ייתנו לך ניסיון שיעזור לך לעלות בדרגה."));

        // Choices must not skip the explanation pages.
        dialogue.AcceptAssignments();
        dialogue.ReturnToTraining();
        Assert.That(panel.activeSelf, Is.True);
        dialogue.NextLine();
        Assert.That(lines[0].text, Is.EqualTo("רוצה לצאת הביתה?"));
        Assert.That(lines[1].text, Is.EqualTo("קודם מסיימים את המשימות של השבוע."));
        dialogue.NextLine();
        Assert.That(lines[0].text, Is.EqualTo("תסיים לפחות שלוש מהן ואתה יוצא."));
        Assert.That(lines[1].text, Is.EqualTo("מתחילים?"));
        Assert.That(GameTestTools.Get<GameObject>(dialogue, "acceptButton").activeSelf, Is.True);
        Assert.That(GameTestTools.Get<GameObject>(dialogue, "trainButton").activeSelf, Is.True);
        Assert.That(GameTestTools.Get<GameObject>(dialogue, "nextButton").activeSelf, Is.False);

        GameTestTools.Get<GameObject>(dialogue, "trainButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Assert.That(panel.activeSelf, Is.False);
        Assert.That(player.enabled, Is.True);

        int accepted = 0;
        GameTestTools.Get<UnityEvent>(dialogue, "onAssignmentsAccepted").AddListener(() => accepted++);
        board.OpenChecklist();
        board.CloseChecklist();
        dialogue.NextLine();
        dialogue.NextLine();
        GameTestTools.Get<GameObject>(dialogue, "acceptButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Assert.That(lines[0].text, Is.EqualTo("זאת הגישה. בוא נראה אותך."));
        Assert.That(accepted, Is.Zero);
        GameTestTools.Get<GameObject>(dialogue, "nextButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        dialogue.NextLine();
        Assert.That(accepted, Is.EqualTo(1));
        Assert.That(panel.activeSelf, Is.False);
        Assert.That(player.enabled, Is.True);
        Assert.That(Object.FindFirstObjectByType<PlayerExperience>().Experience, Is.Zero);
    }

}
