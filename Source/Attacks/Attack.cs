using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace DeadAir;

/// <summary>
/// The state of one attack on one pawn. The base class does the timing, the warning circles and the interruption;
/// a subclass says where to strike and what happens then.
/// </summary>
public abstract class Attack : IExposable
{
    public AttackDef def;

    private int readyTick;
    private int elapsed = -1; // -1: not running
    private List<WarningCircle> circles = new();

    /// <summary>Set by the comp, also after loading.</summary>
    public Pawn Pawn { get; set; }

    protected Map Map => Pawn.Map;

    protected int WarningTicks => def.warningSeconds.SecondsToTicks();

    protected int EffectTicks => def.effectSeconds.SecondsToTicks();

    /// <summary>How long the strike itself takes. The pawn does nothing else in that time.</summary>
    protected virtual int StrikeTicks => 1;

    public bool Running => elapsed >= 0;

    public int CooldownTicksLeft => Mathf.Max(0, readyTick - GenTicks.TicksGame);

    public virtual bool Ready => CooldownTicksLeft == 0;

    // ---------- For a subclass ----------

    /// <summary>Where an enemy would strike now. Invalid if there is nothing worth it.</summary>
    public abstract LocalTargetInfo FindTarget();

    /// <summary>Can the player order it there?</summary>
    public virtual bool CanTarget(LocalTargetInfo target) => target.Cell.InBounds(Map) && target.Cell.InHorDistOf(Pawn.Position, def.range);

    /// <summary>The warning begins: pick the exact places and mark them.</summary>
    protected virtual void Prepare(LocalTargetInfo target)
    {
    }

    /// <summary>Called for each tick of the strike, starting at 0.</summary>
    protected abstract void Strike(int tick);

    /// <summary>No walls, closed doors or rock in between.</summary>
    protected bool Sees(IntVec3 cell) => GenSight.LineOfSight(Pawn.Position, cell, Map, skipFirstCell: true);

    protected List<Thing> Enemies(float within) => Pawn.Enemies(within);

    protected void Mark(Thing thing, float radius, int ticks) => Mark(thing.TrueCenter(), radius, ticks);

    protected void Mark(Vector3 center, float radius, int ticks) =>
        circles.Add(WarningCircle.Spawn(center, Map, radius, ticks, hostile: Pawn.HostileTo(Faction.OfPlayer)));

    /// <summary>What the oldest mark warns of can no longer be stopped: it stays until its own time is up.</summary>
    protected void LetGoOfFirstMark()
    {
        if (circles.Count > 0)
        {
            circles.RemoveAt(0);
        }
    }

    // ---------- For the comp ----------

    public void SetReadyIn(float seconds) => readyTick = GenTicks.TicksGame + seconds.SecondsToTicks();

    public void Begin(LocalTargetInfo target)
    {
        elapsed = 0;
        SetReadyIn(def.cooldownSeconds);
        Prepare(target);
        def.warningSound?.PlayOneShot(new TargetInfo(Pawn.Position, Map));

        if (WarningTicks > 0)
        {
            // Holds it in place. The game's own way: walking goes on by itself afterwards.
            Pawn.stances.SetStance(new Stance_Cooldown(WarningTicks + StrikeTicks, LocalTargetInfo.Invalid, null));
        }

        if (!def.warningMessage.NullOrEmpty() && Pawn.HostileTo(Faction.OfPlayer))
        {
            Messages.Message(def.warningMessage, Pawn, MessageTypeDefOf.ThreatSmall, historical: false);
        }
    }

    public void Tick()
    {
        int tick = elapsed - WarningTicks;
        elapsed++;
        if (tick < 0)
        {
            return;
        }

        if (tick == 0)
        {
            def.strikeSound?.PlayOneShot(new TargetInfo(Pawn.Position, Map));
        }

        Strike(tick);
        if (tick + 1 >= StrikeTicks)
        {
            End();
        }
    }

    public void Interrupt()
    {
        Pawn.stances?.CancelBusyStanceHard();
        Stop();
    }

    /// <summary>Ends it and takes away the circles it still has. Safe for a pawn that is no longer on the map.</summary>
    public void Stop()
    {
        circles.ForEach(WarningCircle.Clear);
        End();
    }

    private void End()
    {
        elapsed = -1;
        circles.Clear();
    }

    public virtual void ExposeData()
    {
        Scribe_Defs.Look(ref def, "def");
        Scribe_Values.Look(ref readyTick, "readyTick");
        Scribe_Values.Look(ref elapsed, "elapsed", -1);
        Scribe_Collections.Look(ref circles, "circles", LookMode.Reference);
        circles ??= new List<WarningCircle>();
    }
}
