using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public interface IShootingRangeBot
{
    string BotName { get; }
    int ShotsFired { get; }
    int RedHits { get; }
    int GreenHits { get; }

    Target Step(IReadOnlyList<Target> activeTargets);
}

/// <summary>
/// Bot 1 (Simple): Trigger-happy bot that shoots every active target on sight,
/// without checking whether it is a red score target or a green penalty target.
/// </summary>
public sealed class SimpleTriggerHappyBot : IShootingRangeBot
{
    public string BotName => "SimpleTriggerHappyBot";
    public int ShotsFired { get; private set; }
    public int RedHits { get; private set; }
    public int GreenHits { get; private set; }

    public Target Step(IReadOnlyList<Target> activeTargets)
    {
        if (activeTargets == null) return null;

        for (int i = 0; i < activeTargets.Count; i++)
        {
            Target candidate = activeTargets[i];
            // Hit targets remain visible briefly while their collider is already disabled.
            if (candidate == null || !candidate.isActiveAndEnabled ||
                !candidate.GetComponent<Collider2D>().enabled)
                continue;

            FireAt(candidate);
            return candidate;
        }

        return null;
    }

    private void FireAt(Target target)
    {
        ShotsFired++;
        if (target.IsPenaltyTarget)
            GreenHits++;
        else
            RedHits++;

        target.OnPointerDown(new PointerEventData(EventSystem.current));
    }
}

/// <summary>
/// Bot 2 (Advanced): Color-aware tactical bot that filters out green penalty
/// targets (IsPenaltyTarget == true) and prioritizes red score targets
/// nearest to the crosshair / center of the range.
/// </summary>
public sealed class SmartRedOnlyBot : IShootingRangeBot
{
    private readonly Vector2 aimAnchor;

    public string BotName => "SmartRedOnlyBot";
    public int ShotsFired { get; private set; }
    public int RedHits { get; private set; }
    public int GreenHits { get; private set; }

    public SmartRedOnlyBot(Vector2? preferredAimAnchor = null)
    {
        aimAnchor = preferredAimAnchor ?? Vector2.zero;
    }

    public Target Step(IReadOnlyList<Target> activeTargets)
    {
        if (activeTargets == null) return null;

        Target bestRedTarget = null;
        float bestDistanceSqr = float.MaxValue;

        for (int i = 0; i < activeTargets.Count; i++)
        {
            Target candidate = activeTargets[i];
            if (candidate == null || !candidate.isActiveAndEnabled ||
                !candidate.GetComponent<Collider2D>().enabled)
                continue;

            if (candidate.IsPenaltyTarget)
                continue;

            float distSqr = ((Vector2)candidate.transform.position - aimAnchor).sqrMagnitude;
            if (distSqr < bestDistanceSqr)
            {
                bestDistanceSqr = distSqr;
                bestRedTarget = candidate;
            }
        }

        if (bestRedTarget == null)
            return null;

        FireAt(bestRedTarget);
        return bestRedTarget;
    }

    private void FireAt(Target target)
    {
        ShotsFired++;
        if (target.IsPenaltyTarget)
            GreenHits++;
        else
            RedHits++;

        target.OnPointerDown(new PointerEventData(EventSystem.current));
    }
}
