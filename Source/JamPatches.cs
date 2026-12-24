using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DeadAir;

// What a jammed turret or comms console does differently. The questions are answered in JamField.cs and KnockOuts.cs,
// the numbers are in DMSDA_JamRules.

/// <summary>Every class that aims and fires as a turret. Combat Extended has its own.</summary>
public static class TurretClasses
{
    private static readonly Type[] All =
        new[] { typeof(Building_TurretGun), AccessTools.TypeByName("CombatExtended.Building_TurretGunCE") }
            .Where(type => type != null)
            .ToArray();

    public static IEnumerable<MethodBase> Method(string name)
    {
        return All.Select(type => AccessTools.Method(type, name));
    }

    public static IEnumerable<MethodBase> Getter(string name)
    {
        return All.Select(type => AccessTools.PropertyGetter(type, name));
    }

    /// <summary>For this moment: knocked out, or cut out by the jamming.</summary>
    public static bool IsDead(Thing turret)
    {
        return KnockOuts.IsShutDown(turret) || JamField.IsBetweenSignals(turret);
    }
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

    public override string ExplanationPart(StatRequest req)
    {
        return JamField.IsJammedTurret(req.Thing, out float strength)
            ? "DMSDA_JammedStat".Translate(strength.ToStringPercent())
            : null;
    }
}

/// <summary>Longer pauses between bursts.</summary>
[HarmonyPatch]
public static class Patch_TurretPause
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        return TurretClasses.Method("BurstCooldownTime");
    }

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
    public static IEnumerable<MethodBase> TargetMethods()
    {
        return TurretClasses.Getter("Active");
    }

    public static void Postfix(Building_Turret __instance, ref bool __result)
    {
        if (__result && TurretClasses.IsDead(__instance))
        {
            __result = false;
        }
    }
}

/// <summary>A line in the turret's info panel.</summary>
[HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetInspectString))]
public static class Patch_TurretInspect
{
    public static void Postfix(ThingWithComps __instance, ref string __result)
    {
        bool cutOut = __instance is Building_Turret && TurretClasses.IsDead(__instance);
        if (!cutOut && !JamField.IsJammedTurret(__instance, out _))
        {
            return;
        }

        string line = cutOut ? "DMSDA_TurretCutOut".Translate() : "DMSDA_TurretJammed".Translate();
        __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
    }
}

/// <summary>A jammed comms console cannot be used.</summary>
[HarmonyPatch(typeof(Building_CommsConsole), nameof(Building_CommsConsole.CanUseCommsNow), MethodType.Getter)]
public static class Patch_DeadComms
{
    public static void Postfix(Building_CommsConsole __instance, ref bool __result)
    {
        __result &= !JamField.IsJammed(__instance, out _);
    }
}

/// <summary>Says why. Without a reason, the game logs an error for a console that has power but cannot be used.</summary>
[HarmonyPatch(typeof(Building_CommsConsole), "GetFailureReason")]
public static class Patch_DeadCommsReason
{
    public static bool Prefix(Building_CommsConsole __instance, ref FloatMenuOption __result)
    {
        if (JamField.IsJammed(__instance, out _))
        {
            __result = new FloatMenuOption("DMSDA_CommsJammed".Translate(), null);
        }

        return __result == null;
    }
}
