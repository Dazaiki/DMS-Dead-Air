using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DeadAir;

/// <summary>
/// A jet-assisted dash in a straight line, never through or over walls. An enemy keeps its distance with it: away from whoever
/// comes too close, after whoever is too far, and sideways to spoil the aim of an enemy that stands still. Never lands on people.
/// </summary>
public class Attack_Dash : Attack
{
    private const float ShortestDash = 8f;
    private const float WorthIt = ShortestDash / 2f; // cells closer to the right distance
    private const int Tries = 40;
    private const float WidestTurn = 60f; // degrees off the ideal direction, for when that is blocked

    private IntVec3 landing;

    public override LocalTargetInfo FindTarget()
    {
        List<Thing> enemies = Enemies(within: 80f);
        if (enemies.Count == 0)
        {
            return LocalTargetInfo.Invalid;
        }

        FloatRange keep = def.keepDistance;
        float Nearest(IntVec3 cell) => enemies.Min(enemy => cell.DistanceTo(enemy.Position));
        float Off(float distance) => Mathf.Max(keep.min - distance, distance - keep.max, 0f);

        Thing enemy = enemies.MinBy(enemy => enemy.Position.DistanceToSquared(Pawn.Position));
        float now = Mathf.Max(1f, enemy.Position.DistanceTo(Pawn.Position));
        if (keep.Includes(now) && enemy is Pawn { pather.MovingNow: true })
        {
            return LocalTargetInfo.Invalid;
        }

        LocalTargetInfo blind = LocalTargetInfo.Invalid;
        Vector3 towards = (enemy.Position - Pawn.Position).ToVector3().normalized;
        int side = Rand.Sign;
        for (int i = 0; i < Tries; i++)
        {
            float length = Rand.Range(ShortestDash, def.range);
            float wanted = now < keep.min ? now + length : now > keep.max ? now - length : now;

            // Here, there and the enemy make a triangle, and its sides give the direction: straight away, straight at it, or
            // sideways for the same distance. Every other try goes to the other side.
            float cos = (now * now + length * length - wanted * wanted) / (2f * now * length);
            float aside = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg * (i % 2 == 0 ? side : -side);
            float turn = Rand.Range(-WidestTurn, WidestTurn) * i / Tries;
            IntVec3 cell = (Pawn.Position.ToVector3Shifted() + towards.RotatedBy(aside + turn) * length).ToIntVec3();

            // Not always there in one dash: a good step nearer to it will do
            float off = Off(Nearest(cell));
            bool goodDistance = off == 0f || off <= Off(now) - WorthIt;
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
        // Something can remove the mech in mid-air. The base game would then log an error every tick, for good.
        if (FlyingPawn == null)
        {
            Destroy();
            return;
        }

        if (this.IsHashIntervalTick(2))
        {
            FleckMaker.ThrowDustPuffThick(DrawPos, Map, 2f, Color.white);
            FleckMaker.ThrowFireGlow(DrawPos, Map, 1.2f);
        }

        base.TickInterval(delta);
    }
}
