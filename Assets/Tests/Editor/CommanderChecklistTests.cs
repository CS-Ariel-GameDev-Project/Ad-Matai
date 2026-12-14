using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CommanderChecklistTests : RuntimeGameTests
{
    [UnityTest]
    public IEnumerator CommanderBoard_RequiresProximityAndRefreshesEachStationsSavedProgress()
    {
        MinigameSession.Select(MinigameId.Kitchen, MinigameMode.Easy, new Vector2(5, -8));
        MinigameSession.RequestReturn(MinigameId.Kitchen);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        var body = player.GetComponent<Rigidbody2D>();
        var board = Object.FindFirstObjectByType<CommanderTrainingChecklist>();
        var panel = GameTestTools.Get<GameObject>(board, "checklistPanel");
        var message = GameTestTools.Get<TMP_Text>(board, "messageText");
        var rows = GameTestTools.Get<TrainingChecklistEntry[]>(board, "entries");
        var point = GameObject.Find("CommanderNPC/InteractPoint");
        var interaction = point.GetComponent<StationInteraction>();
        Assert.That(point.GetComponent<CircleCollider2D>().isTrigger, Is.True);
        Assert.That(rows.Length, Is.EqualTo(4));
        Assert.That(rows[0].isConnected && rows[1].isConnected, Is.True);
        Assert.That(rows[2].isConnected, Is.True);
        Assert.That(rows[2].game, Is.EqualTo(MinigameId.GuardDuty));
        Assert.That(rows[3].isConnected, Is.True);
        Assert.That(rows[3].game, Is.EqualTo(MinigameId.Marching));

        interaction.Interact();
        Assert.That(panel.activeSelf, Is.False, "A distant player cannot talk to the commander.");
        body.position = (Vector2)point.transform.position + Vector2.down * 1.5f;
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        // Check every combination, reopening the actual board after changing progress.
        for (int combination = 0; combination < 16; combination++)
        {
            for (int i = 0; i < 4; i++)
            {
                if ((combination & (1 << i)) != 0) GameProgress.CompleteTutorial(rows[i].game);
                else GameProgress.ResetTutorial(rows[i].game);
            }
            interaction.Interact();
            Assert.That(panel.activeSelf, Is.True);
            Assert.That(player.enabled, Is.False);
            for (int i = 0; i < rows.Length; i++)
            {
                bool expected = rows[i].isConnected && (combination & (1 << i)) != 0;
                Assert.That(rows[i].completionMark.activeSelf, Is.EqualTo(expected));
                Assert.That(rows[i].statusText.text, Is.EqualTo(expected ? "הושלם" : "טרם הושלם"));
                if (rows[i].isConnected)
                    Assert.That(GameProgress.HasCompletedTutorial(rows[i].game), Is.EqualTo(expected));
            }
            Assert.That(message.text, Does.Contain(combination == 15 ? "עברת את כל ההדרכות" : "עוד לא סיימת"));
            panel.transform.Find("CloseChecklistButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.That(panel.activeSelf, Is.False);
            if (combination == 15)
            {
                // The completed board continues into the weekly assignments offer.
                Assert.That(player.enabled, Is.False);
                var weeklyDialogue = Object.FindFirstObjectByType<CommanderWeeklyDialogue>();
                weeklyDialogue.NextLine();
                weeklyDialogue.NextLine();
                weeklyDialogue.ReturnToTraining();
            }
            Assert.That(player.enabled, Is.True);
            board.CloseChecklist();
        }

        player.enabled = false;
        board.OpenChecklist();
        Assert.That(panel.activeSelf, Is.False, "Another conversation must not be interrupted.");
        player.enabled = true;
    }
}
