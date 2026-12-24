using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DeadAir;

/// <summary>Things that something is true of for a while, each until its own tick. Not saved: it is about seconds.</summary>
public class Countdown
{
    private readonly Dictionary<Thing, int> ends = new();

    public bool Any => ends.Count > 0;

    public IEnumerable<Thing> Things => ends.Keys;

    public bool Has(Thing thing) => ends.TryGetValue(thing, out int end) && GenTicks.TicksGame < end;

    /// <summary>Never shortens what is already running.</summary>
    public void Extend(Thing thing, int ticks) => ends[thing] = Mathf.Max(ends.GetValueOrDefault(thing), GenTicks.TicksGame + ticks);

    public void DropEnded() => ends.RemoveAll(entry => entry.Value <= GenTicks.TicksGame || entry.Key.Destroyed);
}
