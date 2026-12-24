using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>A circle on the ground: something is about to happen here. A second circle closes in as the time runs out.</summary>
public class WarningCircle : Thing
{
    private Vector3 center;
    private float radius;
    private bool hostile;
    private int startTick;
    private int endTick;

    public override Vector3 DrawPos => center;

    public static WarningCircle Spawn(Vector3 center, Map map, float radius, int ticks, bool hostile)
    {
        var circle = (WarningCircle)ThingMaker.MakeThing(DeadAirDefOf.DMSDA_WarningCircle);
        circle.center = center;
        circle.radius = radius;
        circle.hostile = hostile;
        circle.startTick = GenTicks.TicksGame;
        circle.endTick = circle.startTick + Mathf.Max(1, ticks);
        GenSpawn.Spawn(circle, center.ToIntVec3(), map);
        return circle;
    }

    /// <summary>Takes one away before its time. Also right for one that is gone already.</summary>
    public static void Clear(WarningCircle circle)
    {
        if (circle is { Destroyed: false })
        {
            circle.Destroy();
        }
    }

    protected override void Tick()
    {
        if (GenTicks.TicksGame >= endTick)
        {
            Destroy();
        }
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        SimpleColor color = hostile ? SimpleColor.Red : SimpleColor.White;
        Vector3 middle = center.WithY(AltitudeLayer.MetaOverlays.AltitudeFor());
        float left = Mathf.InverseLerp(endTick, startTick, GenTicks.TicksGame);
        GenDraw.DrawCircleOutline(middle, radius, color);
        GenDraw.DrawCircleOutline(middle, Mathf.Max(0.1f, radius * left), color);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref center, "center");
        Scribe_Values.Look(ref radius, "radius");
        Scribe_Values.Look(ref hostile, "hostile");
        Scribe_Values.Look(ref startTick, "startTick");
        Scribe_Values.Look(ref endTick, "endTick");
    }
}
