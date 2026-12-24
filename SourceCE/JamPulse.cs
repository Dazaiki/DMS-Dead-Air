using CombatExtended;
using Verse;

namespace DeadAir.CE;

/// <summary>The same pulse for a Combat Extended projectile, which keeps its launcher somewhere else.</summary>
public class CompJamPulseCE : CompJamPulse
{
    protected override Thing Launcher => ((ProjectileCE)parent).launcher;
}
