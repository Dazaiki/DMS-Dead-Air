# Building on Dead Air

For compatibility patches, addons and translations. All def names start with `DMSDA_`, all classes are in the `DeadAir` namespace.

## Change how something reacts to jamming

Add a `DeadAir.JamResponse` to a race, automatic turret or comms console (its ThingDef), or to an implant (its HediffDef).

```xml
<Operation Class="PatchOperationAddModExtension">
  <xpath>Defs/ThingDef[defName="YourTurret"]</xpath>
  <value>
    <li Class="DeadAir.JamResponse">
      <factor>0</factor>
    </li>
  </value>
</Operation>
```

- `factor`: 0 is immune, 1 is normal, 2 is twice as strong. For an implant it is the number of implants it counts as. Peg legs, grown flesh and archotech parts count as 0 unless you say otherwise.
- `hediff`: races only. Jams the whole body with this hediff instead of counting implants. For an android, use `DMSDA_JammedMech` or your own. Your own needs a `HediffCompProperties_Disappears` of more than 120 ticks: jamming renews it every 120.

If your mod does not require Dead Air, put the patch in a folder that `LoadFolders.xml` loads only when `dazaiki.dmsdeadair` is active.

## Change the numbers

- Jamming in general: `DMSDA_JamRules` in `Defs/Jamming.xml`. Combat Extended's turret values are set in `CE/Patches/DeadAir_CE.xml`.
- How bad each stage is: the two hediffs in the same file.
- The Cicada's own jammer: `DeadAir.CompProperties_CicadaJammer` in `Defs/Cicada_Race.xml`.

## Add another jammer

- **A weapon:** a DamageDef with a `DeadAir.JamPulseExtension` (`radius`, `jamTicks`, `empDamage`, `effecter`), and on its projectile the comp `DeadAir.CompJamPulse`, or `DeadAir.CE.CompJamPulseCE` for a Combat Extended one. The worker `DeadAir.DamageWorker_JamBolt` is optional: it spares the living.
- **A game condition:** `DeadAir.GameCondition_Interference` with a `DeadAir.InterferenceExtension` holding `strength`. It jams the player's side.
- **Anything else, in C#:** implement `IJamSource` and add it to the map's `JamField` when it spawns, remove it when it leaves.

## Add another boss that announces itself

Write a `DeadAir.AwakeningDef`, as in `Defs/Cicada_Awakening.xml`: a research project, any number of warnings, a bossgroup.

## Give a boss these attacks

Put `DeadAir.CompProperties_Attacks` on any mech's race and list `DeadAir.AttackDef`s, as in `Defs/Cicada_Race.xml`. An enemy uses the first one in the list that is ready and has something to hit. One that belongs to the player gets a button for each with `playerCanUse`.

- The numbers of the Cicada's own attacks: `Defs/Cicada_Attacks.xml`.
- A new kind of attack, in C#: a subclass of `DeadAir.Attack` that says where to strike (`FindTarget`) and what happens then (`Strike`). Timing, warning circles, interruption, buttons and saving are done for you.

## Translate

Keyed texts are in `Languages/English/Keyed/DeadAir.xml`. Everything else is in the defs and goes under `DefInjected` as usual. The warnings before the boss are a def type of this mod, so their folder is `DefInjected/DeadAir.AwakeningDef/`, with keys such as `DMSDA_CicadaAwakening.warnings.0.letterLabel`.

## The code

| File | What it does |
|---|---|
| **`Jamming/`** | |
| `JamField.cs` | all jamming on a map: who is jammed, how strongly, and what happens to pawns |
| `Electronics.cs` | what there is in a thing to jam: machines, implants, automatic turrets |
| `KnockOuts.cs`, `Countdown.cs` | turrets that are dead for a while, and the overload |
| `Turrets.cs`, `Comms.cs` | what jammed turrets and comms consoles do differently |
| `JamDefs.cs` | the rules def and `JamResponse` |
| `CicadaJammer.cs`, `Interference.cs`, `JamBolt.cs` | what jams: the Cicada's disc, the condition before the boss, the jammer rifle |
| **`Attacks/`** | |
| `AttackDef.cs`, `Attack.cs` | what an attack is: its def, warning, strike, interruption |
| `CompAttacks.cs` | which attack comes next, and the player's buttons |
| `Dash.cs`, `Storm.cs`, `Pulses.cs`, `Hijack.cs`, `Ghosts.cs` | the Cicada's attacks, each with what it leaves on the map |
| `WarningCircle.cs`, `FadeByClock.cs` | the circles; a hediff comp: severity runs out in a fixed time, whatever else heals it |
| **`Guns/`** | |
| `RocketAim.cs` | an enemy's mounted guns go for machines first, and shoot a way in when nobody is in sight |
| `RocketRack.cs` | the Twin Verdict's rockets |
| `MountedGunFlash.cs` | tells the mod Muzzle Flash where a gun on the largest mechs is |
| **The rest** | |
| `Awakening.cs` | the warnings and the first arrival |
| `PawnQuestions.cs`, `Mod.cs` | what several of these ask about a pawn; startup |
| `SourceCE/` | with Combat Extended: how the homing rockets steer, splinters for the storm, the rifle's pulse |
