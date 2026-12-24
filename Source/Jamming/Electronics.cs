using RimWorld;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>What there is in a thing to jam or to knock out, whether or not anything does so right now.</summary>
public static class Electronics
{
    /// <summary>How strongly this kind of thing reacts: 0 is immune, 1 is normal.</summary>
    public static float Sensitivity(Thing thing) => thing.def.GetModExtension<JamResponse>()?.factor ?? 1f;

    /// <summary>A turret that aims by itself. One with a person behind it has nothing to jam.</summary>
    public static bool IsAutomaticTurret(Thing thing) => thing is Building_Turret turret && turret.GetComp<CompMannable>() == null;

    /// <summary>What jams this pawn as a whole, if it is a machine. Null for the living, who are jammed only through implants.</summary>
    public static HediffDef MachineHediff(Pawn pawn) =>
        pawn.def.GetModExtension<JamResponse>()?.hediff ?? (pawn.RaceProps.IsMechanoid ? DeadAirDefOf.DMSDA_JamRules.mechHediff : null);

    public static bool IsLiving(Thing thing) => thing is Pawn pawn && MachineHediff(pawn) == null;

    /// <summary>0 without implants, 1 with enough of them to feel the full strength.</summary>
    public static float ImplantLoad(Pawn pawn)
    {
        float implants = 0f;
        foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
        {
            implants += ImplantWeight(hediff.def);
        }

        return Mathf.Clamp01(implants * DeadAirDefOf.DMSDA_JamRules.loadPerImplant);
    }

    /// <summary>
    /// How many implants this one counts as. The game's own count includes peg legs and grown flesh, which have nothing
    /// to jam. Archotech parts are beyond any jammer. Many modded implants name no tech level: those do count.
    /// </summary>
    private static float ImplantWeight(HediffDef def)
    {
        if (def.GetModExtension<JamResponse>() is { } response)
        {
            return response.factor;
        }

        return def.countsAsAddedPartOrImplant && !def.organicAddedBodypart
            && def.spawnThingOnRemoved?.techLevel is not (TechLevel.Neolithic or TechLevel.Medieval or TechLevel.Archotech) ? 1f : 0f;
    }
}
