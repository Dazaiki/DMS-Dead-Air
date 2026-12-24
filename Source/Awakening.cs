using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;

namespace DeadAir;

/// <summary>
/// A boss that announces itself: once a research project is finished, a few warnings, then the boss.
/// Happens once per game. The Cicada's is in Defs/Cicada_Awakening.xml.
/// </summary>
public class AwakeningDef : Def
{
    public ResearchProjectDef research;
    public FloatRange daysAfterResearch;
    public List<AwakeningWarning> warnings = new();
    public BossgroupDef bossgroup;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors())
        {
            yield return error;
        }

        if (research == null)
        {
            yield return "has no research";
        }

        if (bossgroup == null)
        {
            yield return "has no bossgroup";
        }
    }
}

/// <summary>One letter, and optionally a game condition that starts with it.</summary>
public class AwakeningWarning
{
    [MustTranslate]
    public string letterLabel;

    [MustTranslate]
    public string letterText;

    public LetterDef letterDef;
    public GameConditionDef condition;
    public float conditionHours;
    public float daysUntilNext;
}

/// <summary>How far one <see cref="AwakeningDef"/> has come in this game.</summary>
public class Awakening : IExposable
{
    public AwakeningDef def;

    private bool started;
    private bool finished;
    private int warningsGiven;
    private int nextTick;

    public void Tick()
    {
        if (finished)
        {
            return;
        }

        if (!started)
        {
            if (def.research.IsFinished)
            {
                started = true;
                Wait(def.daysAfterResearch.RandomInRange);
            }
        }
        else if (Find.TickManager.TicksGame >= nextTick && Find.AnyPlayerHomeMap is { } map)
        {
            PlayNext(map);
        }
    }

    /// <summary>The next warning, or the boss when there are none left.</summary>
    public void PlayNext(Map map)
    {
        started = true;
        if (warningsGiven < def.warnings.Count)
        {
            AwakeningWarning warning = def.warnings[warningsGiven];
            warningsGiven++;
            Give(warning, map);
            Wait(warning.daysUntilNext);
        }
        // Refused while another boss is on its way or was called in the last two days: stays due, and is tried again
        else if (def.bossgroup.Worker.CanResolve(null).Accepted)
        {
            def.bossgroup.Worker.Resolve(map, Find.BossgroupManager.NumTimesCalledBossgroup(def.bossgroup));
            finished = true;
        }
    }

    /// <summary>Starts over if it had already ended. Only for testing.</summary>
    public void DebugPlayNext(Map map)
    {
        if (finished)
        {
            finished = false;
            warningsGiven = 0;
        }

        PlayNext(map);
    }

    private static void Give(AwakeningWarning warning, Map map)
    {
        Find.LetterStack.ReceiveLetter(warning.letterLabel, warning.letterText, warning.letterDef ?? LetterDefOf.NeutralEvent);
        if (warning.condition != null)
        {
            int ticks = (int)(warning.conditionHours * GenDate.TicksPerHour);
            map.gameConditionManager.RegisterCondition(GameConditionMaker.MakeCondition(warning.condition, ticks));
        }
    }

    private void Wait(float days)
    {
        nextTick = Find.TickManager.TicksGame + (int)(days * GenDate.TicksPerDay);
    }

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "def");
        Scribe_Values.Look(ref started, "started");
        Scribe_Values.Look(ref finished, "finished");
        Scribe_Values.Look(ref warningsGiven, "warningsGiven");
        Scribe_Values.Look(ref nextTick, "nextTick");
    }
}

/// <summary>Runs every <see cref="AwakeningDef"/> there is.</summary>
public class AwakeningTracker : GameComponent
{
    private const int CheckInterval = 250;

    private List<Awakening> awakenings = new();

    public AwakeningTracker(Game game)
    {
    }

    /// <summary>For new and loaded games: takes in defs that were added, and lets go of those that are gone.</summary>
    public override void FinalizeInit()
    {
        awakenings.RemoveAll(awakening => awakening?.def == null);
        foreach (AwakeningDef def in DefDatabase<AwakeningDef>.AllDefs)
        {
            if (!awakenings.Any(awakening => awakening.def == def))
            {
                awakenings.Add(new Awakening { def = def });
            }
        }
    }

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % CheckInterval == 0)
        {
            foreach (Awakening awakening in awakenings)
            {
                awakening.Tick();
            }
        }
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref awakenings, "awakenings", LookMode.Deep);
        awakenings ??= new List<Awakening>();
    }

    [DebugAction("Dead Air", "Next boss warning", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PlayNext()
    {
        foreach (Awakening awakening in Current.Game.GetComponent<AwakeningTracker>().awakenings)
        {
            awakening.DebugPlayNext(Find.CurrentMap);
        }
    }
}
