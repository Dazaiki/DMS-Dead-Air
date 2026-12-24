using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DeadAir;

/// <summary>A jet-assisted dash in a straight line, never through or over walls. An enemy circles whoever is nearest and never lands on people.</summary>
public class Attack_Dash : Attack
{
    private const float Closest = 14f;
    private const float Farthest = 34f;
    private const float ShortestDash = 8f;
    private const int Tries = 40;

    private IntVec3 landing;

    public override LocalTargetInfo FindTarget()
    {
        if (GenClosest.ClosestThing_Global(Pawn.Position, Enemies(within: 80f)) is not { } enemy)
        {
            return LocalTargetInfo.Invalid;
        }

        LocalTargetInfo blind = LocalTargetInfo.Invalid;
        float now = Pawn.Position.DistanceTo(enemy.Position);
        var ring = new IntRange(GenRadial.NumCellsInRadius(ShortestDash), GenRadial.NumCellsInRadius(def.range) - 1);
        for (int i = 0; i < Tries; i++)
        {
            IntVec3 cell = Pawn.Position + GenRadial.RadialPattern[ring.RandomInRange];
            float distance = cell.DistanceTo(enemy.Position);

            // Too far away to reach the ring in one dash: any step closer is good
            bool goodDistance = distance is >= Closest and <= Farthest || distance > Farthest && distance < now - ShortestDash / 2f;
            if (goodDistance && CanTarget(cell) && !cell.Roofed(Map) && cell.GetFirstPawn(Map) == null)
            {
                // Best is a place from which it can see the enemy
                if (GenSight.LineOfSight(cell, enemy.Position, Map, skipFirstCell: true))
                {
                    return cell;
                }

                blind = cell;
            }
        }

        return blind;
    }

    public override bool CanTarget(LocalTargetInfo target) =>
        base.CanTarget(target) && JumpUtility.ValidJumpTarget(Pawn, Map, target.Cell) && Sees(target.Cell);

    protected override void Prepare(LocalTargetInfo target) => landing = target.Cell;

    /// <summary>The pawn is off the map from here until it lands.</summary>
    protected override void Strike(int tick)
    {
        // The flyer keeps the way the pawn faces
        Pawn.Rotation = Rot4.FromAngleFlat((landing - Pawn.Position).AngleFlat);
        var verb = new VerbProperties { soundLanding = def.thing.soundImpactDefault, flyWithCarriedThing = true };
        JumpUtility.DoJump(Pawn, landing, null, verb, pawnFlyerOverride: def.thing);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref landing, "landing");
    }
}

/// <summary>Leaves dust and flames behind the dashing mech.</summary>
public class DashFlyer : PawnFlyer
{
    protected override void TickInterval(int delta)
    {
        if (this.IsHashIntervalTick(2))
        {
            FleckMaker.ThrowDustPuffThick(DrawPos, Map, 2f, Color.white);
            FleckMaker.ThrowFireGlow(DrawPos, Map, 1.2f);
        }

        base.TickInterval(delta);
    }
}
