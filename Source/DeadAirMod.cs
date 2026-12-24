using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>Starts the mod: applies every Harmony patch in this assembly.</summary>
[StaticConstructorOnStartup]
public static class DeadAirMod
{
    static DeadAirMod()
    {
        new Harmony("dazaiki.dmsdeadair").PatchAll(Assembly.GetExecutingAssembly());
    }
}

/// <summary>The only defs the code asks for by name. Everything else is linked in XML.</summary>
[DefOf]
public static class DeadAirDefOf
{
    public static JamRulesDef DMSDA_JamRules;
    public static ThingDef DMSDA_WarningCircle;
    public static FleckDef ShockwaveFast;

    static DeadAirDefOf()
    {
        DefOfHelper.EnsureInitializedInCtor(typeof(DeadAirDefOf));
    }
}
