# Switches, shared code and objects

Three things: the class that mounts the game, what all parts of the gameplay share (`Gameplay/Mcv/Common`), and what a player places by hand (`Gameplay/Mcv/Objects`).

## The mount and its switches

`MilitaryConflictVietnam` is one class in several files. `Mounts/Mcv/Mount.cs` says where the content is and which switches are on. `Mount.Parts.cs` calls the parts of the gameplay, and each part implements its half in its own folder. A partial method without an implementation does nothing, so a deleted folder leaves no gap.

Code that all Source games run through never asks for this game by name. It asks a switch, which is a virtual member of the base class `SourceGameMount` in `SourceGameMount.Mcv.cs`, such as `DrawsSunShafts` or `FadesDistantProps`. The defaults are how every other mount behaves. Most are false. `CastsContactShadows` and `AnchorsWeaponHold` start as true.

To change shared code for this game only:

1. Add a virtual member under the fitting heading in `SourceGameMount.Mcv.cs`, with a default that changes nothing. Its comment says what it turns on and what happens otherwise.
2. Override it in `Mount.cs`. Only say why there, if the reason is a certain map, weapon or effect.
3. Ask for it at the one place in the shared code that differs.

Differences in the layout of map files are in `MapFormat.cs` instead.

`Gameplay.cs` has a switch for each part. Turning off weapons also turns off NPCs and objects, turning off NPCs turns off objects, and turning off vehicles turns off aircraft.

## Common

| Folder or file | What is in it |
| --- | --- |
| `PartInterfaces.cs` | Where parts meet that don't know each other. Each interface says who implements it and who asks |
| `Teams.cs` | Who is on which side. Any component can say it for its character through `ICaptureTeam` |
| `Units.cs`, `GameSpeeds.cs`, `TraceTags.cs`, `ModelSkins.cs`, `Boxes.cs` | Constants and small helpers |
| `PlayerRequest.cs` | What the host checks when a player asks for something: that they ask for themselves, and are in reach |
| `Combat` | Explosions, fire, smoke, the light of muzzle flashes, pictures for kill notices |
| `Maps` | Map entities that belong to gameplay: sound triggers, areas without air strikes, objects of game modes |
| `SharedClasses` | This game's additions to classes that all Source mounts share. They are partial classes in the namespace `Source1` |
| `Sky` | The live sky |
| `Soldiers` | Names for bodygroups, dyed cloth, bodies without an animation graph |
| `SpawnMenu` | Pages, names and pictures in the spawn menu |

Distances are in inches, times in seconds, angles in degrees and speeds in inches per second, unless a name or comment says otherwise. `McvMount.RoundGravity` is what rounds fall by, 9.81 m/s².

### Damage

- **Explosions** (`ExplosiveRound`): the game has each explosion once for every kind of ground. `BlastEffects` traces down, takes the letter of the surface's `gamematerial` and builds the effect's name from it, such as `vietnam_explosion_handgrenade_dirt`. Without an effect for that ground it takes `_default`, and then the plain name.
- **Fire** (`Burning`): 3 damage every 0.2 s, for 4 s unless the cause has a time of its own. It ends in water. `Burning.Ignite` is the only way in, and also handles props.
- **Flamethrowers** (`FlameJet`): 30 rays for each burst. Damage falls in a straight line with the distance, to a tenth at the least. Something catches fire after 0.2 to 0.5 s in the jet without a break.
- **Smoke** (`SmokeScreen`): a line of sight is blocked by more than 116.2 inches of smoke in all clouds together, or if one end is within 85% of a cloud's radius and the other is more than 48 inches away. `SmokeSightSystem` takes hidden people out of what soldiers and zombies see. They still hear them.

### The live sky

`LiveSky` draws the sky from the map's `env_sky`, as the game does when `mat_sky_force_static` is 0. With `mcv_sky_live` off, or if something is missing, the picture of the finished sky stays, which the `env_sky` also names.

- `LiveSky.Settings.cs` reads the keys of the entity. The defaults are the game's.
- `LiveSky.ShaderInputs.cs` turns them into what the shaders take: the coefficients of the Hosek-Wilkie model (`HosekWilkieModel`, from the published tables) and the sun's color, which is the game's own formula and table.
- `CloudDome` draws the clouds into a texture of 4096 x 1024 that covers every direction above the horizon. A compute shader refreshes one texel of each 4 x 4 block in view per frame, and tiles out of view 8 times more rarely. Without wind both take twice as long. The new value counts for a quarter at 60 frames per second and above, and fully at 30 and below.
- A map and its 3D skybox each have a sky. Only the map's draws clouds, and the skybox shows the same material.

The shaders are `live_sky.shader` and `live_clouds_cs.shader`. The noise comes from `materials/volumetric/clouds`.

### The spawn menu

Each part adds `SpawnPage`s. `SpawnlistSystem` turns them into spawnlists of the Sandbox game as soon as the mount is there. Items whose files the installed game lacks are left out (`BuildSpawnPages`). `ThumbnailView` has the camera and light for each kind of item. A prefab calls `ThumbnailView.Item.AddTo( root )` or one of the others. Pictures that show more than one model, such as a crate with a rifle, are models made by `SourceModelBuilder.CreateStillModel`.

## Objects

| Object | Component | Menu | Decides on the host |
| --- | --- | --- | --- |
| Crate of dynamite | `DynamiteCrate` | none | Side, how many, refill |
| Flag | `CaptureFlag` | none | Who holds it, progress |
| Uniform locker | `UniformLocker` | `UniformMenu` | The look, through `Wardrobe.MakeValid` |
| Loadout crate | `LoadoutCrate` | `LoadoutMenu` | The weapons, through `Armory.MakeValid` |

### Flags

The host counts the people beside the flag in `CaptureFlag.OnFixedUpdate`, moves `Progress` from 0 to 1 and changes `Owner`. All of the state is synced. Every machine sets the flag's model and skin from it and draws the state of the closest flag.

- With as many people as needed, a step takes `CaptureTime` or `NeutralizeTime`. One more takes 75% of that, two or more take half.
- Once everyone has left, a tenth of the progress is lost each second. If only the holder's side is there, all of it is lost at once.
- On a map, `vietnam_conquest_point` is the flag and `vietnam_conquest_area` the box around it, which refers to the flag by name (`Mounts/Mcv/Objects/Map.Flags.cs`). They can be captured while `mcv_objective_flags` is on.

Soldiers without an enemy or leader pick the nearest flag that needs them (`Soldier.Flags.cs`). One that enough others are taking counts as 1500 inches farther away for each soldier too many.

### Lockers and crates

`EquipmentStation` opens a `StationMenu` on the player's own screen. Nothing is sent until they confirm. Then the host checks that the player is in reach and replaces everything that the game doesn't allow.

`Wardrobe` (looks) and `Armory` (weapons) both have the same shape: `Create` for an army, `CreateRandom`, `MakeValid`, and `GetCategories` for the menu. A `Choice` holds the whole look or loadout as it would be after choosing it. `ChoicePicker` marks the one that equals the present one. What can be chosen comes from the game's loadout files in `resource`, by way of `Loadouts` in the NPCs' folder, and the names from its English texts.

A player in a uniform keeps their own body, which goes on holding weapons and being hit. It is hidden, and `BodyReplacement` moves the soldier to its pose after the engine has posed it (`PlayerSoldierSystem`). Until everything of the soldier can be drawn, the player's own body is shown. After death, the same class does this for the ragdoll, and the host dresses the player again when they are back.

## Adding something

- **An object to place:** an `EntityDefinition` in `PlaceableObjects()` in `Mounts/Mcv/Objects/Objects.cs`, and a heading in `AddObjectPages` there. Its `Build` calls `PlaceablePrefab.AddBody` for the model, collision and network mode, and adds the component and a `ThumbnailView`.
- **A loadout crate:** a row in `LoadoutCrate.Kind.All` with the army, the weapon on the lid and the crate's skin.
- **Something else to choose in a menu:** a slot in `Armory.Slots`, or a category in `Wardrobe.Categories.cs` and its check in `Wardrobe.MakeValid`. The choice also needs a field in `LoadoutChoice` or `Outfit`.
- **A meeting point of two parts:** an interface in `PartInterfaces.cs`. If nobody implements it, whoever asks has to go on without.

## Known limits

- Of the flags on maps, only those of conquest can be captured. Those of capture the flag are only shown.
- A player whose body isn't built like a person's keeps it when they put on a uniform, because `SoldierRetargeter` has no pose for it.
- `Hint` shows one line at a time. A new one replaces the last.
- With a US or Viet Cong player or soldier beside a flag, Soviets there aren't counted, except at a flag of their own.
