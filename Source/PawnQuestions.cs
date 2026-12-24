using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DeadAir;

/// <summary>Questions that the jammer, the attacks and the rockets all ask about a mech.</summary>
public static class PawnQuestions
{
    /// <summary>Able to act: awake, up and not stunned.</summary>
    public static bool CanAct(this Pawn pawn) =>
        pawn is { Spawned: true, Dead: false, Downed: false } && !pawn.stances.stunner.Stunned && pawn.Awake() && !pawn.IsCharging() && !pawn.IsSelfShutdown();

    /// <summary>Everything this pawn would attack, within a distance. A copy: the game reuses its own list.</summary>
    public static List<Thing> Enemies(this Pawn pawn, float within = float.MaxValue)
    {
        var enemies = new List<Thing>();
        foreach (IAttackTarget target in pawn.Map.attackTargetsCache.GetPotentialTargetsFor(pawn))
        {
            if (target.Thing.Position.DistanceToSquared(pawn.Position) <= within * within && !target.ThreatDisabled(pawn))
            {
                enemies.Add(target.Thing);
            }
        }

        return enemies;
    }
}
