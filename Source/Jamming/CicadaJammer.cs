using System.Collections.Generic;
using Fortified;
using RimWorld;
using Verse;

namespace DeadAir;

public class CompProperties_CicadaJammer : CompProperties_Jammer
{
    public float strength = 1f;

    // Only for one that belongs to the player
    public float energyPerHour = 8f;
    public float minEnergyPercent = 0.1f;

    public CompProperties_CicadaJammer() => compClass = typeof(CompCicadaJammer);
}

/// <summary>
/// The Cicada's great disc. Always on for an enemy; a switch that drains energy on one of the player's.
/// Jams everything hostile to its owner. Missiles are left to the framework's own jammer, which this extends.
/// </summary>
public class CompCicadaJammer : CompJammer, IJamSource
{
    private const int DrainInterval = 250;

    private bool switchedOn;

    private new CompProperties_CicadaJammer Props => (CompProperties_CicadaJammer)props;

    private Pawn Pawn => (Pawn)parent;

    private Need_MechEnergy Energy => Pawn.needs?.energy;

    private bool HasEnergy => Energy == null || Energy.CurLevelPercentage > Props.minEnergyPercent;

    private bool OwnedByPlayer => Pawn.Faction == Faction.OfPlayer;

    public override bool Active => (switchedOn || !OwnedByPlayer) && Pawn.CanAct();

    public override bool ActiveForSeeker => Active;

    public float Strength => Props.strength;

    /// <summary>The framework's missiles and radar on the world map. It leaves all of that out unless some mod asks for it.</summary>
    private bool HasWorldJamming => MapComponent_EWControl.For(parent.Map) != null;

    public bool Jams(Thing thing) => Active && thing.HostileTo(Pawn);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapPart<JamField>.Of(parent.Map).Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapPart<JamField>.Of(map).Remove(this);
    }

    // ---------- The player's switch ----------

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.IsHashIntervalTick(DrainInterval) || !OwnedByPlayer || !Active)
        {
            return;
        }

        if (Energy is { } energy)
        {
            energy.CurLevel -= Props.energyPerHour * DrainInterval / GenDate.TicksPerHour;
        }

        switchedOn = HasEnergy;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        string ring = "FFF.EW.Jammer.ShowRing".Translate();
        foreach (Gizmo gizmo in base.CompGetGizmosExtra())
        {
            // The framework's button leads to a ring on the world map, which is only there while the jammer runs
            if (gizmo is Command_Action button && button.defaultLabel == ring)
            {
                if (!HasWorldJamming)
                {
                    continue;
                }

                button.defaultDesc = "DMSDA_WorldRingDesc".Translate(Props.worldRange.ToString("0.#"));
                if (!Active)
                {
                    button.Disable("DMSDA_JammerOff".Translate());
                }
            }

            yield return gizmo;
        }

        if (!OwnedByPlayer)
        {
            yield break;
        }

        var toggle = new Command_Toggle
        {
            defaultLabel = "DMSDA_Jamming".Translate(),
            defaultDesc = "DMSDA_JammingDesc".Translate(Props.energyPerHour.ToString("0.#"), Props.minEnergyPercent.ToStringPercent()),
            icon = parent.def.uiIcon,
            isActive = () => switchedOn,
            toggleAction = () => switchedOn = !switchedOn,
        };
        if (!switchedOn && !HasEnergy)
        {
            toggle.Disable("DMSDA_LowEnergy".Translate());
        }

        yield return toggle;
    }

    public override string CompInspectStringExtra() => HasWorldJamming ? base.CompInspectStringExtra() : null;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref switchedOn, "deadAirSwitchedOn");
    }
}
