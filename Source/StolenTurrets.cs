using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>The turrets on one map that fight for someone else for a while, and the way back.</summary>
public class StolenTurrets : MapComponent
{
    private const int CheckInterval = 15;

    private List<StolenTurret> all = new();

    public StolenTurrets(Map map) : base(map)
    {
    }

    /// <summary>For a while, or until the thief is stunned, hit by EMP, down or dead.</summary>
    public void Take(Building_Turret turret, Pawn thief, int ticks)
    {
        if (all.All(theft => theft.Turret != turret))
        {
            all.Add(new StolenTurret(turret, thief, Find.TickManager.TicksGame + ticks));
        }
    }

    public void ReleaseFrom(Pawn thief)
    {
        Release(theft => theft.Thief == thief);
    }

    public override void MapComponentTick()
    {
        if (all.Count > 0 && Find.TickManager.TicksGame % CheckInterval == 0)
        {
            Release(theft => theft.IsOver);
        }
    }

    private void Release(Predicate<StolenTurret> which)
    {
        foreach (StolenTurret theft in all.FindAll(which))
        {
            theft.GiveBack();
            all.Remove(theft);
        }
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref all, "stolenTurrets", LookMode.Deep);
        all ??= new List<StolenTurret>();
    }
}

/// <summary>A turret that fights for a thief, and everything needed to give it back. Kept by <see cref="StolenTurrets"/>.</summary>
public class StolenTurret : IExposable
{
    private const int RestartTicks = 60;

    private Building_Turret turret;
    private Faction owner;
    private Pawn thief;
    private int untilTick;
    private WarningCircle circle;

    public Building_Turret Turret => turret;

    public Pawn Thief => thief;

    // A thief that dashes is off the map for a moment: that does not count
    public bool IsOver =>
        Find.TickManager.TicksGame >= untilTick
        || turret is not { Spawned: true }
        || thief is null or { Destroyed: true } or { Dead: true } or { Downed: true }
        || thief.stances.stunner.Stunned;

    /// <summary>For loading.</summary>
    public StolenTurret()
    {
    }

    public StolenTurret(Building_Turret turret, Pawn thief, int untilTick)
    {
        this.turret = turret;
        this.thief = thief;
        this.untilTick = untilTick;
        owner = turret.Faction;
        circle = WarningCircle.Spawn(
            turret.TrueCenter(),
            turret.Map,
            turret.def.size.x,
            untilTick - Find.TickManager.TicksGame,
            hostile: thief.HostileTo(Faction.OfPlayer));
        ChangeSides(thief.Faction);
    }

    public void GiveBack()
    {
        if (circle is { Destroyed: false })
        {
            circle.Destroy();
        }

        if (turret is { Destroyed: false })
        {
            ChangeSides(owner);
        }
    }

    private void ChangeSides(Faction faction)
    {
        // A target the player picked would be kept
        turret.OrderAttack(LocalTargetInfo.Invalid);
        turret.SetFaction(faction);
        if (turret.Spawned)
        {
            // It would finish its burst, or the aiming for the next one, at whoever is a friend now.
            // A turret that is dead for a moment forgets its target.
            turret.AttackVerb.Reset();
            turret.Map.GetComponent<KnockOuts>().ShutDown(turret, RestartTicks);
            FleckMaker.ThrowLightningGlow(turret.DrawPos, turret.Map, 2f);
            FleckMaker.ThrowMicroSparks(turret.DrawPos, turret.Map);
        }
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref turret, "turret");
        Scribe_References.Look(ref owner, "owner");
        Scribe_References.Look(ref thief, "thief");
        Scribe_Values.Look(ref untilTick, "untilTick");
        Scribe_References.Look(ref circle, "circle");
    }
}
