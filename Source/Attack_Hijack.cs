using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>Automatic turrets change sides for a while. StolenTurrets gives them back.</summary>
public class Attack_Hijack : Attack
{
    private List<Thing> turrets = new();

    public override LocalTargetInfo FindTarget()
    {
        return Candidates().FirstOrDefault();
    }

    private IEnumerable<Thing> Candidates()
    {
        return Enemies(def.range).Where(enemy => JamField.IsJammedTurret(enemy, out _));
    }

    protected override void Prepare(LocalTargetInfo target)
    {
        turrets = Candidates().InRandomOrder().Take(def.count).ToList();
        foreach (Thing turret in turrets)
        {
            Mark(turret, turret.def.size.x, WarningTicks);
        }
    }

    protected override void Strike(int tick)
    {
        var stolen = Map.GetComponent<StolenTurrets>();
        foreach (Building_Turret turret in turrets.OfType<Building_Turret>().Where(turret => turret.Spawned))
        {
            stolen.Take(turret, Pawn, EffectTicks);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref turrets, "turrets", LookMode.Reference);
        turrets ??= new List<Thing>();
    }
}
