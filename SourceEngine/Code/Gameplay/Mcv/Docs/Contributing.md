# Working on the Military Conflict: Vietnam mount

This page is about this mount's code. For everything else, see [Contributing](../../../../../README.md#contributing) in the repository's README.

## Trying a change

1. Install Military Conflict: Vietnam and s&box on Steam.
2. Open `SourceEngine/.sbproj` in the s&box editor. The mount works in play mode, and the editor compiles the code again each time you save.
3. To try it in the normal game, run `BuildMounts.bat` from the repository's folder. It builds all mounts of this repository into the s&box that `FACEPUNCH_ENGINE` points to. It needs the .NET SDK and [s&box built from source](https://github.com/Facepunch/sbox-public), because the build tool isn't in the version on Steam.

The first start compiles all shaders of the project, which takes 30 minutes or more. Later, only changed shaders are compiled, and those that include a changed `.slangh` file. `generic_surface.slangh` is used by ten shaders, and `source_surface.slangh`, which it includes, by nine more.

Models, materials and open maps stay cached by name. After changing how they are imported, close and reopen the map, or restart the editor, before you judge the result.

## Rules

### Other games stay as they are

The rest of the Source code serves about twenty other games.

- New behavior in shared code is a switch on `SourceGameMount`: a `virtual` member in `Mounts/Mcv/SourceGameMount.Mcv.cs` that does nothing by default, and an `override` in `Mounts/Mcv/Mount.cs`.
- The shared file gets a call of one line. The code behind it goes in a partial class in an `Mcv` folder.
- A fix that every game needs goes into the shared code directly, without a switch, and is worth a pull request of its own.

### The parts stay apart

[The gameplay has parts](../README.md#the-parts-of-the-gameplay), and a part never names anything of a part that it doesn't build on. To check: delete the two folders of a part and of everything that builds on it, and build. That has to work for every part except `Common`.

### No content of the game

Nothing from the game's files goes into this repository: no models, textures, sounds, scripts or text. The mount reads them from the player's own copy. Numbers and names that describe how the game works are fine.

### The Sandbox game is asked by name

The mount also runs in other s&box games, which don't have the Sandbox game's vehicles, menus or HUD. So the code never names those types. It asks `Game.TypeLibrary` for them and does without if they aren't there.

## s&box specifics that are easy to miss

- Mount code may only use what s&box allows. `System.IO.File` isn't allowed, for example. The editor's log says so when it compiles.
- A static class that the type library has to find, such as one with a static `[Rpc]` method, needs `[Library]` or has to be a component.
- Enums of `[Sync]` properties have to be public and nested in a component.
- A trace leaves out at most eight tags. Bullets already use all eight.
- A spawned model can take seconds to appear if it hasn't been drawn before. `SoldierReveal` shows how to wait for it.
- Never ask for a prefab's own `thumb:` picture while that prefab is being built.

## Style

`.editorconfig` has the formatting. Beyond that:

- Names say what a thing is or does, in the usual words of the field: `TraverseSpeed`, `RecoilImpulse`, `FindSurface`. Limits are `MinX` and `MaxX`, fractions `XFraction` or `XScale`.
- Lengths are in inches, angles in degrees and times in seconds, like the engine's. Anything else is in the name or in the comment: `TopSpeedMph`.
- `///` goes on types, on properties that show up in the inspector (players see it as the tooltip), and wherever the name isn't enough. A comment says what the code can't: a unit, a source, what the original game does, or why the obvious way doesn't work.
- Numbers of real vehicles and weapons name their source, and estimates are marked as estimates.
- A file is named after its main type. A file that adds to one of the shared classes ends in `.Mcv.cs`, or says what it adds, such as `Map.Trains.cs`.
- One property per line in long initializers. Short ones that belong together can share a line in tables.
- Lines up to 140 columns, American spelling.
