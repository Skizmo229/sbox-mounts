# Military Conflict: Vietnam

An [s&box](https://sbox.game/) mount for [Military Conflict: Vietnam](https://store.steampowered.com/app/1012110) (`mcv`): its maps, models, materials, sounds, weapons and soldiers, plus vehicles that you can drive.

Everything of the game comes from the player's own copy, which has to be installed on Steam. This repository has none of its files.

The game is a 2018 fork of the CS:GO branch of Source, so most of it goes through the same code as the other Source games in this repository. This documentation covers what's extra.

| Page | For |
| --- | --- |
| [Mods.md](Mods.md) | Addon makers: paths, components and sounds that an addon can count on |
| [Docs/AddOns.md](Docs/AddOns.md) | Addon makers: how an addon brings weapons in the game's own formats |
| [Docs/Settings.md](Docs/Settings.md) | Server owners and players: all console settings |
| [Docs/Maps.md](Docs/Maps.md) | How maps get their light, sky, water, grass, weather and moving scenery |
| [Docs/Weapons.md](Docs/Weapons.md) | From the game's weapon scripts to weapons, and everything that isn't a gun |
| [Docs/Firearms.md](Docs/Firearms.md) | Guns: spread, recoil, penetration, view models, arms, reloads |
| [Docs/Npcs.md](Docs/Npcs.md) | Soldiers, zombies and animals |
| [Docs/Vehicles.md](Docs/Vehicles.md) | What vehicles and aircraft are made of, and how to add one |
| [Docs/Driving.md](Docs/Driving.md) | The physics of wheels, tracks, boats, bikes and trailers |
| [Docs/VehicleGuns.md](Docs/VehicleGuns.md) | Turrets, mounted guns and missiles, and how vehicles are put together |
| [Docs/SharedCode.md](Docs/SharedCode.md) | The mount's switches, what all parts share, the live sky, flags, lockers and crates |
| [Docs/Contributing.md](Docs/Contributing.md) | Everybody who changes this code: rules, pitfalls and style |

## What works

| | |
| --- | --- |
| **Maps** | All 17, with the game's lightmaps, tonemapping, fog, sun shafts, ambient occlusion, volumetric clouds, water, rain, swaying trees and grass. `mcv_church` shows the error material in two places, where the game itself lacks the materials |
| **Weapons** | All 319 weapon scripts: guns, launchers, grenades, mines, flamethrowers, melee, binoculars with air strikes, medical and ammunition supplies |
| **NPCs** | US and Viet Cong soldiers in six classes, German, American and Soviet soldiers of the Second World War, 16 kinds of zombies, and animals. Soldiers fight each other, other games' NPCs and hostile players |
| **Vehicles** | 69 to drive, row, ride, tow or man, from the bicycle to the M107, with boats and amphibious tanks |
| **To place by hand** | Capturable flags, dynamite, uniform lockers and loadout crates |
| **Aircraft** | Models with moving rotors, guns and break-off pieces. An addon has to make them fly |

Not there, on purpose:

- The AI of the game's bots, its game modes, and its movement, stamina and accuracy. NPCs use s&box's own AI, and players move as in any s&box game.
- Real vehicles. In the game they are only scenery, so their engines, handling and seats are made for this mount, from published numbers of the real ones.

Known gaps: the heat haze of fire and explosions isn't drawn, and the contents of `point_template` entities don't spawn.

## Where things are

Every file that is only for this game is in a folder named `Mcv` (`mcv` for shaders). The paths below are under `SourceEngine`.

| Folder | What's in it |
| --- | --- |
| `Code/Mounts/Mcv` | The mount class, the list of what it switches on, and the tables that say which weapons, NPCs, vehicles and objects exist. **Start with `Mount.cs`** |
| `Code/Gameplay/Mcv` | How those behave in play |
| `Code/Formats/Mcv` | Differences in the game's map (`.bsp`) and model (`.mdl`) files |
| `Code/Resource/Mcv` | Turning the game's maps, models, materials, particles and sounds into s&box's |
| `Code/Resource/Map/Entities/Mcv` | Map entities: rain, ropes, spotlight beams, particle systems, sound triggers, scenery that moves |
| `Code/Components/Mcv` | Components on maps and particles, such as bloom, ambient occlusion, sun shafts and cables |
| `Assets/shaders/source1/mcv` | Shaders for the sky, water, trees, grass, cables and screen effects |
| `Editor/Mcv` | Makes the mount's console settings work while this project is open in the editor |

### From the game's files to the spawn menu

1. `MilitaryConflictVietnam` (`Mounts/Mcv/Mount.cs`) lists the game's content and says what differs from other Source games. The shared code asks it through the switches in `SourceGameMount.Mcv.cs`.
2. While mounting, each part of the gameplay adds its prefabs: weapons and soldiers from the game's scripts and loadout files, zombies, animals and vehicles from tables in code.
3. A prefab is built when somebody spawns it or its picture is needed. Its model is read from the game's files at that moment. Models that the game doesn't have, such as a vehicle with wheels that turn, are put together from the game's by a `...ModelLoader`.
4. The spawn menu gets a page for each kind under Your Spawnlists. The Entities tab lists the same things in alphabetical order.

In multiplayer the host simulates: vehicles, NPCs, damage, supplies and flags. The other machines get synced properties and play sounds and effects by themselves. The player who holds a weapon fires it on their own machine, as with every s&box weapon.

## The parts of the gameplay

The gameplay is in parts, so that one can be left out or moved to an addon. Each has a folder in `Gameplay/Mcv`, and each but `Common` has one in `Mounts/Mcv`.

| Part | Builds on | What it is |
| --- | --- | --- |
| `Common` | nothing | What the others share. It's always there |
| `Weapons` | `Common` | Guns, launchers, grenades, melee, mines, binoculars, supplies |
| `Npcs` | `Common`, `Weapons` | Soldiers, zombies and animals |
| `Objects` | `Common`, `Weapons`, `Npcs` | Flags, dynamite, uniform lockers, loadout crates |
| `Vehicles` | `Common` | Everything to drive, tow, row or man, and the guns on tripods |
| `Aircraft` | `Common`, `Vehicles` | Models and guns of aircraft |

A part never names anything of a part that it doesn't build on. Where two of them meet, as when a box of ammunition is set down against a vehicle's gun, they do so through an interface in `Common/PartInterfaces.cs`.

To leave a part out, turn it off in `Mounts/Mcv/Gameplay.cs`, or delete its two folders and those of whatever builds on it. The mount has to build and run either way.

## Sides

A player is neutral until they put on a uniform at a locker or take a loadout from a crate. A uniform counts before a loadout, and a loadout counts for as long as the player has one of its weapons. Neutral players can't capture flags, and soldiers leave them alone until they are attacked. `Common/Teams.cs` tells who is on which side, and `Npcs/Soldiers/Soldier.Sides.cs` whom a soldier fights.

## Adding something

| To add | Where |
| --- | --- |
| A weapon | Nothing to do. `Mounts/Mcv/Weapons` makes one for every script the game has in `scripts/weapon_*.txt`, and sorts it into the spawn menu by the type in the script |
| A vehicle, trailer or boat | A `VehicleDefinition` in the `Mounts/Mcv/Vehicles` folder for its kind, and its name under a heading in `Vehicles.cs`. [Docs/Vehicles.md](Docs/Vehicles.md) goes through it step by step |
| A gun on a tripod | A row in `GetMountedGunKinds()`, in `Mounts/Mcv/Vehicles/MountedGuns.cs` |
| A zombie or animal | An entry in `Mounts/Mcv/Npcs/ZombieDefinitions.cs` or `AnimalDefinitions.cs` |
| An army | An entry in `Army.All`, in `Gameplay/Mcv/Npcs/Soldiers/Loadouts/Army.cs`, and what [Docs/Npcs.md](Docs/Npcs.md#adding-something) lists |
| Something to place by hand | `PlaceableObjects()` in `Mounts/Mcv/Objects/Objects.cs`, and a heading for it in `AddObjectPages` there |
| A picture for the spawn menu | `ThumbnailView` in `Gameplay/Mcv/Common/SpawnMenu` has an angle, a size and a light for each kind of item. An item adds one of them to its prefab |

If an addon could use what you added, list it in [Mods.md](Mods.md) and raise `ModSupport.Version`.

## Credits

- Military Conflict: Vietnam and everything in it belong to its developers.
- The sky uses the model of Lukas Hosek and Alexander Wilkie. Their tables are in `Common/Sky/HosekWilkieData.cs`, under the license at the top of that file.
- The numbers of real vehicles and weapons come from the sources named at each entry.
