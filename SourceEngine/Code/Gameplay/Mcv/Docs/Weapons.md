# Weapons

How the game's weapon scripts become weapons, and everything that isn't a gun: melee weapons, grenades, charges, mines, flamethrowers, strikes, medical and ammunition boxes and gas masks. Also what every weapon has around it: its card, icons, options and weight. Guns, launchers, view models and reloads are in [Firearms.md](Firearms.md).

Distances are in inches, which is the engine's unit. Times are in seconds, weights in kilograms, and speeds in inches per second unless a name says otherwise.

## From a script to a weapon

The game describes each weapon in `scripts/weapon_<name>.txt`. The mount makes a prefab for every one of them, so a weapon needs no code of its own. All of this is in `Mounts/Mcv/Weapons`:

| File | What it does |
| --- | --- |
| `Weapons.Scripts.cs` | Adds this game's fields to what the shared code reads from a script (`WeaponScriptData`). Reads the loadouts to tell whose arms a weapon shows |
| `Weapons.cs` | `CreateWeapons` goes through the scripts, and `MakeWeapon` picks what to build by the script's weapon type. Also the headings of the spawn menu |
| `Weapons.Guns.cs`, `Weapons.Equipment.cs` | One `Make...` method for each kind of weapon |
| `Weapons.Setup.cs` | `MakeSet`, which every kind goes through: name, pose, `WeaponWeight`, `WeaponOptions`, thumbnail and viewmodel |
| `Weapons.Thumbnails.cs` | Models and icons for the spawn menu and the weapon bar |

A `Blueprint` holds what a prefab is made from: the script, the name without `weapon_`, the title, and for a rifle the name of its grenade weapon. Titles come from `resource/vietnam_english.txt`. If several weapons share one, `WeaponVariantName` adds what tells them apart, for the spawn menu only.

The components are in `Gameplay/Mcv/Weapons`:

| Script type | Component | What leaves the hand |
| --- | --- | --- |
| `melee`, `fists` | `Melee` | `ThrownKnife`, for two bayonets |
| `grenade`, `smokegrenade`, `incendiary`, `c4` | `GrenadeWeapon` | `FragGrenade`, `SmokeGrenade`, `Molotov`, `ExplosiveCharge` |
| `mine` | `MineLayer` | `MineStake`, then `Mine` |
| `flamethrower`, `chainsaw` | `FuelWeapon` | |
| `equipment` | `Binoculars`, `SupplyItem`, `GasMask` | `Strike`, `SupplyBox` |

## Host and players

The player who holds a weapon decides what they do with it, as in the shared code. The host does what changes the world: it spawns projectiles, applies damage, places mines and gives out supplies. Methods marked `[Rpc.Host]` carry the request, and those marked `[Rpc.Broadcast]` show the result to everyone.

`UsableItem` is the base of mines and supplies. A use starts an animation, and the host makes it take effect at an event in that animation, or after a fraction of it. If the holder has put the item away by then, nothing happens.

`Strike` and `HealthRegeneration` exist on the host only. `PickupGlow`, `StrikeReadout`, `WeaponCard` and the gas mask's overlay exist only on the machine that shows them.

Soldiers use the same components. What a weapon has to know about a soldier goes through `ISoldier`: whom they attack, where a grenade should land, and whether they need supplies.

## Melee

`Melee.Kinds` says how attack2 works, by the script's class name. Blades stab, tools are wound up, fists have punches of their own, and the rest swing harder. `Melee.Swing.cs` has the numbers.

- A swing traces a line first, which meets hitboxes, and then a box 32 inches wide.
- Damage comes from the script. With blades and tools, a hit in the head does 1.5 times as much, or 150 more for a tool's heavy swing, and a hit in a limb 0.75 times as much. Fists and other weapons don't tell the parts of a body apart.
- A blade's stab does 150 to the head. From behind it does 180, or 190 with the katana. Behind means that the victim faces less than about 62 degrees away from the direction of the stab (a cosine above 0.475).
- Running makes tools and fists hit harder: `1 + 0.5 * f`, where `f` goes from 0 at the game's walk (215) to 1 at its sprint (268.5).

## Grenades and charges

A throw starts like one of Counter-Strike: Source (`Css.Grenade.ThrowDirection`): tilted up by 10 degrees if you look straight ahead, and less the farther you look up or down. Its speed is 6 in/s for each degree above straight down, and at most 750. Underarm it has half that speed, and rolled along the ground it has 420. A charge has 0.45 times the speed of a grenade. The thrower's own velocity is added.

The script gives damage, radius, fuse, skin and the colors of the smoke. `GrenadeWeapon.Smokes.cs` collects the colors, and `SmokeGrenade` raises them to the power of 2.2, as the game does.

For NPCs, a cloud has a radius of 166 inches ([how it hides people](SharedCode.md#damage)). The fog on a player's screen and the gas reach half the script's radius. Gas hurts once a second, from two seconds after it starts, unless the victim wears a mask.

`ExplosiveCharge.StickTo` attaches a charge to a surface. If the surface belongs to an object, the charge follows it, and drops when the object is gone.

## Mines

The wire runs between the attachments `wire_start` on the stake and `wire_end` on the mine. The host traces along it every 0.05 seconds, from 3 seconds after the mine was set. The trace looks past everyone the mine spares: the people of its `Side` except for its owner, and NPCs whose `ITripwireEvader.FitsUnderTripwires` is true, which are the rats.

## Strikes

`Binoculars` ask for a place and call `Strike.Call` on the host. A `StrikeProfile` describes each kind, with the game's own numbers and names. The creeping barrage takes its numbers from the [`mcv_barrage_...` settings](Settings.md#the-creeping-barrage), whose defaults are the game's.

- The first round is dropped 6 seconds after the call, from 3000 inches up at 3000 in/s, so it lands about a second later.
- The next one follows after a random interval between `MinInterval` and `MaxInterval`. The part of it above 0.99 seconds counts twice.
- Rounds fall from the open sky and hit the roof above the mark, as in the game.
- When its bomb has exploded, napalm leaves a `NapalmFire`, and phosphorus throws `PhosphorusFragment`s.

## Supplies

`SupplyItem` is the box or the morphine in the hand, and `SupplyBox` the box in the world. `SupplyRules` decides who gets what:

- Used from the hand, medical supplies give back 50% of full health. A medical box in the world gives doses of 5% a second to each hurt person within 64 inches, and has 75 of them. Whoever takes the box gets 1% for each dose that is left at once, but at most 50% if they threw it themselves. Every bit of healing starts `HealthRegeneration`, which adds 1% every half second until they are hurt again.
- An ammunition box holds 100 rounds, and gives a magazine for each gun once a second. A whole box taken from someone else also has a rocket or grenade for each weapon that needs one. One's own box never has.
- `SupplyRegeneration` gives a use back every 30 seconds, up to 3.
- `SupplyBox.Sources` says where a box comes from. Boxes on maps and spawned props of a box's model refill 30 seconds after they were used up.

## Cards, icons, options and weight

- `WeaponCardSystem` watches the local player's inventory and shows a `WeaponCard` for each new weapon. `WeaponFacts` collects the facts from the script, the game's texts and `resource/loadouts/mcv_weapon_by_year.csv`. `WeaponKeys` lists the special keys, and `ShotTargets` fires ten simulated shots at 10, 30 and 60 yards.
- `StatsKey` is the key that opens and closes a weapon's card, or a vehicle's facts while the player sits in one: I, or whatever `mcv_stats_key` says.
- `WeaponOptions` holds what a player can set on a weapon. `WeaponOptionIconSystem` updates the icons of weapons that are put away.
- `KillNoticeIconSystem` puts the game's icons into the Sandbox game's kill notices. It finds the feed by the name of its type.
- `WeaponWeight` gives a loose weapon its real weight. Hits push things as if they had their model's weight, so a lighter weapon takes only `weight / model weight` of each push.

## Adding something

- **A weapon of a known type:** nothing to do. A script is enough, except for the type `equipment`.
- **A new type:** a component, a row in `MakeWeapon`, a heading in `WeaponHeadingOf` and in the list `WeaponHeadings`, and lines in `WeaponKeys.GetKeys` for its card.
- **An item that is used**, of the type `equipment`: derive from `UsableItem` and implement `SelectActivity` and `TryUse`. Then add the script's name to `MakeEquipment`, which builds the prefab.
- **A kind of strike:** a value at the end of `Strike.Kinds`, a row in `StrikeProfile.Get`, and its place in `Binoculars.AvailableStrikes`.

## Known limits

- With intervals above 0.99 seconds, the shells of a barrage are farther apart than the settings say, up to 9 seconds for a setting of 5.
- Someone who joins while a smoke grenade burns sees its fog for the full 20 seconds from then on.
- A trace can leave out at most eight tags. The engine's bullet traces use all of them, so no tag may be added to those.
