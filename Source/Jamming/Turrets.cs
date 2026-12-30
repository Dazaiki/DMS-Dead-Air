using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>All that this mod knows about the inside of a turret, also one of Combat Extended's. The numbers are in DMSDA_JamRules.</summary>
public static class Turrets
{
    // Every class that aims and fires as a turret. Combat Extended has its own.
    private static readonly Type[] Classes =
        new[] { typeof(Building_TurretGun), AccessTools.TypeByName("CombatExtended.Building_TurretGunCE") }.Where(type => type != null).ToArray();

    public static IEnumerable<MethodBase> Methods(string name) => Classes.Select(type => AccessTools.Method(type, name));

    /// <summary>For this moment: knocked out, or cut out by the jamming.</summary>
    public static bool IsDead(Building_Turret turret) => KnockOuts.IsShutDown(turret) || JamField.IsCutOut(turret);

    /// <summary>Drops its pause, and its aim if it is at this. A jammed turret pauses for so long that it would otherwise miss the ghosts.</summary>
    public static void AimAnew(Building_Turret turret, Thing notAt)
    {
        if (turret.CurrentTarget.Thing == notAt)
        {
            ForgetTarget(turret);
        }

        Traverse pause = Traverse.Create(turret).Field("burstCooldownTicksLeft");
        if (pause.FieldExists())
        {
            pause.SetValue(0);
        }
    }

    /// <summary>For one that has changed sides. It would finish its burst, its rockets or the player's order, at whoever is a friend now.</summary>
    public static void StartOver(Building_Turret turret)
    {
        turret.OrderAttack(LocalTargetInfo.Invalid);
        StopBurst(turret.AttackVerb);
        turret.GetComp<CompRocketRack>()?.CancelVolley();
        ForgetTarget(turret);
    }

    public static void StopBurst(Verb verb)
    {
        Action pauseAfterBurst = verb.castCompleteCallback;
        verb.Reset(); // also forgets that call, and without it the gun never pauses again
        verb.castCompleteCallback = pauseAfterBurst;
    }

    /// <summary>The player's order not to shoot. The game drops it as soon as a turret is not the player's.</summary>
    public static bool HoldsFire(Building_Turret turret) => Traverse.Create(turret).Field("holdFire").GetValue<bool>();

    /// <summary>Only for a turret for which <see cref="HoldsFire"/> was true, so it has the field.</summary>
    public static void HoldFire(Building_Turret turret) => Traverse.Create(turret).Field("holdFire").SetValue(true);

    private static void ForgetTarget(Building_Turret turret) => Traverse.Create(turret).Method("ResetCurrentTarget").GetValue();
}

/// <summary>Worse aim. Added to the turret accuracy stat in Patches/DeadAir.xml.</summary>
public class StatPart_Jammed : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (JamField.IsJammedTurret(req.Thing, out float strength))
        {
            JamRulesDef rules = DeadAirDefOf.DMSDA_JamRules;
            val *= 1f - (1f - rules.turretAccuracyFactor) * strength;
            val += rules.turretAccuracyOffset * strength;
        }
    }

    public override string ExplanationPart(StatRequest req) =>
        JamField.IsJammedTurret(req.Thing, out float strength) ? "DMSDA_JammedStat".Translate(strength.ToStringPercent()) : null;
}

/// <summary>Longer pauses between bursts.</summary>
[HarmonyPatch]
public static class Patch_TurretPause
{
    public static IEnumerable<MethodBase> TargetMethods() => Turrets.Methods("BurstCooldownTime");

    public static void Postfix(Building_Turret __instance, ref float __result)
    {
        if (JamField.IsJammedTurret(__instance, out float strength))
        {
            JamRulesDef rules = DeadAirDefOf.DMSDA_JamRules;
            __result += (__result * (rules.turretPauseFactor - 1f) + rules.turretPauseSeconds) * strength;
        }
    }
}

/// <summary>Moments when the turret is dead.</summary>
[HarmonyPatch]
public static class Patch_TurretCutOut
{
    public static IEnumerable<MethodBase> TargetMethods() => Turrets.Methods("get_Active");

    public static void Postfix(Building_Turret __instance, ref bool __result) => __result = __result && !Turrets.IsDead(__instance);
}

/// <summary>A line in the turret's info panel.</summary>
[HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetInspectString))]
public static class Patch_TurretInspect
{
    public static void Postfix(ThingWithComps __instance, ref string __result)
    {
        if (__instance is not Building_Turret turret)
        {
            return;
        }

        string line = Turrets.IsDead(turret) ? "DMSDA_TurretCutOut" : JamField.IsJammedTurret(turret, out _) ? "DMSDA_TurretJammed" : null;
        if (line != null)
        {
            __result = __result.NullOrEmpty() ? line.Translate() : $"{__result}\n{line.Translate()}";
        }
    }
}
