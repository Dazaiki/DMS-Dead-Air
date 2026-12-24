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

    public CompProperties_Attacks()
    {
        compClass = typeof(CompAttacks);
    }
}

/// <summary>Runs the special attacks of a mech, one at a time: by itself for an enemy, by button for the player.</summary>
public class CompAttacks : ThingComp
{
    private const int ThinkInterval = 15;

    private List<Attack> attacks = new();
    private int nextTick;

    private CompProperties_Attacks Props => (CompProperties_Attacks)props;

    private Pawn Pawn => (Pawn)parent;

    private Attack Current => attacks.FirstOrDefault(attack => attack.Running);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        // Also takes in attacks that were added to the def since the game was saved. Runs again after every dash.
        attacks.RemoveAll(attack => attack?.def == null || !Props.attacks.Contains(attack.def));
        foreach (AttackDef def in Props.attacks.Where(def => attacks.All(attack => attack.def != def)))
        {
            var attack = (Attack)Activator.CreateInstance(def.attackClass);
            attack.def = def;
            attack.SetReadyIn(def.firstSeconds);
            attacks.Add(attack);
        }

        attacks.SortBy(attack => Props.attacks.IndexOf(attack.def));
        foreach (Attack attack in attacks)
        {
            attack.Pawn = Pawn;
        }
    }

    public override void CompTick()
    {
        if (!Pawn.Spawned)
        {
            return;
        }

        if (Current is { } current)
        {
            if (Pawn.Downed || (current.def.canBeInterrupted && !Pawn.CanAct()))
            {
                current.Interrupt();
            }
            else
            {
                current.Tick();
                nextTick = Find.TickManager.TicksGame + Props.pauseSeconds.SecondsToTicks();
            }
        }
        else if (parent.IsHashIntervalTick(ThinkInterval) && Find.TickManager.TicksGame >= nextTick)
        {
            Think();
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

    private void Think()
    {
        if (Pawn.Faction == Faction.OfPlayer || !Pawn.CanAct())
        {
            return;
        }

        foreach (Attack attack in attacks.Where(attack => attack.Ready))
        {
            LocalTargetInfo target = attack.FindTarget();
            if (target.IsValid)
            {
                attack.Begin(target);
                return;
            }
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

        Pawn.Map.GetComponent<StolenTurrets>().ReleaseFrom(Pawn);
    }

    // ---------- The player's buttons ----------

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        return Pawn.IsColonyMechPlayerControlled
            ? attacks.Where(attack => attack.def.playerCanUse).Select(Button)
            : Enumerable.Empty<Gizmo>();
    }

    private Gizmo Button(Attack attack)
    {
        AttackDef def = attack.def;
        Need_MechEnergy energy = Pawn.needs?.energy;
        var button = new Command_Action
        {
            defaultLabel = def.label,
            defaultDesc = def.description + "\n\n" + "DMSDA_AttackCost".Translate(def.energyCost.ToString("0.#"), def.cooldownSeconds.ToString("0.#")),
            icon = def.Icon,
            action = () => Order(attack),
        };

        if (attack.CooldownTicksLeft > 0)
        {
            button.Disable("DMSDA_Recharging".Translate(attack.CooldownTicksLeft.ToStringSecondsFromTicks()));
        }
        else if (energy != null && energy.CurLevel <= def.energyCost)
        {
            button.Disable("DMSDA_LowEnergy".Translate());
        }
        else if (Current != null || !Pawn.CanAct())
        {
            button.Disable("DMSDA_Busy".Translate());
        }

        return button;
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
            targetValidator: attack.CanTarget);
    }

    private void Use(Attack attack, LocalTargetInfo target)
    {
        // Things can have changed while the player was aiming
        if (!Pawn.CanAct() || Current != null || !attack.Ready || !attack.CanTarget(target))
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
