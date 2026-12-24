using System.Collections.Generic;
using System.Linq;
using Fortified;
using RimWorld;
using Verse;

namespace DeadAir;

public class CompProperties_RocketAim : CompProperties
{
    public CompProperties_RocketAim()
    {
        compClass = typeof(CompRocketAim);
    }
}

/// <summary>
/// An enemy's mounted guns go for turrets and mechs first. Without any in sight they pick their own targets, as always.
/// With nobody at all in sight they shoot a way in, one wall at a time.
/// </summary>
public class CompRocketAim : ThingComp
{
    private const int Interval = 60;

    public override void CompTick()
    {
        var pawn = (Pawn)parent;
        if (!pawn.IsHashIntervalTick(Interval) || !pawn.Spawned || pawn.Faction == Faction.OfPlayer)
        {
            return;
        }

        List<Thing> enemies = pawn.Enemies().OrderBy(enemy => enemy.Position.DistanceToSquared(pawn.Position)).ToList();
        foreach (SubTurret gun in pawn.GetComp<CompMultipleTurretGun>().turrets.Where(gun => gun.turret != null))
        {
            List<Thing> inSight = enemies.Where(enemy => gun.CurrentEffectiveVerb.CanHitTarget(enemy)).ToList();
            Thing target = inSight.Count > 0
                ? inSight.FirstOrDefault(enemy => enemy is Building_Turret or Pawn { RaceProps.IsMechanoid: true })
                : WayIn(gun, enemies);
            gun.targetForced = target != null;
            if (target != null)
            {
                gun.currentTarget = target;
            }
        }
    }

    /// <summary>The wall or door between it and the nearest enemy it can shoot a way to. Stays with one until it falls. Null for bare rock.</summary>
    private Thing WayIn(SubTurret gun, List<Thing> enemies)
    {
        bool CanBreak(Thing thing) => thing is { Spawned: true } && IsWall(thing) && gun.CurrentEffectiveVerb.CanHitTarget(thing);

        return gun.targetForced && CanBreak(gun.currentTarget.Thing)
            ? gun.currentTarget.Thing
            : enemies.Select(FirstObstacle).FirstOrDefault(CanBreak);
    }

    private Thing FirstObstacle(Thing enemy)
    {
        return GenSight.PointsOnLineOfSight(parent.Position, enemy.Position)
            .Select(cell => cell.GetEdifice(parent.Map))
            .FirstOrDefault(edifice => edifice?.def.Fillage == FillCategory.Full);
    }

    private static bool IsWall(Thing thing)
    {
        return thing.def is { Fillage: FillCategory.Full, useHitPoints: true, building.isNaturalRock: false };
    }
}
