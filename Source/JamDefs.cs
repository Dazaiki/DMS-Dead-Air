using System.Collections.Generic;
using Verse;

namespace DeadAir;

/// <summary>What jamming does, in numbers. There is one of these: DMSDA_JamRules in Defs/Jamming.xml.</summary>
public class JamRulesDef : Def
{
    // Pawns
    public HediffDef mechHediff;
    public HediffDef implantHediff;
    public float loadPerImplant = 0.1f;

    // Turrets: accuracy is multiplied by the factor, then the offset is added
    public float turretAccuracyFactor = 1f;
    public float turretAccuracyOffset;

    // Turrets: the pause between bursts is multiplied by the factor, then the seconds are added
    public float turretPauseFactor = 1f;
    public float turretPauseSeconds;

    // Turrets: dead for this many ticks of every cycle
    public int cutOutTicks;
    public int cutOutCycleTicks = 600;
}

/// <summary>
/// Optional. Changes how one race, turret, comms console or implant reacts to jamming.
/// Goes in the modExtensions of its ThingDef, or of the implant's HediffDef.
/// </summary>
public class JamResponse : DefModExtension
{
    /// <summary>0 is immune, 1 is normal, 2 is twice as strong. For an implant: how many implants it counts as.</summary>
    public float factor = 1f;

    /// <summary>Races only. Makes it a machine: the whole body is jammed with this hediff, and implants are not counted.</summary>
    public HediffDef hediff;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors())
        {
            yield return error;
        }

        if (hediff != null && !hediff.HasComp(typeof(HediffComp_Disappears)))
        {
            yield return $"{hediff.defName} needs HediffCompProperties_Disappears, or the jamming never ends";
        }
    }
}
