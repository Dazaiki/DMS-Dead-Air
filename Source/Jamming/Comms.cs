using HarmonyLib;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>A jammed comms console cannot be used.</summary>
[HarmonyPatch(typeof(Building_CommsConsole), nameof(Building_CommsConsole.CanUseCommsNow), MethodType.Getter)]
public static class Patch_DeadComms
{
    public static void Postfix(Building_CommsConsole __instance, ref bool __result) => __result = __result && !JamField.IsJammed(__instance, out _);
}

/// <summary>Says why. Without a reason, the game logs an error for a console that has power but cannot be used.</summary>
[HarmonyPatch(typeof(Building_CommsConsole), "GetFailureReason")]
public static class Patch_DeadCommsReason
{
    public static bool Prefix(Building_CommsConsole __instance, ref FloatMenuOption __result)
    {
        if (!JamField.IsJammed(__instance, out _))
        {
            return true;
        }

        __result = new FloatMenuOption("DMSDA_CommsJammed".Translate(), null);
        return false;
    }
}
