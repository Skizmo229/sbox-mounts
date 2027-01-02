# NPCs: soldiers, zombies and animals

How soldiers, zombies and animals work. The code is in `Gameplay/Mcv/Npcs`, and the tables of what exists are in `Mounts/Mcv/Npcs`.

## Overview

All NPCs build on s&box's NPC classes, through the Source mount's `CombatNpc` (soldiers) and `CreatureNpc` (zombies and animals).

| Type | What it does |
| --- | --- |
| `Soldier` | A soldier with a loadout and an outfit. The files beside it hold combat, sides, and medical and ammunition boxes |
| `Army` | An army: its loadout file, side, faces and voice |
| `Loadouts` | What each class can carry and wear, read from the game's loadout files |
| `Outfit`, `SoldierDresser` | What a soldier wears, and the code that puts it on a body |
| `SoldierRetargeter` | Moves a soldier's body like a player's, for players in uniform |
| `Zombie` | What all zombies share: looks, chasing, staggering, sounds |
| `ZombieBehaviour` | Base of the components for what only some kinds do, in `Zombies/Abilities` |
| `Animal`, `AnimalBehaviour` | A land animal, and what it does by itself |
| `Fish`, `FishMovement`, `DeadFish` | A fish, how it swims, and its body |

Distances are in inches, speeds in inches per second, times in seconds and angles in degrees.

## Host and other machines

The host decides everything: targets, paths, weapon choice, attacks and damage. The other machines get the results through synced properties and broadcasts:

- `Soldier.OutfitJson` is the outfit as JSON. Every machine dresses its own copy of the soldier.
- `Zombie.AppearanceSeed`, `HatModel` and `ClothesColor`, `Animal.SkinSeed` and `Fish.Skin` do the same for creatures.
- `ClothesDye.ClothesColor` does it for a zombie's or civilian's model that a player spawned as a prop. `ClothesDyeSystem` adds it to those whose textures mark the cloth.
- Zombie abilities sync what they are doing, such as `ZombieGun.State`. Animations and looping effects follow from that.
- `PlayVoice` and `ZombieEffects.PlayEffect` play sounds and effects everywhere.

## Soldiers

When a soldier spawns, the host does this in order:

1. If the server's settings ask for other loadouts, `SoldierWeaponPicker` picks the primary weapon. Then `SpawnChoice` picks a face, and a weapon from the prefab's list or the one that was just picked.
2. A soldier without a class gets one that can carry that weapon. This is so for the armies of the Second World War, which have one prefab each.
3. `Loadouts.PickSecondaryItems` picks a sidearm, grenades and equipment, and `Outfit.PickRandom` picks clothes.

`Soldier.ChooseWeapon` runs four times per second and decides what to fight with. `Soldier.GetRelationship` decides whom to fight: sides that aren't at peace (`Teams.AreAtPeace`), and any NPC that is hostile. Players without a uniform or loadout are left alone until they attack.

Medics and gunners look after others once they have seen no enemy for six seconds. They throw a box, and a thrown box is back after 30 seconds.

### Clothes

The jacket, trousers and gloves in an `Outfit` are random rolls, because the number of choices is only known once the model has loaded. Roll 0 is the usual choice. For any other roll and `count` choices, `RollToChoice` gives `1 + roll % (count - 1)`.

A body's model has about 600,000 vertices, and the engine draws nothing of it for one to four seconds. `SoldierReveal` hides the hat and the gun for that long. `ModelRenderProbe` finds out when the model is ready by rendering it into a texture of 16 by 16 pixels.

### Players in uniform

`SoldierRetargeter` first turns every bone of the soldier like the player's. Then it moves each hand and foot to the player's with two-bone inverse kinematics. With the lengths `a` and `b` of the upper and lower bone and the distance `d` to the target, the law of cosines puts the elbow or knee at `(a² - b² + d²) / 2d` along the line to the target. It bends the way that the player's does.

## Zombies

Every frame the host asks the zombie's `ZombieBehaviour` components in the order in which they were added, until one takes over (`Think` returns true). `ZombieRise` comes first and `ZombieClaws` last. An ability that needs the arms says so with `KeepsArmsBusy`, and then no other attack starts.

Attacks land at the events in the model's clips, such as `AE_NBZ_ATTACK_MELEE`. A melee hit or explosion that takes enough of a zombie's full health at once (`StaggerHealthFraction`, a quarter by default) makes it stagger, which interrupts every ability.

## Animals and fish

An animal wanders around its home, follows a leader, avoids people, and flees from shots or charges. `GunfireListener` tells it about shots within its hearing and about bullets that land near it.

A fish looks for open water ten times per second. If the way ahead is blocked, it tries nine other directions and takes the one with the best score: the open share of the distance that it looks ahead, minus the detour divided by 450, minus the turn from its present direction divided by 700.

## Where the data comes from

| File of the game | What it gives |
| --- | --- |
| `resource/vietnam_loadout.txt` | Weapons and clothes of both armies in Vietnam |
| `resource/vietnam_loadout_outfits.txt` | Which hats the game's bots wear with which uniform |
| `resource/vietnam_loadout_dov.txt` | The Second World War, where section `VC` holds the German weapons |
| `resource/vietnam_loadout_special.txt`, `resource/loadouts/` | Loadouts for the server's settings |
| `resource/loadouts/mcv_weapon_by_year.csv` | The year that each weapon was first made, for the setting with all weapons of the Second World War |
| `cfg/zombie_skill.cfg` | Health, speed and damage of the zombies |

If the installed game lacks one of the zombies' settings, the number in `ZombieDefinitions` is used. The game has no loadout for the Soviets. `Army.SovietLoadout` stands in for one. The crates of that war offer more than its soldiers carry: see `Ww2CrateLoadouts`.

## Adding something

- **A zombie:** a `ZombieKind` in `ZombieDefinitions.All`. Add components for its abilities in `Configure`. They come before the claws.
- **An ability:** a class that derives from `ZombieBehaviour`. Override `Think`, and `Interrupt` to end it cleanly.
- **An animal:** an `AnimalKind` in `AnimalDefinitions.All`.
- **An army:** an entry in `Army.All`, a row for each of its prefabs in `SoldierPicture.AllContents` (without it, the mount fails on a missing key), and a crate in `LoadoutCrate`. A new side also needs a place in `Teams`.

## Limits

- NPCs use s&box's own AI, not that of the game's bots.
- The game has the rooster and the water buffalo only as props, so what they do is made for this mount.
- The models of the rooster, buffalo and fish have no real ragdoll. They leave a stiff body. The rats' ragdoll is made by this mount (`AnimalModels.cs`).
- Only zombies of the horde can be dyed. The textures of the others don't mark their cloth.
- A shot that hits within 120 inches counts as a melee stroke for animals, and is only heard from 300 inches.
