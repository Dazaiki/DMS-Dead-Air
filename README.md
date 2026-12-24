# Dead Man's Switch - Dead Air

![Dead Air](About/Preview.png)

A RimWorld 1.7 mod. An unofficial addon for The Dead Man's Switch II and Synthriada, built around one boss that jams your mechs, automatic turrets, comms and bionics.

**[Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3862085488)**. The page there also has a Q&A and spoilers on how to progress.

## Requirements

- Biotech
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- [Fortified Features Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3498575851)
- [The Dead Man's Switch II](https://steamcommunity.com/sharedfiles/filedetails/?id=3819799478)
- [Synthriada](https://steamcommunity.com/sharedfiles/filedetails/?id=3835512735)

Combat Extended is supported but not required.

## Bugs

Open an issue here or post in the [bug reports thread](https://steamcommunity.com/workshop/filedetails/discussion/3862085488/743820933935108620/) on Steam. Say what happened and add your log.

## Addons, patches and translations

[MODDING.md](MODDING.md) explains how to change what jamming does to your mod's things, add jammers, bosses and attacks, and translate the texts.

## Building

You need the .NET 10 SDK and a Steam copy of RimWorld with the required mods subscribed.

1. Put this folder in RimWorld's `Mods` folder. The project files look for the game and the Workshop mods from there.
2. Run `dotnet build -c Release` in `Source`.
3. Only for the Combat Extended part: have `CombatExtended` in the `Mods` folder too, then run the same command in `SourceCE`.

The built DLLs are included, so changes to the XML don't need a build.

## Made with AI

The code, the texts and the scripts that draw the textures were written with Claude under my direction. No image generator was used for the textures.

## License

The code and XML are under the [MIT license](LICENSE). The pictures are not: [ask first](LICENSE-ART.md). Neither covers The Dead Man's Switch, Synthriada, the Fortified Features Framework or RimWorld, whose files are only referred to.

## Credits

AOBA for The Dead Man's Switch and the Fortified Features Framework. Cephalopod and the Synthriada team for Synthriada. The look of this mod follows their style, and a few of their textures and sounds are used from the required mods.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
