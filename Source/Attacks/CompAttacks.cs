using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DeadAir;

public class CompProperties_Attacks : CompProperties
{
    /// <summary>An enemy uses the first one in the list that is ready and has something to hit.</summary>
    public List<AttackDef> attacks = new();

    public float pauseSeconds = 1.5f;

    public CompProperties_Attacks() => compClass = typeof(CompAttacks);
}

/// <summary>Runs the special attacks of a mech, one at a time: by itself for an enemy, by button for the player.</summary>
public class CompAttacks : ThingComp
{
    private const int ThinkInterval = 15;

    private List<Attack> attacks = new();
    private int nextTick;

    private CompProperties_Attacks Props => (CompProperties_Attacks)props;

    private Pawn Pawn => (Pawn)parent;

    private Attack Current => attacks.Find(static attack => attack.Running);

    /// <summary>One attack for each in the def, in its order, also after the def changed. Runs again after every dash.</summary>
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        attacks = Props.attacks.Distinct().Select(def => attacks.Find(attack => attack?.def == def) ?? New(def)).ToList();
        attacks.ForEach(attack => attack.Pawn = Pawn);
    }

    private static Attack New(AttackDef def)
    {
        var attack = (Attack)Activator.CreateInstance(def.attackClass);
        attack.def = def;
        attack.SetReadyIn(def.firstSeconds);
        return attack;
    }

    public override void CompTick()
    {
        if (!Pawn.Spawned)
        {
            return;
        }

        if (Current is { } current)
        {
            if (Pawn.Downed || current.def.canBeInterrupted && !Pawn.CanAct())
            {
                current.Interrupt();
            }
            else
            {
                current.Tick();
                nextTick = GenTicks.TicksGame + Props.pauseSeconds.SecondsToTicks();
            }
        }
        else if (parent.IsHashIntervalTick(ThinkInterval) && GenTicks.TicksGame >= nextTick && Pawn.Faction != Faction.OfPlayer && Pawn.CanAct())
        {
            Think();
        }
    }

    private void Think()
    {
        foreach (Attack attack in attacks)
        {
            if (attack.Ready && attack.FindTarget() is { IsValid: true } target)
            {
                attack.Begin(target);
                return;
            }
        }
    }

    /// <summary>Killed or taken away during a warning: its circles go too. A dash also takes it off the map, but only for a moment.</summary>
    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        if (mode != DestroyMode.WillReplace)
        {
            Current?.Stop();
        }
    }

    /// <summary>EMP counts even when the mech has adapted to it and is not stunned.</summary>
    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        if (dinfo.Def != DamageDefOf.EMP || !Pawn.Spawned)
        {
            return;
        }

        if (Current is { def.canBeInterrupted: true } current)
        {
            current.Interrupt();
        }

        MapPart<StolenTurrets>.Of(Pawn.Map).ReleaseFrom(Pawn);
    }

    // ---------- The player's buttons ----------

    public override IEnumerable<Gizmo> CompGetGizmosExtra() =>
        Pawn.IsColonyMechPlayerControlled ? attacks.Where(attack => attack.def.playerCanUse).Select(Button) : Enumerable.Empty<Gizmo>();

    private Gizmo Button(Attack attack)
    {
        AttackDef def = attack.def;
        var button = new Command_Action
        {
            defaultLabel = def.label,
            defaultDesc = $"{def.description}\n\n{"DMSDA_AttackCost".Translate(def.energyCost.ToString("0.#"), def.cooldownSeconds.ToString("0.#"))}",
            icon = def.Icon,
            action = () => Order(attack),
            onHover = () => GenDraw.DrawCircleOutline(Pawn.DrawPos, def.range > 0f ? def.range : def.radius),
        };
        if (WhyNot(attack) is { } reason)
        {
            button.Disable(reason);
        }

        return button;
    }

    /// <summary>Why the player cannot use it right now. Null if he can.</summary>
    private string WhyNot(Attack attack)
    {
        if (attack.CooldownTicksLeft > 0)
        {
            return "DMSDA_Recharging".Translate(attack.CooldownTicksLeft.ToStringSecondsFromTicks());
        }

        if (Pawn.needs?.energy is { } energy && energy.CurLevel <= attack.def.energyCost)
        {
            return "DMSDA_LowEnergy".Translate();
        }

        return Current != null || !attack.Ready || !Pawn.CanAct() ? "DMSDA_Busy".Translate() : null;
    }

    private void Order(Attack attack)
    {
        // An attack without a range is always round the mech itself
        if (attack.def.range <= 0f)
        {
            Use(attack, Pawn);
            return;
        }

        Find.Targeter.BeginTargeting(
            targetParams: new TargetingParameters { canTargetLocations = true, canTargetPawns = true, canTargetBuildings = true },
            action: target => Use(attack, target),
            highlightAction: target =>
            {
                GenDraw.DrawCircleOutline(Pawn.DrawPos, attack.def.range);
                if (target.IsValid)
                {
                    GenDraw.DrawCircleOutline(target.CenterVector3, Mathf.Max(attack.def.radius, 1f));
                }
            },
            targetValidator: attack.CanTarget,
            caster: Pawn); // stops the aiming when it dies or the player looks at another map
    }

    private void Use(Attack attack, LocalTargetInfo target)
    {
        // Asked again: things can have changed while the player was aiming
        if (WhyNot(attack) != null || !attack.CanTarget(target))
        {
            return;
        }

        if (Pawn.needs?.energy is { } energy)
        {
            energy.CurLevel -= attack.def.energyCost;
        }

        attack.Begin(target);
    }

    public override void PostExposeData()
    {
        Scribe_Collections.Look(ref attacks, "deadAirAttacks", LookMode.Deep);
        Scribe_Values.Look(ref nextTick, "deadAirNextAttack");
        attacks ??= new List<Attack>();
        foreach (Attack attack in attacks.Where(attack => attack != null))
        {
            attack.Pawn = Pawn;
        }
    }
}
