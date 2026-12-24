# Military Conflict: Vietnam

How the mount for Military Conflict: Vietnam (`mcv`) is laid out, for people who work on it. If you're making an addon that uses it, read [Mods.md](Mods.md) instead.

The game is a 2018 fork of the CS:GO branch of Source, so its maps, models, materials and sounds go through the same code as the other Source games' do. This page covers what's extra.

## Where things are

Every file that is only for this game is in a folder named `Mcv` (`mcv` for shaders) or ends in `.Mcv.cs`.

| Folder | What's in it |
| --- | --- |
| `Code/Mounts/Mcv` | The mount class, the list of what it switches on, and the tables that say which weapons, NPCs, vehicles and objects exist |
| `Code/Gameplay/Mcv` | How those behave in play |
| `Code/Formats/Mcv` | Differences in the game's map (`.bsp`) and model (`.mdl`) files |
| `Code/Resource/Mcv` | Turning the game's maps, models, materials, particles and sounds into s&box's |
| `Code/Resource/Map/Entities/Mcv` | Map entities: rain, ropes, spotlight beams, particle systems, flags, air strike blockers, bushes that rustle, scenery that moves |
| `Code/Components/Mcv` | Components on maps and particles: bloom, ambient occlusion, sun shafts, cables, props that fade with distance, scenery that moves |
| `Assets/shaders/source1/mcv` | Shaders for the live sky, swaying trees, grass, cables and the effects above |
| `Editor/Mcv` | Makes the mount's console settings work while this project is open in the editor |

## The parts of the gameplay

The gameplay is in parts, so that one can be left out or moved to an addon. Each has a folder in `Gameplay/Mcv` and one in `Mounts/Mcv`.

| Part | Builds on | What it is |
| --- | --- | --- |
| `Common` | nothing | What the others share. It's always there |
| `Weapons` | `Common` | Guns, launchers, grenades, melee, mines, binoculars, supplies |
| `Npcs` | `Common`, `Weapons` | Soldiers, zombies and animals |
| `Objects` | `Common`, `Weapons`, `Npcs` | Flags, dynamite, uniform lockers, loadout crates |
| `Vehicles` | `Common` | Everything to drive, tow, row or man, and the guns on tripods |
| `Aircraft` | `Common`, `Vehicles` | Models and guns of aircraft. An addon makes them fly |

A part never names anything of a part that it doesn't build on. Where two of them meet, as when a box of ammunition is set down against a vehicle's gun, they do so through an interface in `Common/Links.cs`.

To leave a part out, turn it off in `Mounts/Mcv/Gameplay.cs`, or delete its two folders and those of whatever builds on it. The mount has to build and run either way.

## Sides

A player is neutral until they put on a uniform at a locker or take a loadout from a crate. A uniform counts before a loadout, and a loadout counts for as long as the player has one of its weapons. Neutral players can't capture flags, and soldiers leave them alone until they are attacked. `Gameplay/Mcv/Common/Teams.cs` tells who is on which side, and `Gameplay/Mcv/Npcs/Soldier.Sides.cs` whom a soldier fights.

## Changing shared code

The rest of the Source code serves about twenty other games, and none of them may change because of this one.

- New behavior in shared code is a switch on `SourceGameMount`: a `virtual` member in `Mounts/Mcv/SourceGameMount.Mcv.cs` that does nothing by default, and an `override` in `Mounts/Mcv/Mount.cs`.
- The shared file gets a call of one line. The code behind it goes in a partial class in an `Mcv` folder.

## Adding something

| To add | Where |
| --- | --- |
| A weapon | Nothing to do. `Mounts/Mcv/Weapons/Weapons.cs` makes one for every script the game has in `scripts/weapon_*.txt`, and sorts it into the spawn menu by the type in the script |
| A vehicle, trailer or boat | A `VehicleDefinition` in the `Mounts/Mcv/Vehicles` file for its kind, and its name under a heading in `Vehicles.cs` |
| A gun on a tripod | A `GunKind` in `Guns()`, in `Mounts/Mcv/Vehicles/MountedGuns.cs` |
| A zombie or animal | A row in `Mounts/Mcv/Npcs/Zombies.cs` or `Animals.cs` |
| An army | An entry in `Army.All`, in `Gameplay/Mcv/Npcs/Army.cs`. Its soldiers, locker and crate follow from that |
| Something to place by hand | `Objectives()` in `Mounts/Mcv/Objects/Objectives.cs`, and a heading for it in `ListObjects` there |
| A picture for the spawn menu | `MenuPicture` in `Gameplay/Mcv/Common/MenuPicture.cs` has an angle, a size and a light for each kind of item. An item sets one of them in its `Build` step. Weapons, lockers, soldiers and two zombies have a model of their own for the picture |

The Sandbox game's spawn menu shows all of this in two places. Under Your Spawnlists there is a page for each kind with headings, which every part fills in with its `List...` method (`Mounts/Mcv/Mount.cs` declares them). The Entities tab only has one list in alphabetical order for each game, so titles there start with what a thing is, such as "Tank: T-55".

If an addon could use what you added, list it in [Mods.md](Mods.md) and raise `ModSupport.Version`.

## Console settings

Players find most of these in the game's settings under Military Conflict: Vietnam. The ones marked "Server" are the host's and apply to everybody.

| Setting | Default | Whose | What it does |
| --- | --- | --- | --- |
| `mcv_sky_live` | on | Player | Draws the sky live with its clouds. Off shows the game's still picture of it |
| `r_rainparticledensity` | 1 | Player | How much rain, ash and fog there is, from 0 to 10 |
| `mcv_menu_names` | on | Player | Shows the names under this mount's icons in the spawn menu, and on an addon's spawnlist that needs this mount |
| `mcv_own_arms` | off | Server | Weapons show your own player model's arms in first person instead of a soldier's |
| `mcv_objective_flags` | off | Server | Shows the flags of the conquest and capture the flag modes on maps |
| `mcv_demolition_objects` | off | Server | Shows the explosives and crates of the demolition mode on maps |
| `mcv_npc_loadout_year` | any | Server | US and VC soldiers only carry weapons first made by this year |
| `mcv_npc_loadout_special` | off | Server | US and VC soldiers carry the game's special loadout |
| `mcv_npc_ww2_all_weapons` | off | Server | WW2 American and German soldiers carry any weapon their country made by 1945 |
| `mcv_binoculars_all_strikes` | off | Server | Binoculars of both sides call all four strikes |
| `mcv_tripwire_width` | 0.08 | Server | Thickness of the wire of newly placed mines, in inches. Only how it looks |
| `mcv_tripwire_color` | plain wire | Server | Color of that wire, such as `red` or `#59574d` |
| `mcv_barrage_shells` | 7 | Server | Shells in a creeping barrage |
| `mcv_barrage_step` | 384 | Server | Inches from one shell to the next |
| `mcv_barrage_spread` | 268.8 | Server | Inches a shell may land from its step |
| `mcv_barrage_delay` | 6 | Server | Seconds from the call to the first shell |
| `mcv_barrage_gap_min`, `mcv_barrage_gap_max` | 0.4, 0.6 | Server | Seconds between shells |
| `mcv_barrage_damage` | 125 | Server | Damage at the center of a shell's blast |
| `mcv_barrage_radius` | 384 | Server | Radius of a shell's blast, in inches |

## Left out on purpose

- The AI of the game's bots, its game modes, and its movement, stamina and accuracy. NPCs use s&box's own AI and players move as they do in any s&box game. Flags and dynamite are there to place by hand.
- Vehicles are only models in the game. Their engines, handling and seats are made for this mount, from the real ones' published numbers.
