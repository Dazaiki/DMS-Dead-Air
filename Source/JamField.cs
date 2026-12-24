using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>
/// Something that jams: a Cicada, the interference that announces one, or a jammer bolt.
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
/// All jamming on one map. Turrets and comms ask it when they need to know (see JamPatches.cs);
/// pawns are given a hediff by it, again and again for as long as they are jammed.
/// </summary>
public class JamField : MapComponent
{
    private const int PulseInterval = 120; // a multiple of the refresh
    private const int RefreshInterval = 30;

    // Not saved: every source adds itself again when it spawns, and a bolt's few seconds are not worth keeping
    private readonly List<IJamSource> sources = new();

    // The sources above and the jamming game conditions, in one list that is quick to go through.
    // Game conditions do not add themselves: they are picked up at the next refresh.
    private readonly List<IJamSource> allSources = new();

    public JamField(Map map) : base(map)
    {
    }

    private static JamRulesDef Rules => DeadAirDefOf.DMSDA_JamRules;

    // ---------- Sources ----------

    public void Add(IJamSource source)
    {
        sources.Add(source);
        Refresh();
    }

    public void Remove(IJamSource source)
    {
        sources.Remove(source);
        Refresh();
    }

    private void Refresh()
    {
        sources.RemoveAll(source => source is BoltJam { Expired: true });
        allSources.Clear();
        allSources.AddRange(sources);
        allSources.AddRange(map.gameConditionManager.ActiveConditions.OfType<IJamSource>());
    }

    /// <summary>Jams these things at full strength for a while, starting now.</summary>
    public void Hit(HashSet<Thing> things, int ticks)
    {
        Add(new BoltJam(things, Find.TickManager.TicksGame + ticks));
        foreach (Pawn pawn in things.OfType<Pawn>())
        {
            Pulse(pawn);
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

        List<IJamSource> all = thing.Map.GetComponent<JamField>().allSources;
        if (all.Count == 0)
        {
            return false;
        }

        float factor = thing.def.GetModExtension<JamResponse>()?.factor ?? 1f;
        if (factor <= 0f)
        {
            return false;
        }

        bool jammed = false;
        foreach (IJamSource source in all)
        {
            if (source.Jams(thing))
            {
                jammed = true;
                strength = Mathf.Max(strength, source.Strength);
            }
        }

        strength = Mathf.Clamp01(strength * factor);
        return jammed;
    }

    /// <summary>The same for turrets that aim by themselves. A turret with a person behind it is not affected.</summary>
    public static bool IsJammedTurret(Thing thing, out float strength)
    {
        strength = 0f;
        return IsAutomaticTurret(thing) && IsJammed(thing, out strength) && strength > 0f;
    }

    public static bool IsAutomaticTurret(Thing thing)
    {
        return thing is Building_Turret turret && turret.GetComp<CompMannable>() == null;
    }

    /// <summary>A jammed turret goes dead for a moment, again and again, each in its own rhythm.</summary>
    public static bool IsBetweenSignals(Thing thing)
    {
        // Every turret asks this on every tick, so the cheap question comes first: is it this turret's moment at all?
        // PositiveMod, because the offset is a large negative number for practically every thing.
        int moment = GenMath.PositiveMod(Find.TickManager.TicksGame + thing.HashOffset(), Rules.cutOutCycleTicks);
        return moment < Rules.cutOutTicks
            && IsJammedTurret(thing, out float strength)
            && moment < Rules.cutOutTicks * strength;
    }

    // ---------- Every tick ----------

    public override void MapComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % RefreshInterval != 0)
        {
            return;
        }

        Refresh();
        if (allSources.Count == 0)
        {
            return;
        }

        Spark();
        if (now % PulseInterval == 0)
        {
            // A copy: being jammed can down a pawn, which changes the map's own list
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
            {
                Pulse(pawn);
            }
        }
    }

    /// <summary>Sparks on every turret that is cut out, so that the player can see it.</summary>
    private void Spark()
    {
        foreach (Thing turret in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial))
        {
            if (IsBetweenSignals(turret))
            {
                ThrowSparks(turret);
            }
        }
    }

    public static void ThrowSparks(Thing turret)
    {
        float size = turret.def.size.x;
        FleckMaker.ThrowMicroSparks(turret.DrawPos + Gen.RandomHorizontalVector(size * 0.4f), turret.Map);
        FleckMaker.ThrowLightningGlow(turret.DrawPos, turret.Map, size * 0.5f);
    }

    // ---------- Pawns ----------

    /// <summary>Gives a jammed pawn its hediff, or renews it. The hediff runs out by itself once this stops.</summary>
    private static void Pulse(Pawn pawn)
    {
        if (!IsJammed(pawn, out float strength))
        {
            return;
        }

        HediffDef def = MachineHediff(pawn);
        if (def == null)
        {
            def = Rules.implantHediff;
            strength *= ImplantLoad(pawn);
        }

        if (strength > 0f)
        {
            Hediff hediff = pawn.health.GetOrAddHediff(def);
            hediff.Severity = strength;
            hediff.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
        }
    }

    /// <summary>What jams this pawn as a whole, if it is a machine. Null for anyone who is jammed only through implants.</summary>
    public static HediffDef MachineHediff(Pawn pawn)
    {
        return pawn.def.GetModExtension<JamResponse>()?.hediff
            ?? (pawn.RaceProps.IsMechanoid ? Rules.mechHediff : null);
    }

    /// <summary>0 without implants, 1 with enough of them to feel the full strength.</summary>
    public static float ImplantLoad(Pawn pawn)
    {
        return Mathf.Clamp01(pawn.health.hediffSet.hediffs.Sum(hediff => ImplantWeight(hediff.def)) * Rules.loadPerImplant);
    }

    /// <summary>
    /// How many implants this one counts as. The game's own count includes peg legs and grown flesh,
    /// which have nothing to jam. Archotech parts are beyond any jammer. Many modded implants name no tech level: those do count.
    /// </summary>
    private static float ImplantWeight(HediffDef def)
    {
        if (def.GetModExtension<JamResponse>() is { } response)
        {
            return response.factor;
        }

        bool electronic = def.countsAsAddedPartOrImplant
            && !def.organicAddedBodypart
            && def.spawnThingOnRemoved?.techLevel is not (TechLevel.Neolithic or TechLevel.Medieval or TechLevel.Archotech);
        return electronic ? 1f : 0f;
    }
}
