using System.Collections.Generic;
using System.Linq;
using Fortified;
using RimWorld;
using Verse;
using Verse.AI;

namespace DeadAir;

public class CompProperties_RocketAim : CompProperties
{
    public CompProperties_RocketAim() => compClass = typeof(CompRocketAim);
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

        List<Thing> enemies = pawn.Enemies();
        enemies.SortBy(enemy => enemy.Position.DistanceToSquared(pawn.Position));
        foreach (SubTurret gun in pawn.GetComp<CompMultipleTurretGun>().turrets.Where(gun => gun.turret != null))
        {
            Thing target = Target(gun, enemies);
            gun.targetForced = target != null;
            if (target != null)
            {
                gun.currentTarget = target;
            }
        }
    }

    /// <summary>What the gun must shoot at. Null: whatever it likes.</summary>
    private Thing Target(SubTurret gun, List<Thing> enemies)
    {
        // Both questions: under Combat Extended a tall machine can "hit" people over a wall that its gun will not shoot across
        bool InSight(Thing enemy) => gun.CurrentEffectiveVerb.CanHitTarget(enemy) && parent.CanSee(enemy);

        // Machines first, and no further than the nearest in sight: with many enemies this is the dearest question the mod asks
        return enemies.Find(enemy => enemy is (Building_Turret or Pawn { RaceProps.IsMechanoid: true }) && InSight(enemy))
            ?? (enemies.Exists(InSight) ? null : WayIn(gun, enemies));
    }

    /// <summary>The wall or door between it and the nearest enemy it can shoot a way to. Stays with one until it falls. Null for bare rock.</summary>
    private Thing WayIn(SubTurret gun, List<Thing> enemies)
    {
        bool CanBreak(Thing thing) =>
            thing is { Spawned: true, def: { Fillage: FillCategory.Full, useHitPoints: true, building.isNaturalRock: false } }
            && gun.CurrentEffectiveVerb.CanHitTarget(thing);

        Thing current = gun.currentTarget.Thing;
        return gun.targetForced && CanBreak(current) ? current : enemies.Select(FirstObstacle).FirstOrDefault(CanBreak);
    }

    private Thing FirstObstacle(Thing enemy) =>
        GenSight.PointsOnLineOfSight(parent.Position, enemy.Position)
            .Select(cell => cell.GetEdifice(parent.Map)).FirstOrDefault(edifice => edifice?.def.Fillage == FillCategory.Full);
}
