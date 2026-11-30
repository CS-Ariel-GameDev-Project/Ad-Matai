using NUnit.Framework;
using UnityEngine;

public class MenuAndDialogueTests : IsolatedGameTests
{
    private PlayerMovement player;
    private GameObject panel;
    private GameObject difficulties;
    private RangeMenuController menu;

    [SetUp]
    public void CreateMenus()
    {
        player = GameTestTools.Player();
        GameTestTools.Call(player, "Awake");
        panel = GameTestTools.Object("Tutorial menu");
        difficulties = GameTestTools.Object("Difficulty menu");
        menu = GameTestTools.Object("Menus").AddComponent<RangeMenuController>();
        GameTestTools.Set(menu, "player", player);
        GameTestTools.Set(menu, "tutorialPanel", panel);
        GameTestTools.Set(menu, "difficultyPanel", difficulties);
        GameTestTools.Call(menu, "Awake");
        GameProgress.ResetRangeTutorial();
    }

    [Test]
    public void FirstVisit_ShowsOnlyTutorialAndLocksMovement()
    {
        Assert.That(panel.activeSelf || difficulties.activeSelf, Is.False);
        menu.OpenMenu();
        Assert.That(panel.activeSelf, Is.True);
        Assert.That(difficulties.activeSelf, Is.False);
        Assert.That(player.enabled, Is.False);
    }

    [Test]
    public void CompletedTutorial_UnlocksDifficultyMenu()
    {
        GameProgress.CompleteRangeTutorial();
        menu.OpenMenu();
        Assert.That(difficulties.activeSelf, Is.True);
        Assert.That(panel.activeSelf, Is.False);
    }

    [Test]
    public void CloseMenu_RestoresMovementAndCanBeCalledTwice()
    {
        menu.OpenMenu();
        menu.OpenMenu();
        menu.CloseMenu();
        menu.CloseMenu();
        Assert.That(player.enabled, Is.True);
        Assert.That(panel.activeSelf || difficulties.activeSelf, Is.False);
        Assert.That(GameProgress.HasCompletedRangeTutorial, Is.False);
    }

    [Test]
    public void MissingDifficultyPanel_DoesNotLockPlayer()
    {
        GameProgress.CompleteRangeTutorial();
        GameTestTools.Set(menu, "difficultyPanel", null);
        menu.OpenMenu();
        Assert.That(player.enabled, Is.True);
    }

    [Test]
    public void LockedDifficulties_DoNotStartSceneLoad()
    {
        menu.StartEasy();
        menu.StartMedium();
        menu.StartHard();
        Assert.That(GameTestTools.Get<bool>(menu, "isLoading"), Is.False);
    }

    private CommanderDialogue CreateDialogue(string[] lines)
    {
        var dialogue = GameTestTools.Object("Commander dialogue").AddComponent<CommanderDialogue>();
        GameTestTools.Set(dialogue, "dialoguePanel", panel);
        GameTestTools.Set(dialogue, "dialogueText", GameTestTools.Text("Dialogue text"));
        GameTestTools.Set(dialogue, "player", player);
        GameTestTools.Set(dialogue, "lines", lines);
        GameTestTools.Call(dialogue, "Awake");
        return dialogue;
    }

    [Test]
    public void Dialogue_ShowsLinesInOrderThenReleasesPlayer()
    {
        var dialogue = CreateDialogue(new[] { "ברוך הבא", "לך למטווח" });
        var text = GameTestTools.Get<TMPro.TMP_Text>(dialogue, "dialogueText");
        dialogue.BeginDialogue();
        Assert.That(player.enabled, Is.False);
        Assert.That(text.text, Is.EqualTo("ברוך הבא"));
        Assert.That(text.isRightToLeftText, Is.True);
        dialogue.BeginDialogue(); // Repeated trigger must not restart the conversation.
        dialogue.NextLine();
        Assert.That(text.text, Is.EqualTo("לך למטווח"));
        dialogue.NextLine();
        Assert.That(panel.activeSelf, Is.False);
        Assert.That(player.enabled, Is.True);
        dialogue.NextLine();
        Assert.That(player.enabled, Is.True);
    }

    [Test]
    public void EmptyDialogue_DoesNotOpenOrLockPlayer()
    {
        var dialogue = CreateDialogue(new string[0]);
        dialogue.BeginDialogue();
        Assert.That(panel.activeSelf, Is.False);
        Assert.That(player.enabled, Is.True);
    }
}
