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

    public CompProperties_CicadaJammer()
    {
        compClass = typeof(CompCicadaJammer);
    }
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

    private bool OwnedByPlayer => Pawn.Faction == Faction.OfPlayer;

    private bool HasEnergy => Energy == null || Energy.CurLevelPercentage > Props.minEnergyPercent;

    // ---------- Jamming ----------

    public override bool Active => Pawn.CanAct() && (switchedOn || !OwnedByPlayer);

    public override bool ActiveForSeeker => Active;

    public float Strength => Props.strength;

    public bool Jams(Thing thing)
    {
        return Active && thing.HostileTo(Pawn);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        parent.Map.GetComponent<JamField>().Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        map.GetComponent<JamField>().Remove(this);
    }

    // ---------- The player's switch ----------

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.IsHashIntervalTick(DrainInterval) || !OwnedByPlayer || !Active)
        {
            return;
        }

        if (Energy != null)
        {
            Energy.CurLevel -= Props.energyPerHour * DrainInterval / GenDate.TicksPerHour;
        }

        if (!HasEnergy)
        {
            switchedOn = false;
        }
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra())
        {
            yield return gizmo;
        }

        if (!OwnedByPlayer)
        {
            yield break;
        }

        var toggle = new Command_Toggle
        {
            defaultLabel = "DMSDA_Jamming".Translate(),
            defaultDesc = "DMSDA_JammingDesc".Translate(
                Props.energyPerHour.ToString("0.#"),
                Props.minEnergyPercent.ToStringPercent()),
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

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref switchedOn, "deadAirSwitchedOn");
    }
}
