using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>
/// A second gun on a turret that never picks its own targets: it fires once per order, then reloads.
/// The gun is the turretDef of its CompProperties_TurretGun; the reload time is that gun's defaultCooldownTime.
/// </summary>
public class CompRocketRack : CompTurretGun
{
    private bool Powered => parent.GetComp<CompPowerTrader>()?.PowerOn ?? true;

    private bool Firing => AttackVerb.state == VerbState.Bursting;

    private bool Reloading => burstCooldownTicksLeft > 0;

    /// <summary>Replaces the base game's version, which looks for targets.</summary>
    public override void CompTick()
    {
        AttackVerb.VerbTick();
        if (!Firing && Reloading)
        {
            burstCooldownTicksLeft--;
        }
    }

    /// <summary>In a node of its own: the turret saves its main gun and target under the same names, in the same place.</summary>
    public override void PostExposeData()
    {
        // A save from before the node existed has no rack to load
        if (gun == null && Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            PostPostMake();
        }

        if (gun == null && Scribe.mode == LoadSaveMode.ResolvingCrossRefs || !Scribe.EnterNode("deadAirRocketRack"))
        {
            return;
        }

        try
        {
            base.PostExposeData();
        }
        finally
        {
            Scribe.ExitNode();
        }
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent.Faction != Faction.OfPlayer)
        {
            yield break;
        }

        int reloadTicks = AttackVerb.verbProps.defaultCooldownTime.SecondsToTicks();
        var fire = new Command_Action
        {
            defaultLabel = "DMSDA_FireRockets".Translate(),
            defaultDesc = "DMSDA_FireRocketsDesc".Translate(reloadTicks.ToStringTicksToPeriod()),
            icon = gun.def.uiIcon,
            action = PickTarget,
        };
        if (!Powered)
        {
            fire.Disable("NoPower".Translate());
        }
        else if (Firing || Reloading)
        {
            fire.Disable("DMSDA_Reloading".Translate(burstCooldownTicksLeft.ToStringSecondsFromTicks()));
        }

        yield return fire;
    }

    private void PickTarget()
    {
        Find.Targeter.BeginTargeting(
            targetParams: AttackVerb.verbProps.targetParams,
            action: target => AttackVerb.TryStartCastOn(target, nonInterruptingSelfCast: true),
            highlightAction: target =>
            {
                AttackVerb.verbProps.DrawRadiusRing(parent.Position, AttackVerb);
                if (target.IsValid)
                {
                    GenDraw.DrawTargetHighlight(target);
                }
            },
            targetValidator: target => AttackVerb.CanHitTarget(target));
    }
}
