# Addons for the Military Conflict: Vietnam mount

An s&box addon can't hold compiled C#, only scripts (`.csx`), prefabs and assets. So what works hard, such as guns, tracks and soldiers, stays in this mount, and
an addon puts it together or adds to it. This page says what an addon can count on.

## The version

`Source1.Mcv.ModSupport.Version` goes up by one with every addition to this page. Nothing on it is renamed or taken away. Ask for the type by its name first: a
script that names a type which isn't there stops at that line.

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

Load these with `GameObject.GetPrefab( "mount://mcv/..." )` or `Model.Load( "mount://mcv/....mdl.vmdl" )`. A prefab is null when the player lacks the game, or
when the mount was built without that part.

**Weapons**, `entities/weapons/<name>.prefab`: the name of the game's own script without `weapon_`, such as `ak47`, `m16a1`, `rpg7` and `m26`.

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

**Aircraft**, for an addon that makes them fly. The models have a bone for every rotor, propeller and wheel. In `models/props_vehicles/flyable/<name>.mdl.vmdl`:

```text aircraft
uh1 ah1 oh6 mi4 ch47 a1 c123 f4
```

Their guns, `entities/items/<name>.prefab`, some with their gunner's seat, to go on the aircraft at its middle:

```text items
gun_m60_door gun_ah1_chin gun_mi4_gondola arms_ah1 arms_oh6 arms_a1 arms_f4
```

Their sounds, `sounds/aircraft/<name>.sound`:

```text sounds
helicopter piston piston_far
```

## Components

A script can use these by name, such as `GetComponent<Source1.Mcv.VehicleCrew>()`, and read what is listed. It sees no other classes of the mount, and none of
their internal members.

| Component | On | What there is to read |
| --- | --- | --- |
| `Source1.Mcv.Firearm` | guns | everything of a `BaseCombatWeapon`. The one component here that a script can derive from |
| `Source1.Mcv.Melee`, `GrenadeWeapon`, `Launcher` | the other weapons | everything of a `BaseCombatWeapon` |
| `Source1.Mcv.Soldier` | soldiers | `Side` ("US", "VC", "WW2_US", "WW2_GER", "WW2_SOV"), `Role`, `Health` |
| `Source1.Mcv.Zombie`, `Animal` | those | `Health`, `WalkSpeed`, `RunSpeed` |
| `Source1.Mcv.VehicleCrew` | vehicles | `Driver`, `Passengers`, `Inside` |
| `Source1.Mcv.VehicleSeat` | their seats | everything of a `BaseChair`, such as `IsOccupied` and `GetOccupant()` |
| `Source1.Mcv.VehicleHealth` | vehicles | `Crew` |
| `Source1.Mcv.MountedGun` | guns on tripods | `Title` |
| `Source1.Mcv.CaptureFlag` | flags | `Letter`, `Owner`, `Capturer`, `State`, `Progress`, `Radius` |

## The parts of the mount

The gameplay is in five parts on top of the maps, models and sounds. Each has a folder in `Gameplay/Mcv` and one in `Mounts/Mcv`.

| Part | Builds on |
| --- | --- |
| `Common` | nothing. It's always there |
| `Weapons` | `Common` |
| `Npcs` | `Common`, `Weapons` |
| `Objects` | `Common`, `Weapons`, `Npcs` |
| `Vehicles` | `Common` |
| `Aircraft` | `Common`, `Vehicles` |

A part never names anything of one that it doesn't build on. Where two of them meet, as when a box of ammunition is set down against a vehicle's gun, they do so through an
interface in `Common/Links.cs`. To leave a part out, turn it off in `Mounts/Mcv/Gameplay.cs`, or delete its two folders and those of whatever builds on it. The mount
must build and run either way.
