# Guns, view models and reloads

Everything that a player holds and that fires is a `Firearm` or derives from it: `Launcher` (rockets, grenades, bolts, flares), `FuelWeapon` (flamethrowers, chainsaw) and `Binoculars`. Blades, grenades and mines have classes of their own, but share the view model and the world model's appearance with guns. Melee weapons and grenades also share the slowdown, and melee weapons the first draw.

| Folder in `Gameplay/Mcv/Weapons` | What is in it |
| --- | --- |
| `Scripts` | `WeaponScriptData`: the values of a weapon's script |
| `Firearms` | `Firearm`, one component in a file per topic, and the launchers |
| `Scopes` | The second camera behind a scope's lens, and the blur around it |
| `ViewModels` | What the holder sees: `WeaponViewModel`, the arms on it, the lean while strafing |
| `WorldModels` | What everyone else sees, the poses of players' bodies, and spawned models that can be picked up |
| `Reloads` | The game's own reload animations on guns in players' hands |

## From script to gun

1. The mount reads every `scripts/weapon_*.txt` (`Mounts/Mcv/Weapons/Weapons.Scripts.cs`). The shared code of the Source games fills in `SourceModelWeaponData`, and `WeaponScriptData.Read` adds the fields that only this game has.
2. `Mounts/Mcv/Weapons/Weapons.cs` builds a prefab for each script. The type in the script decides the class. The prefab only gets what has to be known before the script is there: the models, the hold (the pose in which a body carries the weapon), the round that a launcher fires, the set of clips.
3. In play, `Firearm.Script` is the script's data. Values are read from it when they are needed, not copied to the component. The exceptions are the properties of s&box's own `BaseCombatWeapon`, such as `PrimaryDelay`, which the weapon's setup writes.

Scripts give distances in inches, which is also s&box's unit, speeds of bullets and rounds in meters per second, weights in kilograms and rates of fire in rounds per minute. `Read` turns rates into seconds between shots. Angles are in degrees, and spreads are the full angle of the cone.

A new script needs no code. A new field needs a property in `WeaponScriptData.cs`, a line in one of the `Read...` methods and the place that uses it.

## A frame of a gun

`Firearm.OnUpdate` runs on every machine. The first part keeps up what everyone sees: grenade mode, bodygroups, muzzle light, smoke, delayed sounds. The second part only runs for the player who holds the gun: fire mode, bash, wall check, walking speed, sights, scope, recoil and sway. If the gun isn't in this player's hands, `ResetHeldState` clears all of that instead.

| Runs on | What |
| --- | --- |
| The holder's machine | Input, aiming, spread, bullet traces, recoil, bash |
| The host | Rounds that fly (`SpawnRound`), what a clip holds in grenade mode, pairs, linked launchers, picking up live props |
| Every machine | Sounds and effects, by `Rpc.Broadcast`, and everything in `ViewModels` and `Reloads` that this machine's player sees |

`ModeIndex`, `BayonetFixed`, `BipodDown` and `SkinChoice` are synced by the holder. `GrenadeMode`, `LauncherRounds` and `IsFromSplitPair` come from the host.

## Keys

The game has a key for each action. Here they go with use: use + attack1 bashes, use + attack2 is the special attack, and use + reload changes the fire mode or puts on a rifle grenade. A tap of use alone changes a scope's zoom. `Firearm.UseKeys.cs` handles them, and also has the texts for the key hint and for the window under the weapon's card. A new action needs a change in `HandleUseKeys`, `ShowKeyHint` and `GetKeys`.

## Formulas

**Spread** is the script's spread for hip or sights, on or off the bipod, blended by how far the sights are up, times the fire mode's scale, times the scale for movement (`MovementSpreadScale`):

- On the ground the script has a scale for walking, sneaking, crouching and walking crouched. A sprint counts as twice the scale for walking.
- In the air it is 1, plus the extra below, plus `JumpSpreadScale` times a factor. The factor grows with the square root of the vertical speed: it is 0 up to a sixteenth of the jump speed (302 inches per second), 1 at the jump speed, and at most 2.
- The extra is 1 + `JumpSpreadScale` in the air. On the ground it drops to a tenth every 0.1 s.
- Soldiers and other NPCs shoot as if they had the sights partly up: three quarters with sniper and bolt-action rifles, and 0.3 with all other guns (`Firearm.Soldiers.cs`). There they also do their full damage to each other and 0.15 of it to players, and somebody who stands closer than the muzzle is still hit.

**Double action:** the shot comes 0.1675 s after the click, and only if the trigger is still held (`Firearm.DoubleAction.cs`).

**Damage** is multiplied by `RangeModifier` to the power of distance / 500 at each hit. As in the game, the distance is the whole one so far, so a bullet that goes through something loses more than its distance alone would take. Then come the scale of the body part and, behind a wall, the divisor of its material.

**Penetration**: a bullet goes through up to four objects. `TryPenetrate` traces back at the surface from every 4 inches behind it, up to the thickness that the gun gets through, and takes the first exit it finds.

**Ricochets** need more than 30 damage and a shallow angle. `BulletSurfaces` has the chance and the largest angle for each material, from 25 percent on metal at up to 8.6 degrees to 2 percent on grass.

**Sights** move at a speed proportional to the square root of the way that is left. They take 0.5 s up and 0.33 s down for an `AimSpeed` of 1.

**Recoil** moves the view and leaves it there: by `HipRecoil`, or by a blend from `AimedRecoil` to `SustainedRecoil` that takes `RecoilRampTime` seconds of sustained fire. Crouching halves it, and a bipod takes it away. `SustainedRecoil` isn't the script's maximum. It is only part of the way there from `AimedRecoil`: half of it for a `RecoilRampTime` of 0.5 s, and all of it from 1 s. `ReadRecoil` works that out.

**Weight** scales the player's own speeds: walking by 1 - 5 × kg / 215 and running by 1 - 5 × kg / 268.5, but at least by 0.1. Aiming multiplies both by 130/276, sneaking by 0.52, and a bipod by 0. `MovementSlowdown` puts the player's own speeds back afterward, and leaves alone what something else has changed meanwhile.

## Two weapons in one

- **Rifle grenades** are a mode of the rifle. `GunSettings` keeps the gun's own ammunition, clip, times and sounds while those of the grenade's script are in their place.
- **A launcher under the barrel** is a second weapon in the inventory (`LinkedLauncher`), as in the game. It comes and goes with its rifle. Dropping either drops the rifle.
- **Pairs** are weapons of their own, named `dual_...`. `Firearm.PairMaking.cs` replaces two single guns by a pair when a player picks up the second one, and the other way around. `GunPairs` knows which belong together. The left gun has the extra round of an odd count, because the right one fires first.

## View models

Every clip exists for the hip and for the sights, and the pose parameter `ironsight` blends the two. Shots and bolt pulls are additive. `WeaponViewModel.Clips.cs` maps the game's activities (`ACT_VM_...`) to what the shared `ViewModel` plays. Rounds in a belt or magazine are bodygroups named `bullet1` and up, or pose parameters such as `ammo_fraction`, and events in the clips move them during a reload.

The game's view models have no arms. By default (`mcv_own_arms`) the player's own body supplies them:

1. `OwnArms` draws a copy of the body and of clothes with sleeves, attached to the weapon.
2. `ArmRetargeter` compares the arms of the soldier and of the body at rest once, and then moves the copy's arms to the soldier's on each frame. The fingers follow joint by joint. The hand is placed by its knuckles. The forearm and the upper arm may stretch by 15 and 30 percent to reach the elbow and the shoulder.
3. All other bones are scaled to nothing.

A body without arms and fingers like a person's, or a player in one of the game's uniforms, gets the soldier's arms from `SoldierHands`.

## Reloads in third person

The Sandbox game has one reload for all guns. `ThirdPersonReloadSystem` starts a `ThirdPersonReload` for each gun in a player's hands that is being reloaded. `ReloadAnimationSet` reads the soldiers' clips for its hold (`anim_prefix`), on a worker thread and once per session. Every clip is stored relative to the gun's main bone, so that it fits any body. Each frame, the gun's parts get their places by bone overrides, and the hands get IK targets. If the right hand leaves the gun, `ChestAnchoredGun` keeps the gun in front of the chest until the hand is back.

Soldiers don't use any of this, because they play the clips themselves.

## Known limits

- The game's stamina and its movement are left out. Players move as in any s&box game, apart from the slowdown.
- Reloading a rifle grenade shows nothing on the gun in third person. Pairs of guns are held in a pose of the soldiers' (`HumanWeaponPose`) and reload with that.
- Pistols, revolvers and machine pistols have a pose of the soldiers' too. In the Sandbox game's pose the arm doesn't move for a shot within about 0.3 s of the last one. Their hold follows the same hand targets as the body (`followsHandTargets` in `HumanHoldGraph`), so `ThirdPersonReload` works with it.
- Bodies need the bone names of s&box's own (`arm_upper_L`, `finger_index_0_L`) for own arms and for reloads.
- A scope draws the scene a second time. Its near plane is past the muzzle where possible, so that it can share the sun's shadows with the main view.
- `GrenadeClipSet` can also be `Underbarrel`, for a rifle that switches to a launcher instead of carrying it as a second weapon. No weapon of the game uses it.
