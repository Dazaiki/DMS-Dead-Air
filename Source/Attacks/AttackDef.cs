using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>
/// One special attack of a boss: a warning, then the strike. The numbers are in Defs/Cicada_Attacks.xml, what it does is in
/// the attackClass. Any mech can have attacks: list them in a <see cref="CompProperties_Attacks"/>.
/// </summary>
public class AttackDef : Def
{
    public Type attackClass;

    // Seconds
    public float firstSeconds;
    public float cooldownSeconds;
    public float warningSeconds;
    public float effectSeconds;

    // Cells
    public float range;
    public float radius;

    /// <summary>For <see cref="Attack_Dash"/>: how far an enemy that uses it stays from the nearest of its own enemies.</summary>
    public FloatRange keepDistance;

    public int count = 1;

    /// <summary>EMP or a stun during the warning ends it.</summary>
    public bool canBeInterrupted = true;

    /// <summary>For <see cref="Attack_Howl"/>: strikes once each time health falls below one of these.</summary>
    public List<float> atHealth = new();

    // What it uses
    public ThingDef thing;
    public HediffDef hediff;
    public SoundDef warningSound;
    public SoundDef strikeSound;

    /// <summary>Shown when an enemy begins it.</summary>
    [MustTranslate]
    public string warningMessage;

    // As a button on one of the player's
    public bool playerCanUse;
    public float energyCost;

    [NoTranslate]
    public string iconPath;

    private Texture2D icon;

    public Texture2D Icon => icon ??= ContentFinder<Texture2D>.Get(iconPath);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors())
        {
            yield return error;
        }

        if (attackClass == null || !typeof(Attack).IsAssignableFrom(attackClass))
        {
            yield return "attackClass is missing or is not an Attack";
        }

        if (playerCanUse && iconPath.NullOrEmpty())
        {
            yield return "has no iconPath for its button";
        }
    }
}
