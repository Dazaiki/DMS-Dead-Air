using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>What the two pulses share: a circle round the pawn, and a shockwave.</summary>
public abstract class Attack_Pulse : Attack
{
    protected override void Prepare(LocalTargetInfo target)
    {
        Mark(Pawn, def.radius, WarningTicks);
    }

    protected override void Strike(int tick)
    {
        FleckMaker.Static(Pawn.DrawPos, Map, DeadAirDefOf.ShockwaveFast, 4f);
        FleckMaker.ThrowLightningGlow(Pawn.DrawPos, Map, 6f);
        Find.CameraDriver.shaker.DoShake(1f);
        Hit(Map.GetComponent<KnockOuts>());
    }

    protected abstract void Hit(KnockOuts knockOuts);
}

/// <summary>Knocks out the enemy's electronics: turrets, mechs, and to some degree people with implants.</summary>
public class Attack_Overload : Attack_Pulse
{
    private const int WorthIt = 2;

    public override LocalTargetInfo FindTarget()
    {
        return Enemies(def.radius).Count(KnockOuts.CanBeOverloaded) >= WorthIt ? Pawn : LocalTargetInfo.Invalid;
    }

    protected override void Hit(KnockOuts knockOuts)
    {
        foreach (Thing enemy in Enemies(def.radius))
        {
            knockOuts.Overload(enemy, EffectTicks, Pawn);
        }
    }
}

/// <summary>
/// The badly hurt boss: pure noise. Stuns and deafens everyone in reach, its own side too. Machines feel only the stun.
/// </summary>
public class Attack_Howl : Attack_Pulse
{
    private int used;

    private int Due => def.atHealth.Count(level => Pawn.health.summaryHealth.SummaryHealthPercent <= level);

    public override bool Ready => used < Due;

    public override LocalTargetInfo FindTarget()
    {
        return Pawn;
    }

    protected override void Prepare(LocalTargetInfo target)
    {
        used = Due;
        base.Prepare(target);
    }

    protected override void Hit(KnockOuts knockOuts)
    {
        List<Thing> reached = GenRadial.RadialDistinctThingsAround(Pawn.Position, Map, def.radius, useCenter: true)
            .Where(thing => thing != Pawn)
            .ToList();
        foreach (Thing thing in reached)
        {
            if (thing is Building_Turret)
            {
                knockOuts.ShutDown(thing, EffectTicks);
            }
            else if (thing is Pawn { Dead: false } pawn)
            {
                pawn.stances.stunner.StunFor(EffectTicks, Pawn);
                if (pawn.RaceProps.IsFlesh)
                {
                    // A second one starts the ringing over
                    if (pawn.health.hediffSet.TryGetHediff(def.hediff, out Hediff ringing))
                    {
                        pawn.health.RemoveHediff(ringing);
                    }

                    pawn.health.AddHediff(def.hediff);
                }
            }
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref used, "used");
    }
}
