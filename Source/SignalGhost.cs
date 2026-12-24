using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DeadAir;

/// <summary>
/// A flickering false echo. Everyone takes it for the real thing, and one hit ends it.
/// A Building only because the game gives nothing else but pawns a faction.
/// </summary>
public class SignalGhost : Building, IAttackTarget
{
    private const int Reach = 12;
    private const float WatchedFrom = 60f;
    private const int GlideTicks = 25;

    private Pawn source;
    private int endTick;
    private int moveTick;
    private Vector3 from;

    public static void Spawn(ThingDef def, Pawn origin, int ticks)
    {
        var ghost = (SignalGhost)ThingMaker.MakeThing(def);
        ghost.SetFactionDirect(origin.Faction);
        ghost.source = origin;
        ghost.endTick = Find.TickManager.TicksGame + ticks;
        ghost.from = origin.DrawPos;
        GenSpawn.Spawn(ghost, origin.Position, origin.Map);
        ghost.Glide();
    }

    /// <summary>An echo of this thing that the turret could shoot at instead. Null if there is none.</summary>
    public static Thing EchoOf(Thing real, Building_Turret turret)
    {
        return real.Map.listerThings.GetThingsOfType<SignalGhost>()
            .Where(ghost => ghost.source == real && turret.AttackVerb.CanHitTarget(ghost))
            .RandomElementWithFallback();
    }

    // ---------- A target ----------

    Thing IAttackTarget.Thing => this;

    public LocalTargetInfo TargetCurrentlyAimingAt => LocalTargetInfo.Invalid;

    public float TargetPriorityFactor => 1f;

    /// <summary>Everyone shoots at it, but it is no danger when the game asks in general (null).</summary>
    public bool ThreatDisabled(IAttackTargetSearcher disabledFor)
    {
        return disabledFor == null;
    }

    public override void PreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        absorbed = true;
        Vanish();
    }

    private void Vanish()
    {
        if (!Destroyed)
        {
            FleckMaker.ThrowLightningGlow(DrawPos, Map, 2f);
            FleckMaker.ThrowMicroSparks(DrawPos, Map);
            Destroy();
        }
    }

    // ---------- Moving and looks ----------

    public override Vector3 DrawPos =>
        Vector3.Lerp(from, base.DrawPos, (Find.TickManager.TicksGame - moveTick) / (float)GlideTicks);

    protected override void Tick()
    {
        base.Tick();
        int now = Find.TickManager.TicksGame;
        if (now >= endTick)
        {
            Vanish();
        }
        else if (now >= moveTick + GlideTicks && this.IsHashIntervalTick(90))
        {
            Glide();
        }
    }

    private void Glide()
    {
        Map map = Map;
        Thing watcher = map.attackTargetsCache.TargetsHostileToFaction(Faction)
            .Select(target => target.Thing)
            .Where(thing => thing.Position.InHorDistOf(Position, WatchedFrom))
            .RandomElementWithFallback();

        // In front of someone if possible: nobody shoots at a ghost behind a wall
        if (watcher != null && FindCell(cell => GenSight.LineOfSight(watcher.Position, cell, map, skipFirstCell: true), out IntVec3 next)
            || FindCell(_ => true, out next))
        {
            from = DrawPos;
            Rotation = Rot4.FromAngleFlat((next - Position).AngleFlat);
            Position = next;
            moveTick = Find.TickManager.TicksGame;
        }
    }

    private bool FindCell(Predicate<IntVec3> wanted, out IntVec3 cell)
    {
        Map map = Map;
        return CellFinder.TryFindRandomCellNear(Position, map, Reach, c => c.Standable(map) && !c.Fogged(map) && wanted(c), out cell);
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        // Gone for a moment, and never quite in place
        int flicker = Gen.HashCombineInt(thingIDNumber, Find.TickManager.TicksGame / 5) & 7;
        if (flicker != 0)
        {
            drawLoc.x += (flicker - 4) * 0.03f;
            base.DrawAt(drawLoc, flip);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref source, "source");
        Scribe_Values.Look(ref endTick, "endTick");
        Scribe_Values.Look(ref moveTick, "moveTick");
        Scribe_Values.Look(ref from, "from");
    }
}

/// <summary>An automatic turret that picks the boss falls for one of its false signals instead. People may guess right.</summary>
[HarmonyPatch]
public static class Patch_TurretFooled
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        return TurretClasses.Method("TryFindNewTarget");
    }

    public static void Postfix(Building_Turret __instance, ref LocalTargetInfo __result)
    {
        if (__result.Thing is { } real && __instance.GetComp<CompMannable>() == null
            && SignalGhost.EchoOf(real, __instance) is { } echo)
        {
            __result = echo;
        }
    }
}
