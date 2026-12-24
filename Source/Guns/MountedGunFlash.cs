using System;
using System.Reflection;
using Fortified;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>
/// For the mod Muzzle Flash: it learns where a gun is from the game's own weapon drawing. The largest mechs draw theirs
/// through the framework, so without this their flashes appear in the corner of the map.
/// </summary>
[HarmonyPatch]
public static class Patch_MountedGunFlash
{
    private static readonly MethodInfo Remember = AccessTools.Method("MuzzleFlash.WeaponPositionCache:SetDrawPos");
    private static readonly MethodInfo DrawGun = AccessTools.Method("Fortified.Patch_PawnRenderNodeWorker_Carried:DrawTuret");
    private static readonly Action<Thing, Vector3> SetDrawPos = Remember == null ? null : AccessTools.MethodDelegate<Action<Thing, Vector3>>(Remember);

    public static bool Prepare() => SetDrawPos != null && DrawGun != null;

    public static MethodBase TargetMethod() => DrawGun;

    public static void Postfix(Pawn pawn, CompVehicleWeapon compWeapon, Thing equipment, Vector3 animationOffset)
    {
        SetDrawPos(equipment, pawn.DrawPos + compWeapon.GetOffsetByRot() + animationOffset);
    }
}
