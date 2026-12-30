using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>Automatic turrets change sides for a while. <see cref="StolenTurrets"/> gives them back.</summary>
public class Attack_Hijack : Attack
{
    private List<Thing> turrets = new();

    private IEnumerable<Thing> Candidates => Enemies(def.range).Where(enemy => JamField.IsJammedTurret(enemy, out _));

    public override LocalTargetInfo FindTarget() => Candidates.FirstOrDefault();

    protected override void Prepare(LocalTargetInfo target)
    {
        turrets = Candidates.InRandomOrder().Take(def.count).ToList();
        turrets.ForEach(turret => Mark(turret, turret.def.size.x, WarningTicks));
    }

    protected override void Strike(int tick)
    {
        foreach (Building_Turret turret in turrets.OfType<Building_Turret>().Where(turret => turret.Spawned))
        {
            MapPart<StolenTurrets>.Of(Map).Take(turret, Pawn, EffectTicks);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref turrets, "turrets", LookMode.Reference);
        turrets ??= new List<Thing>();
    }
}

/// <summary>The turrets on one map that fight for someone else for a while, and the way back.</summary>
public class StolenTurrets(Map owner) : MapComponent(owner)
{
    private const int Interval = 15;

    private List<StolenTurret> all = new();

    /// <summary>For a while, or until the thief is stunned, hit by EMP, down or dead.</summary>
    public void Take(Building_Turret turret, Pawn thief, int ticks)
    {
        if (!all.Exists(theft => theft.Turret == turret))
        {
            all.Add(new StolenTurret(turret, thief, ticks));
        }
    }

    public void ReleaseFrom(Pawn thief) => Release(all.FindAll(theft => theft.Thief == thief));

    public void Release(Thing turret) => Release(all.FindAll(theft => theft.Turret == turret));

    public override void MapComponentTick()
    {
        if (all.Count > 0 && GenTicks.TicksGame % Interval == 0)
        {
            Release(all.FindAll(theft => theft.IsOver));
        }
    }

    private void Release(List<StolenTurret> thefts)
    {
        foreach (StolenTurret theft in thefts)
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

/// <summary>
/// Shot down while stolen: the game plans a new one only for what belongs to the player. So it is the player's again
/// right before the game decides, which also knows whether it was shot down or removed.
/// </summary>
[HarmonyPatch(typeof(ThingUtility), nameof(ThingUtility.CheckAutoRebuildOnDestroyed))]
public static class Patch_StolenTurretRebuild
{
    public static void Prefix(Thing thing, Map map)
    {
        if (thing is Building_Turret)
        {
            MapPart<StolenTurrets>.Of(map).Release(thing);
        }
    }
}

/// <summary>A turret that fights for a thief, and everything needed to give it back.</summary>
public class StolenTurret : IExposable
{
    private Building_Turret turret;
    private Faction owner;
    private Pawn thief;
    private int untilTick;
    private bool heldFire;
    private WarningCircle circle;

    public Building_Turret Turret => turret;

    public Pawn Thief => thief;

    // A thief that dashes is off the map for a moment: that does not count
    public bool IsOver =>
        GenTicks.TicksGame >= untilTick || turret is not { Spawned: true }
        || thief is not { Destroyed: false, Dead: false, Downed: false } || thief.stances.stunner.Stunned;

    /// <summary>For loading.</summary>
    public StolenTurret()
    {
    }

    public StolenTurret(Building_Turret turret, Pawn thief, int ticks)
    {
        this.turret = turret;
        this.thief = thief;
        owner = turret.Faction;
        heldFire = Turrets.HoldsFire(turret);
        untilTick = GenTicks.TicksGame + ticks;
        circle = WarningCircle.Spawn(turret.TrueCenter(), turret.Map, turret.def.size.x, ticks, hostile: thief.HostileTo(Faction.OfPlayer));
        ChangeSides(thief.Faction);
    }

    public void GiveBack()
    {
        WarningCircle.Clear(circle);
        if (turret is { Destroyed: false })
        {
            ChangeSides(owner);
            if (heldFire)
            {
                Turrets.HoldFire(turret);
            }
        }
        else
        {
            turret?.SetFactionDirect(owner);
        }
    }

    private void ChangeSides(Faction faction)
    {
        turret.SetFaction(faction);
        Turrets.StartOver(turret);
        if (turret.Spawned)
        {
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
        Scribe_Values.Look(ref heldFire, "heldFire");
        Scribe_References.Look(ref circle, "circle");
    }
}
