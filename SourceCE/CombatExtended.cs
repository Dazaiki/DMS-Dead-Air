using CombatExtended;
using UnityEngine;
using Verse;

namespace DeadAir.CE;

/// <summary>The jammer rifle's pulse for a Combat Extended projectile, which keeps its launcher somewhere else.</summary>
public class CompJamPulseCE : CompJamPulse
{
    protected override Thing Launcher => ((ProjectileCE)parent).launcher;
}

/// <summary>Combat Extended fragments for a vanilla projectile, thrown where it ends.</summary>
public class CompStormFragments : CompFragments
{
    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        Throw(parent.Position.ToVector3Shifted(), previousMap, (parent as Projectile)?.Launcher);
    }
}

/// <summary>How sharply a homing rocket turns, in radians per tick. Goes on the projectile.</summary>
public class RocketGuidance : DefModExtension
{
    public float steeringRate = 0.03f;
}

/// <summary>
/// Steers a rocket at its target, up and down as well as sideways. Combat Extended's own homing only steers
/// sideways and levels the flight, so a rocket fired from a tall machine passes over people's heads.
/// </summary>
public class RocketTrajectoryWorker : BallisticsTrajectoryWorker
{
    private const int TicksBeforeSteering = 3;

    public override bool GuidedProjectile => true;

    protected override void ReactiveAcceleration(ProjectileCE projectile)
    {
        LocalTargetInfo target = projectile.intendedTarget;
        if (projectile.FlightTicks < TicksBeforeSteering || target.ThingDestroyed)
        {
            return;
        }

        Vector3 aim = target.Thing?.DrawPos ?? target.Cell.ToVector3Shifted();
        aim.y = projectile.intendedTargetHeight;
        Vector3 path = aim - projectile.ExactPosition;

        // Once past the target it flies on: no turning back
        if (Vector3.Dot(projectile.velocity, path) > 0f)
        {
            float rate = projectile.def.GetModExtension<RocketGuidance>()?.steeringRate ?? 0f;
            projectile.velocity = Vector3.RotateTowards(projectile.velocity, path.normalized * projectile.velocity.magnitude, rate, 0f);
        }
    }
}
