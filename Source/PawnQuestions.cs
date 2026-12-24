using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>Questions that the jammer, the attacks and the rockets all ask about a mech.</summary>
public static class PawnQuestions
{
    /// <summary>Able to act: awake, up and not stunned.</summary>
    public static bool CanAct(this Pawn pawn)
    {
        return pawn is { Spawned: true, Dead: false, Downed: false }
            && pawn.Awake()
            && !pawn.stances.stunner.Stunned
            && !pawn.IsCharging()
            && !pawn.IsSelfShutdown();
    }

    /// <summary>Everything on the map that this pawn would attack. A copy: the game reuses its own list.</summary>
    public static List<Thing> Enemies(this Pawn pawn)
    {
        return pawn.Map.attackTargetsCache.GetPotentialTargetsFor(pawn)
            .Where(target => !target.ThreatDisabled(pawn))
            .Select(target => target.Thing)
            .ToList();
    }
}
