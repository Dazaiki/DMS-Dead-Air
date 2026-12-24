using RimWorld;
using UnityEngine;
using Verse;

namespace DeadAir;

public class HediffCompProperties_FadeByClock : HediffCompProperties
{
    public float days = 1f;

    public HediffCompProperties_FadeByClock()
    {
        compClass = typeof(HediffComp_FadeByClock);
    }
}

/// <summary>
/// Severity runs from 1 to 0 in a fixed time. It is worked out from the clock, so nothing else can heal it early:
/// in a test the ringing ears were nearly gone at once, and what lowered them is not known.
/// </summary>
public class HediffComp_FadeByClock : HediffComp
{
    private const int Interval = 60;
    private const float Suspicious = 0.05f;

    private int startTick;

    private float Due =>
        1f - (Find.TickManager.TicksGame - startTick) / (((HediffCompProperties_FadeByClock)props).days * GenDate.TicksPerDay);

    public override void CompPostMake()
    {
        startTick = Find.TickManager.TicksGame;
    }

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        if (!Pawn.IsHashIntervalTick(Interval, delta))
        {
            return;
        }

        float change = Mathf.Max(0f, Due) - parent.Severity;
        if (change > Suspicious)
        {
            Log.WarningOnce($"[Dead Air] Something else lowered {parent.def.defName} on {Pawn} to {parent.Severity:0.00}; put back.", 731904522);
        }

        severityAdjustment += change;
    }

    public override void CompExposeData()
    {
        Scribe_Values.Look(ref startTick, "startTick");
    }
}
