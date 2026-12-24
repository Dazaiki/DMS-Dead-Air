using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>Harder than jamming: electronics on one map that are dead for a while, whatever jams or does not jam them.</summary>
public class KnockOuts(Map owner) : MapComponent(owner)
{
    private const int Interval = 30;

    private readonly Countdown dead = new();

    public static bool IsShutDown(Thing turret) => turret.Spawned && MapPart<KnockOuts>.Of(turret.Map).dead.Has(turret);

    /// <summary>A turret does nothing at all for a while, whatever it is made of.</summary>
    public void ShutDown(Thing turret, int ticks) => dead.Extend(turret, ticks);

    /// <summary>Would <see cref="Overload"/> do anything to it?</summary>
    public static bool CanBeOverloaded(Thing thing) =>
        Electronics.Sensitivity(thing) > 0f
        && (thing is Pawn pawn ? !Electronics.IsLiving(pawn) || Electronics.ImplantLoad(pawn) > 0f : Electronics.IsAutomaticTurret(thing));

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
        else if (!Electronics.IsLiving(pawn))
        {
            pawn.stances.stunner.StunFor(ticks, instigator);
        }
        else
        {
            MapPart<JamField>.Of(map).Hit([pawn], ticks);
            pawn.stances.stunner.StunFor(Mathf.CeilToInt(ticks * Electronics.ImplantLoad(pawn)), instigator);
            pawn.stances.stagger.StaggerFor(ticks);
        }
    }

    public override void MapComponentTick()
    {
        if (!dead.Any || GenTicks.TicksGame % Interval != 0)
        {
            return;
        }

        dead.DropEnded();
        foreach (Thing turret in dead.Things.Where(turret => turret.Spawned))
        {
            JamField.ThrowSparks(turret);
            FleckMaker.ThrowSmoke(turret.DrawPos, map, turret.def.size.x * 0.5f);
        }
    }
}
