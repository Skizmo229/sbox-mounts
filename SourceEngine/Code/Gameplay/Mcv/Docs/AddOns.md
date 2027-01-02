# Weapons from add-ons

An s&box add-on can bring weapons in this game's own formats: weapon scripts, models (`.mdl`), materials (`.vmt`, `.vtf`), sounds and icons. The mount reads them like the game's own, so they get everything that the game's weapons have: recoil, spread, scopes, bayonets, bipods, rifle grenades, reloads, soldiers' arms and weapon cards. The game has to be mounted.

## What the add-on needs

A folder `mcv_content` in its assets, with one or more VPK archives, version 1 or 2, named like the game's: `name_dir.vpk`, and `name_000.vpk` and on for the data. In the project's settings, `mcv_content/*` has to be under Resources, or the archives aren't published.

Inside an archive are the game's folders:

| Path | What |
| --- | --- |
| `scripts/weapon_<name>.txt` | One script for each weapon, in the format of the game's |
| `models/weapons/` | Its view model and world model |
| `materials/` | What the models need |
| `materials/panorama/images/icons/equipment/weapon_<name>.svg` | The icon on its card and in the weapon bar |
| `scripts/<archive>_sounds.txt`, `sound/` | New sounds, in the format of the game's sound scripts |

**A file never replaces one of the game's.** If both have a file at the same path, the game's is used, so every weapon needs a name of its own, and so do its models, materials and sounds. Anything that the archive doesn't have comes from the game.

A pair of guns is called `dual_<name>`, and a rifle grenade `<rifle's name>_riflegrenade`. The mount finds what belongs together by these names.

## What a script says beyond the game's own keys

    "AddOn"
    {
        "base"      "weapon_m72"
        "heading"   "German: Launchers"
        "round"     "models/weapons/shells/my_rocket.mdl"
        "arms"      "american"
    }

| Key | What |
| --- | --- |
| `base` | The game's weapon whose special rules this one follows, for the few that go by a weapon's name. Examples: `weapon_m72` flies like that rocket, `weapon_auto5` is a shotgun that loads itself, and `weapon_m38s` is worked by hand after each shot |
| `heading` | Where the spawn menu's page of add-on weapons lists it |
| `round` | The model of the rocket or grenade that it fires. Left out for the base weapon's |
| `arms` | `american` or `vietnamese`: whose arms hold it, for a player who doesn't look like one of the game's soldiers |
| `tilt` | Tilt of its picture in the spawn menu, in degrees, for a weapon that doesn't fit in otherwise. Long guns have -35 and pistols -20, and less lifts the front. A pistol with a sword blade that points up looks right with 30 |

`printname`, `ammo_id_display` and `origin` can have the text itself in place of the name of one of the game's texts.

Soldiers and crates only use the game's own weapons.

## How it works

`AddOnContentSystem` tells the mount about the running game's files when a scene starts. `Mount.AddOns.cs` adds the archives behind the game's own content. If the mount was already read before the game had the add-on, as by the menu, it starts over once.
