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
        if (Firing && WhyDead() != null)
        {
            CancelVolley();
        }

        AttackVerb.VerbTick();
        if (!Firing && Reloading)
        {
            burstCooldownTicksLeft--;
        }
    }

    /// <summary>Rockets that have not left yet stay where they are. Then it reloads, as after a full volley.</summary>
    public void CancelVolley()
    {
        if (Firing)
        {
            Turrets.StopBurst(AttackVerb);
            AttackVerb.castCompleteCallback();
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
        if (WhyNot() is { } reason)
        {
            fire.Disable(reason);
        }

        yield return fire;
    }

    /// <summary>Why the turret can do nothing at all. Null if it can.</summary>
    private string WhyDead() =>
        !Powered ? "NoPower".Translate().ToString() : KnockOuts.IsShutDown(parent) ? "DMSDA_TurretCutOut".Translate().ToString() : null;

    /// <summary>Why it cannot fire right now. Null if it can.</summary>
    private string WhyNot() =>
        WhyDead() ?? (Firing || Reloading ? "DMSDA_Reloading".Translate(burstCooldownTicksLeft.ToStringSecondsFromTicks()).ToString() : null);

    /// <summary>Asked again at the click: while the player was aiming, the turret can have been stolen or knocked out.</summary>
    private bool CanFireAt(LocalTargetInfo target) =>
        parent.Faction == Faction.OfPlayer && parent.Map == Find.CurrentMap && WhyNot() == null && AttackVerb.CanHitTarget(target);

    private void PickTarget() => Find.Targeter.BeginTargeting(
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
        targetValidator: CanFireAt);
}
