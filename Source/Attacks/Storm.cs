using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>Many light rockets that come down over an area in sight. A circle marks every place where one will land.</summary>
public class Attack_Storm : Attack
{
    private const int TicksBetweenRockets = 6;

    private List<IntVec3> cells = new();

    protected override int StrikeTicks => Mathf.Max(1, cells.Count * TicksBetweenRockets);

    /// <summary>The enemy with the most others round it.</summary>
    public override LocalTargetInfo FindTarget()
    {
        List<Thing> enemies = Enemies(def.range);
        enemies.RemoveAll(enemy => !CanLand(enemy.Position));
        return enemies.Count == 0
            ? LocalTargetInfo.Invalid
            : enemies.MaxBy(enemy => enemies.Count(other => other.Position.InHorDistOf(enemy.Position, def.radius)));
    }

    public override bool CanTarget(LocalTargetInfo target) => base.CanTarget(target) && CanLand(target.Cell);

    private bool CanLand(IntVec3 cell) => cell.GetRoof(Map) is not { isThickRoof: true } && Sees(cell);

    protected override void Prepare(LocalTargetInfo target)
    {
        ProjectileProperties rocket = def.thing.projectile;
        cells = GenRadial.RadialCellsAround(target.Cell, def.radius, useCenter: true)
            .Where(cell => cell.InBounds(Map) && CanLand(cell)).InRandomOrder().Take(def.count).ToList();
        for (int i = 0; i < cells.Count; i++)
        {
            int flight = (int)(cells[i].DistanceTo(Pawn.Position) / rocket.SpeedTilesPerTick);
            Mark(cells[i].ToVector3Shifted(), rocket.explosionRadius, WarningTicks + i * TicksBetweenRockets + flight);
        }
    }

    protected override void Strike(int tick)
    {
        if (tick % TicksBetweenRockets != 0 || tick / TicksBetweenRockets >= cells.Count)
        {
            return;
        }

        IntVec3 cell = cells[tick / TicksBetweenRockets];
        var rocket = (Projectile)GenSpawn.Spawn(def.thing, Pawn.Position, Map);
        rocket.Launch(Pawn, Pawn.DrawPos, cell, cell, ProjectileHitFlags.None);
        LetGoOfFirstMark();
        FleckMaker.ThrowSmoke(Pawn.DrawPos, Map, 1.5f);
        FleckMaker.ThrowFireGlow(Pawn.DrawPos, Map, 1f);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref cells, "cells", LookMode.Value);
        cells ??= new List<IntVec3>();
    }
}
