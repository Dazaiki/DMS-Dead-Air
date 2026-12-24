using HarmonyLib;
using RimWorld;
using Verse;

namespace DeadAir;

[StaticConstructorOnStartup]
public static class DeadAirMod
{
    static DeadAirMod() => new Harmony("dazaiki.dmsdeadair").PatchAll(typeof(DeadAirMod).Assembly);
}

/// <summary>The only defs the code asks for by name. Everything else is linked in XML.</summary>
[DefOf]
public static class DeadAirDefOf
{
    public static JamRulesDef DMSDA_JamRules;
    public static ThingDef DMSDA_WarningCircle;
    public static FleckDef ShockwaveFast;

    static DeadAirDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(DeadAirDefOf));
}

/// <summary>One of this mod's map components, without searching the game's list every time: turrets ask on every tick.</summary>
public static class MapPart<T> where T : MapComponent
{
    private static T last;

    public static T Of(Map map)
    {
        if (last?.map != map)
        {
            last = map.GetComponent<T>();
        }

        return last;
    }
}
