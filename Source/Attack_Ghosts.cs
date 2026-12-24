using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>False echoes of the boss, for everyone to waste their shots on.</summary>
public class Attack_Ghosts : Attack
{
    public override LocalTargetInfo FindTarget()
    {
        return Enemies(def.range).FirstOrDefault();
    }

    protected override void Strike(int tick)
    {
        for (int i = 0; i < def.count; i++)
        {
            SignalGhost.Spawn(def.thing, Pawn, EffectTicks);
        }

        foreach (Building_Turret turret in Enemies(def.range).OfType<Building_Turret>())
        {
            AimAnew(turret);
        }
    }

    /// <summary>Drops its aim and its pause. A jammed turret pauses for so long that it would otherwise miss the ghosts.</summary>
    private void AimAnew(Building_Turret turret)
    {
        Traverse inside = Traverse.Create(turret);
        if (turret.CurrentTarget.Thing == Pawn)
        {
            inside.Method("ResetCurrentTarget").GetValue();
        }

        Traverse pause = inside.Field("burstCooldownTicksLeft");
        if (pause.FieldExists())
        {
            pause.SetValue(0);
        }
    }
}
