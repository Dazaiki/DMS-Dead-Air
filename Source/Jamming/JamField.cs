using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>
/// Something that jams, such as a Cicada or the interference that announces one.
/// A game condition that implements this works by itself. Anything else adds itself to the map's <see cref="JamField"/>.
/// </summary>
public interface IJamSource
{
    /// <summary>True while the source is running and this thing is one of its targets.</summary>
    bool Jams(Thing thing);

    /// <summary>0 to 1. At 0 only comms are blocked.</summary>
    float Strength { get; }
}

/// <summary>
/// All jamming on one map. Turrets and comms ask it when they need to know (Turrets.cs, Comms.cs);
/// pawns are given a hediff by it, again and again for as long as they are jammed.
/// </summary>
public class JamField(Map owner) : MapComponent(owner)
{
    private const int Interval = 30;
    private const int PawnInterval = 120; // a multiple of the other

    // Nothing here is saved: sources add themselves again when they spawn
    private readonly List<IJamSource> added = new();
    private readonly List<IJamSource> sources = new(); // those, and the game conditions that jam
    private readonly List<GameCondition> conditions = new(); // only used while looking for those
    private readonly Countdown hit = new(); // jammed for a few seconds, by a bolt or an overload

    private static JamRulesDef Rules => DeadAirDefOf.DMSDA_JamRules;

    private bool Quiet => sources.Count == 0 && !hit.Any;

    // ---------- Sources ----------

    public void Add(IJamSource source)
    {
        added.Add(source);
        Refresh();
    }

    public void Remove(IJamSource source)
    {
        added.Remove(source);
        Refresh();
    }

    /// <summary>Jams these things at full strength for a while, starting now.</summary>
    public void Hit(List<Thing> things, int ticks)
    {
        foreach (Thing thing in things)
        {
            hit.Extend(thing, ticks);
            if (thing is Pawn pawn)
            {
                Jam(pawn);
            }
        }
    }

    /// <summary>Game conditions do not add themselves, so they are looked for: on this map and on the whole world.</summary>
    private void Refresh()
    {
        sources.Clear();
        sources.AddRange(added);
        conditions.Clear();
        map.gameConditionManager.GetAllGameConditionsAffectingMap(map, conditions);
        foreach (GameCondition condition in conditions)
        {
            if (condition is IJamSource source)
            {
                sources.Add(source);
            }
        }
    }

    // ---------- Questions ----------

    /// <summary>Is this thing jammed right now, and how strongly (0 to 1)?</summary>
    public static bool IsJammed(Thing thing, out float strength)
    {
        strength = 0f;
        if (thing is not { Spawned: true })
        {
            return false;
        }

        JamField field = MapPart<JamField>.Of(thing.Map);
        if (field.Quiet)
        {
            return false;
        }

        float sensitivity = Electronics.Sensitivity(thing);
        if (sensitivity <= 0f)
        {
            return false;
        }

        bool jammed = field.hit.Has(thing);
        strength = jammed ? 1f : 0f;
        foreach (IJamSource source in field.sources)
        {
            if (source.Jams(thing))
            {
                jammed = true;
                strength = Mathf.Max(strength, source.Strength);
            }
        }

        strength = Mathf.Clamp01(strength * sensitivity);
        return jammed;
    }

    /// <summary>The same for turrets that aim by themselves.</summary>
    public static bool IsJammedTurret(Thing thing, out float strength)
    {
        strength = 0f;
        return Electronics.IsAutomaticTurret(thing) && IsJammed(thing, out strength) && strength > 0f;
    }

    /// <summary>A jammed turret goes dead for a moment, again and again, each in its own rhythm.</summary>
    public static bool IsCutOut(Thing turret)
    {
        // Every turret asks this on every tick, so the cheap question comes first: is it this one's moment at all?
        // PositiveMod, because the offset is a large negative number for practically every thing.
        int moment = GenMath.PositiveMod(GenTicks.TicksGame + turret.HashOffset(), Rules.cutOutCycleTicks);
        return moment < Rules.cutOutTicks && IsJammedTurret(turret, out float strength) && moment < Rules.cutOutTicks * strength;
    }

    // ---------- Every tick ----------

    public override void MapComponentTick()
    {
        if (GenTicks.TicksGame % Interval != 0)
        {
            return;
        }

        Refresh();
        hit.DropEnded();
        if (Quiet)
        {
            return;
        }

        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.AttackTarget))
        {
            if (thing is Building_Turret && IsCutOut(thing))
            {
                ThrowSparks(thing);
            }
        }

        if (GenTicks.TicksGame % PawnInterval == 0)
        {
            // A copy: being jammed can down a pawn, which changes the map's own list
            map.mapPawns.AllPawnsSpawned.ToList().ForEach(Jam);
        }
    }

    /// <summary>So that the player can see that a turret is dead.</summary>
    public static void ThrowSparks(Thing turret)
    {
        float size = turret.def.size.x;
        FleckMaker.ThrowMicroSparks(turret.DrawPos + Gen.RandomHorizontalVector(size * 0.4f), turret.Map);
        FleckMaker.ThrowLightningGlow(turret.DrawPos, turret.Map, size * 0.5f);
    }

    /// <summary>Gives a jammed pawn its hediff, or renews it. The hediff runs out by itself once this stops.</summary>
    private static void Jam(Pawn pawn)
    {
        if (!IsJammed(pawn, out float strength))
        {
            return;
        }

        HediffDef machine = Electronics.MachineHediff(pawn);
        strength *= machine != null ? 1f : Electronics.ImplantLoad(pawn);
        if (strength > 0f)
        {
            Hediff hediff = pawn.health.GetOrAddHediff(machine ?? Rules.implantHediff);
            hediff.Severity = strength;
            hediff.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
        }
    }
}
