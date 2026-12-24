using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>Goes on the DamageDef of a projectile that has a <see cref="CompJamPulse"/>: what the pulse does where the projectile ends.</summary>
public class JamPulseExtension : DefModExtension
{
    public float radius;
    public int jamTicks;

    /// <summary>The game stuns for half a second per point.</summary>
    public float empDamage;

    public EffecterDef effecter;
}

/// <summary>The bolt itself hurts machines only.</summary>
public class DamageWorker_JamBolt : DamageWorker_AddInjury
{
    public override DamageResult Apply(DamageInfo dinfo, Thing thing)
    {
        return IsLiving(thing) ? new DamageResult() : base.Apply(dinfo, thing);
    }

    public static bool IsLiving(Thing thing)
    {
        return thing is Pawn pawn && JamField.MachineHediff(pawn) == null;
    }
}

/// <summary>
/// EMP and jamming for everything round the place where a projectile ends, friend or foe, also behind walls: it is radio.
/// Ends can be a hit, a miss or a shield, with and without Combat Extended.
/// </summary>
public class CompJamPulse : ThingComp
{
    protected virtual Thing Launcher => (parent as Projectile)?.Launcher;

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (previousMap != null && parent.Position.InBounds(previousMap))
        {
            Pulse(parent.Position, previousMap, parent.def.projectile.damageDef.GetModExtension<JamPulseExtension>());
        }
    }

    private void Pulse(IntVec3 center, Map map, JamPulseExtension pulse)
    {
        pulse.effecter?.Spawn(center, map).Cleanup();

        // A list first: what EMP does can change the map
        List<Thing> reached = GenRadial.RadialDistinctThingsAround(center, map, pulse.radius, useCenter: true)
            .Where(thing => thing is Pawn or Building)
            .ToList();
        var emp = new DamageInfo(DamageDefOf.EMP, pulse.empDamage, instigator: Launcher);
        BreakShields(center, map, pulse.radius, emp, reached);
        foreach (Thing thing in reached.Where(thing => !thing.Destroyed))
        {
            if (DamageWorker_JamBolt.IsLiving(thing))
            {
                // Combat Extended's EMP burns the living, so only the shields they wear get it
                ((Pawn)thing).apparel?.WornApparel.ToList().ForEach(worn => worn.CheckPreAbsorbDamage(emp));
            }
            else
            {
                thing.TakeDamage(emp);
            }
        }

        map.GetComponent<JamField>().Hit(reached.Where(thing => thing.Spawned).ToHashSet(), pulse.jamTicks);
    }

    /// <summary>A shield stops the bolt at its edge, out of reach of whoever carries it. The shield itself is in reach.</summary>
    private static void BreakShields(IntVec3 center, Map map, float radius, DamageInfo emp, List<Thing> reached)
    {
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.ProjectileInterceptor).Except(reached).ToList())
        {
            var shield = thing.TryGetComp<CompProjectileInterceptor>();
            if (shield.Active && thing.Position.InHorDistOf(center, radius + shield.Props.radius))
            {
                DamageInfo own = emp; // it wants to be able to change it
                shield.PostPreApplyDamage(ref own, out _);
            }
        }
    }
}

/// <summary>Jams a few things until its time is up.</summary>
public class BoltJam : IJamSource
{
    private readonly HashSet<Thing> targets;
    private readonly int untilTick;

    public BoltJam(HashSet<Thing> targets, int untilTick)
    {
        this.targets = targets;
        this.untilTick = untilTick;
    }

    public bool Expired => Find.TickManager.TicksGame >= untilTick;

    public float Strength => 1f;

    public bool Jams(Thing thing)
    {
        return !Expired && targets.Contains(thing);
    }
}
