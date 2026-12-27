# Addons for the Military Conflict: Vietnam mount

For people who make an s&box addon that uses this mount. [README.md](README.md) is about the mount itself.

An addon can't hold compiled C#, only scripts (`.csx`), prefabs and assets. So guns, tracks, soldiers and other heavy code are in the mount, and an addon puts them together or adds to them. This page lists what an addon can count on.

## The version

`Source1.Mcv.ModSupport.Version` goes up by one with every addition to this page. Nothing on the page is ever renamed or taken away.

Look for the type by its name first, as below. A script stops at a line that names a type which isn't there.

```csharp
bool IsMountTooOld()
{
	if ( TypeLibrary.GetType( "Source1.Mcv.ModSupport" ) == null ) return true;
	return Source1.Mcv.ModSupport.Version < 1;
}
```

| Version | Brought |
| --- | --- |
| 1 | Everything below |

## Paths

Load a prefab with `GameObject.GetPrefab( "mount://mcv/..." )` and a model with `Model.Load( "mount://mcv/....mdl.vmdl" )`. A prefab is null if the player doesn't have the game, or if the mount was built without that part.

**Weapons**, `entities/weapons/<name>.prefab`. The name is that of the weapon's script in the game without `weapon_`, such as `ak47`, `m16a1`, `rpg7` or `m26`.

**NPCs**, `entities/npcs/<name>.prefab`:

```text npcs
animal_buffalo animal_chicken animal_fish animal_rat animal_rooster us_assault us_engineer us_gunner us_medic
us_radioman us_sniper vc_assault vc_engineer vc_gunner vc_medic vc_radioman vc_sniper ww2_ger ww2_sov ww2_us
zombie_armor zombie_bloat zombie_buffalo zombie_elephant zombie_gunner zombie_havoc zombie_horde zombie_hound
zombie_hound_burning zombie_kamikaze zombie_napalm zombie_orange zombie_punji zombie_rat zombie_screamer
zombie_slasher
```

**Vehicles, trailers and guns to man**, `entities/items/<name>.prefab`:

```text items
ambulance_wc54 apc_btr152 apc_btr152_camo apc_btr152_covered apc_m113 apc_m113_m40 apc_m132 apc_type63 bicycle
boat_lssc boat_pbr boat_sampan boat_sampan_longtail bus car_datsun_510 car_renault_4cv cyclo dshk forklift
gun_52k gun_m114 gun_zis3 jeep_gaz69 jeep_gaz69a jeep_gaz69a_top jeep_m38 jeep_m38_litter jeep_m38_m2
jeep_m38_m40 jeep_m38_radio jeep_m38_top jeep_uaz469 launcher_s125 m134 m2browning m40rr minibus_lambro mk19
moped scooter ship_cargo spg9 tank_m107 tank_m42 tank_m551 tank_m56 tank_m60 tank_m60_flame tank_m60_mg
tank_ontos tank_pt76 tank_t55 tank_zsu57 trailer_bomb_cart trailer_bomb_cart_loaded trailer_m149 trailer_semi
truck_box truck_gaz63 truck_m35a2 truck_m35a2_covered truck_tanker truck_tractor truck_ural375
truck_ural375_s125 truck_zil157 truck_zil157_camo truck_zil157_s125 van_ford_transit
```

**Things to place**, `entities/items/<name>.prefab`:

```text items
ammobox_us ammobox_vc medicbox_us medicbox_vc capture_flag capture_flag_pole dynamite_crate dynamite_crate_small
loadout_us loadout_vc loadout_ww2_us loadout_ww2_ger loadout_ww2_sov uniforms_us uniforms_vc uniforms_ww2_us uniforms_ww2_ger uniforms_ww2_sov
```

**Aircraft**, for an addon that makes them fly, `models/props_vehicles/flyable/<name>.mdl.vmdl`. The models have a bone for every rotor, propeller and wheel:

```text aircraft
uh1 ah1 oh6 mi4 ch47 a1 c123 f4
```

**Pieces of aircraft**, for one that comes apart, `models/props_vehicles/flyable/parts/<aircraft>_<piece>.mdl.vmdl`, such as `uh1_blade_1`. Together they make up the whole aircraft, and each has all of its bones.

| Aircraft | Bones, besides `root` | Pieces |
| --- | --- | --- |
| `uh1` | rotor_main rotor_tail | hub blade_1 blade_2 tail_rotor skid_l skid_r stab_l stab_r tail boom body |
| `ah1` | rotor_main rotor_tail | hub blade_1 blade_2 tail_rotor skid_l skid_r wing_l wing_r stab_l stab_r tail boom body |
| `oh6` | rotor_main rotor_tail | hub blade_1 blade_2 blade_3 blade_4 tail_rotor skid_l skid_r tail boom body |
| `mi4` | rotor_main rotor_tail wheel_fl wheel_fr wheel_rl wheel_rr | hub blade_1 blade_2 blade_3 blade_4 tail_rotor wheel_fl wheel_fr gear_l gear_r strut_l strut_r tail boom body |
| `ch47` | rotor_front rotor_rear wheel_fl wheel_fr wheel_rl wheel_rr | hub_front blade_1 blade_2 blade_3 hub_rear blade_4 blade_5 blade_6 gear_fl gear_fr gear_rl gear_rr pylon rear body |
| `a1` | prop wheel_l wheel_r wheel_tail | prop gear_l gear_r wheel_tail nose wing_outer_l wing_outer_r wing_l wing_r stab_l stab_r tail boom body |
| `c123` | prop_l prop_r wheel_l wheel_r wheel_nose | prop_l prop_r gear_l gear_r gear_nose wing_outer_l wing_outer_r wing_l wing_r stab_l stab_r tail aft body |
| `f4` | wheel_l wheel_r wheel_nose | wheel_l wheel_r gear_nose nose wing_outer_l wing_outer_r wing_l wing_r stab_l stab_r fin aft body |

**Aircraft guns**, `entities/items/<name>.prefab`, to add as children of the aircraft:

```text items
gun_m60_door gun_ah1_chin gun_mi4_gondola arms_ah1 arms_oh6 arms_a1 arms_f4
```

- `gun_m60_door` goes at a door or window, turned to face out. It fits any aircraft.
- The other two `gun_` prefabs go at the aircraft's origin. All three `gun_` prefabs bring their gunner's seat.
- `arms_` prefabs are the pilot's weapons. They go at the aircraft's origin, and work for whoever sits in the seat (`BaseChair`) on an object named `pilot_seat`, which the addon makes. Every 15 seconds that the aircraft stands still, each weapon gets 38.5% of its rounds back. Bombs don't drop below a height of 600 inches.

| Prefab | Left mouse button | Right mouse button | Reload key |
| --- | --- | --- | --- |
| `arms_ah1` | 70 mm rockets | | |
| `arms_oh6` | minigun | | |
| `arms_a1` | 20 mm cannons | 70 mm rockets | bombs |
| `arms_f4` | 20 mm gun pod | bombs | |

**Aircraft sounds**, `sounds/aircraft/<name>.sound`:

```text sounds
helicopter piston piston_far
```

## A page in the spawn menu

Put a Sandbox Spawnlist (`.spawn`) in the addon with `"RequiredMount": "mcv"`. It gets a page of its own under Your Spawnlists, only shows for people who have this mount on, and has names under its icons.

## Components

A script can use these by name, such as `GetComponent<Source1.Mcv.VehicleCrew>()`, and read the members listed here. The mount's other classes and all internal members are out of its reach.

| Component | On | Members to read |
| --- | --- | --- |
| `Source1.Mcv.Firearm` | guns | everything in `BaseCombatWeapon`. The only component here that a script can derive from |
| `Source1.Mcv.Melee`, `GrenadeWeapon`, `Launcher` | the other weapons | everything in `BaseCombatWeapon` |
| `Source1.Mcv.Soldier` | soldiers | `Side` ("US", "VC", "WW2_US", "WW2_GER", "WW2_SOV"), `Role`, `Health` |
| `Source1.Mcv.Zombie`, `Animal` | zombies, and animals except the fish | `Health`, `WalkSpeed`, `RunSpeed`. For an `Animal`, a speed of 0 means that of its animation |
| `Source1.Mcv.VehicleCrew` | vehicles | `Driver`, `Passengers`, `Inside` |
| `Source1.Mcv.VehicleSeat` | their seats | everything in `BaseChair`, such as `IsOccupied` and `GetOccupant()` |
| `Source1.Mcv.VehicleHealth` | vehicles | `Crew` |
| `Source1.Mcv.MountedGun` | guns on tripods | `Title` |
| `Source1.Mcv.CaptureFlag` | flags | `Letter`, `Owner`, `Capturer`, `State`, `Progress`, `Radius` |
