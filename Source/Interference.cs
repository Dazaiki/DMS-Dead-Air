using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>Goes on a GameConditionDef that uses <see cref="GameCondition_Interference"/>.</summary>
public class InterferenceExtension : DefModExtension
{
    /// <summary>0 to 1. At 0 only comms are blocked.</summary>
    public float strength;
}

/// <summary>A boss heard from far away: jams the player's side only, before there is anything to fight.</summary>
public class GameCondition_Interference : GameCondition, IJamSource
{
    public float Strength => def.GetModExtension<InterferenceExtension>().strength;

    public bool Jams(Thing thing)
    {
        return thing.Faction == Faction.OfPlayer;
    }
}
