using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class ArrivalTests : IsolatedGameTests
{
    private ArrivalController arrival;
    private PlayerMovement player;
    private GameObject bus;
    private GameObject gate;
    private bool previousArrival;
    private static readonly FieldInfo ArrivalFlag = typeof(ArrivalController).GetField(
        "arrivalCompleted", BindingFlags.Static | BindingFlags.NonPublic);

    [SetUp]
    public void CreateArrival()
    {
        previousArrival = (bool)ArrivalFlag.GetValue(null);
        ArrivalFlag.SetValue(null, false);
        player = GameTestTools.Player();
        GameTestTools.Call(player, "Awake");
        bus = GameTestTools.Object("Bus");
        gate = GameTestTools.Object("Gate blocker", false);
        arrival = GameTestTools.Object("Arrival").AddComponent<ArrivalController>();
        GameTestTools.Set(arrival, "player", player);
        GameTestTools.Set(arrival, "bus", bus.transform);
        GameTestTools.Set(arrival, "gateBlocker", gate);
        GameTestTools.Set(arrival, "playerBody", player.GetComponent<Rigidbody2D>());
        GameTestTools.Set(arrival, "playerAnimator", player.GetComponent<Animator>());
    }

    [TearDown] public void RestoreFlag() => ArrivalFlag.SetValue(null, previousArrival);

    [Test]
    public void ReturnFromRange_UsesRememberedPositionAndRestoresControl()
    {
        MinigameSession.RememberBasePosition(new Vector2(-6, 4));
        MinigameSession.ReturningToBase = true;
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.one;
        GameTestTools.RunImmediate((IEnumerator)GameTestTools.Call(arrival, "Start"));
        Assert.That(player.GetComponent<Rigidbody2D>().position, Is.EqualTo(new Vector2(-6, 4)));
        Assert.That(player.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(Vector2.zero));
        Assert.That(player.enabled, Is.True);
        Assert.That(bus.activeSelf, Is.False);
        Assert.That(gate.activeSelf, Is.True);
        Assert.That(MinigameSession.ReturningToBase, Is.False);
        Assert.That(player.GetComponent<Animator>().GetInteger("Direction"), Is.Zero);
    }

    [Test]
    public void ReturnWithoutSavedPosition_UsesRangeReturnMarker()
    {
        typeof(MinigameSession).GetField("<HasBaseReturnPosition>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, false);
        var marker = GameTestTools.Object("Return marker").transform;
        marker.position = new Vector3(5, -2);
        GameTestTools.Set(arrival, "defaultReturnPoint", marker);
        MinigameSession.ReturningToBase = true;
        GameTestTools.RunImmediate((IEnumerator)GameTestTools.Call(arrival, "Start"));
        Assert.That(player.GetComponent<Rigidbody2D>().position, Is.EqualTo(new Vector2(5, -2)));
    }

    [Test]
    public void CompletedArrival_DoesNotReplayBusOrUnlockGate()
    {
        MinigameSession.ReturningToBase = false;
        ArrivalFlag.SetValue(null, true);
        GameTestTools.RunImmediate((IEnumerator)GameTestTools.Call(arrival, "Start"));
        Assert.That(bus.activeSelf, Is.False);
        Assert.That(gate.activeSelf, Is.True);
    }

    [Test]
    public void TurnUp_WithTinyHorizontalOffsetNeverTakesDownwardStep()
    {
        var body = player.GetComponent<Rigidbody2D>();
        body.position = new Vector2(.001f, 0);
        var routine = (IEnumerator)GameTestTools.Call(arrival, "WalkTo", new Vector2(0, 1));
        int steps = 0;
        // Advance the iterator and integrate its chosen velocity deterministically.
        // The Play Mode suite separately checks actual Unity coroutine execution.
        while (routine.MoveNext())
        {
            Assert.That(++steps, Is.LessThan(100));
            Assert.That(body.linearVelocity.x, Is.Zero);
            Assert.That(body.linearVelocity.y, Is.GreaterThan(0));
            Assert.That(player.GetComponent<Animator>().GetInteger("Direction"), Is.EqualTo(1));
            body.position += body.linearVelocity * Time.fixedDeltaTime;
        }
        Assert.That(body.position.y, Is.EqualTo(1f));
        Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
    }

    [Test]
    public void AlreadyAtWaypoint_StopsWithoutInventingAnotherStep()
    {
        var body = player.GetComponent<Rigidbody2D>();
        body.position = new Vector2(2, 3);
        body.linearVelocity = Vector2.left;
        GameTestTools.RunImmediate((IEnumerator)GameTestTools.Call(arrival, "WalkTo", new Vector2(2, 3)));
        Assert.That(body.position, Is.EqualTo(new Vector2(2, 3)));
        Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
    }
}
