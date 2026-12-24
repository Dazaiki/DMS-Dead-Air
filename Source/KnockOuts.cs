using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>Harder than jamming: electronics on one map that are dead for a while, whatever jams or does not jam them.</summary>
public class KnockOuts : MapComponent
{
    private const int CheckInterval = 30;

    // Turrets, and the tick each comes back. Not saved: a few seconds are not worth keeping.
    private readonly Dictionary<Thing, int> untilTick = new();

    // The last moment that anything on any map is knocked out: spares every turret the search on every tick
    private static int lastEnd;

    public KnockOuts(Map map) : base(map)
    {
    }

    /// <summary>Would <see cref="Overload"/> do anything to it?</summary>
    public static bool CanBeOverloaded(Thing thing)
    {
        if (thing.def.GetModExtension<JamResponse>() is { factor: <= 0f })
        {
            return false;
        }

        return thing is Pawn pawn
            ? JamField.MachineHediff(pawn) != null || JamField.ImplantLoad(pawn) > 0f
            : JamField.IsAutomaticTurret(thing);
    }

    /// <summary>Turrets go dead, mechs are stunned, people with implants too, for less time the fewer they have.</summary>
    public void Overload(Thing thing, int ticks, Thing instigator)
    {
        if (!CanBeOverloaded(thing))
        {
            return;
        }

        // Without this it looks like any other moment of the jamming
        MoteMaker.ThrowText(thing.DrawPos, map, "DMSDA_Overloaded".Translate(), Color.cyan);
        FleckMaker.ThrowLightningGlow(thing.DrawPos, map, 3f);

        if (thing is not Pawn pawn)
        {
            ShutDown(thing, ticks);
        }
        else if (JamField.MachineHediff(pawn) != null)
        {
            pawn.stances.stunner.StunFor(ticks, instigator);
        }
        else
        {
            map.GetComponent<JamField>().Hit([pawn], ticks);
            pawn.stances.stunner.StunFor(Mathf.CeilToInt(ticks * JamField.ImplantLoad(pawn)), instigator);
            pawn.stances.stagger.StaggerFor(ticks);
        }
    }

    /// <summary>A turret does nothing at all for a while, whatever it is made of.</summary>
    public void ShutDown(Thing turret, int ticks)
    {
        untilTick[turret] = Mathf.Max(untilTick.GetValueOrDefault(turret), Find.TickManager.TicksGame + ticks);
        lastEnd = Mathf.Max(lastEnd, untilTick[turret]);
    }

    public static bool IsShutDown(Thing turret)
    {
        return Find.TickManager.TicksGame < lastEnd
            && turret.Spawned
            && turret.Map.GetComponent<KnockOuts>().untilTick.TryGetValue(turret, out int until)
            && Find.TickManager.TicksGame < until;
    }

    public override void MapComponentTick()
    {
        if (untilTick.Count == 0 || Find.TickManager.TicksGame % CheckInterval != 0)
        {
            return;
        }

        untilTick.RemoveAll(entry => entry.Value <= Find.TickManager.TicksGame || !entry.Key.Spawned);
        foreach (Thing turret in untilTick.Keys.ToList())
        {
            JamField.ThrowSparks(turret);
            FleckMaker.ThrowSmoke(turret.DrawPos, map, turret.def.size.x * 0.5f);
        }
    }
}
