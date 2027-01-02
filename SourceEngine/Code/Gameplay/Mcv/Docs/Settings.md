# Console settings

Admins find the Server settings in the Sandbox game's server settings, under Military Conflict: Vietnam. The Player settings are only in the console. All of them are saved.

**Player** settings are each player's own. **Server** settings are the host's and apply to everybody.

## Looks

| Setting | Default | Whose | What it does |
| --- | --- | --- | --- |
| `mcv_sky_live` | on | Player | Draws the sky live with its clouds. Off shows the game's still picture of it |
| `r_rainparticledensity` | 1 | Player | How much rain, ash and fog a map has, from 0 to 10. 1 is the game's own amount |
| `mcv_menu_names` | on | Player | Shows the names under this mount's icons in the spawn menu, and on an addon's spawnlist that needs this mount. Off shows a name while you point at its icon |
| `mcv_own_arms` | on | Server | Weapons show your own player model's arms in first person. Off shows a soldier's, as anyone in one of the game's uniforms always has |

## Keys

Each holds the name of a key or a mouse button, such as `H` or `mouse3` for the middle one. An empty setting turns the key off.

| Setting | Default | Whose | What it does |
| --- | --- | --- | --- |
| `mcv_look_key` | mouse3 | Player | Held in third person, turns the camera around you or your vehicle while you keep facing and aiming where you did |
| `mcv_stats_key` | I | Player | Opens and closes the facts about the weapon in your hands, or the vehicle you are in |
| `mcv_hitch_key` | H | Player | Hitches a trailer or towed gun from the driver's seat, and lets go of it |

## Maps

| Setting | Default | Whose | What it does |
| --- | --- | --- | --- |
| `mcv_objective_flags` | off | Server | Shows the flags of the conquest and capture the flag modes. Conquest's can be captured, by soldiers too |
| `mcv_demolition_objects` | off | Server | Shows the explosives and crates of the demolition mode |

## Soldiers

These apply to soldiers who spawn after the change, and to what loadout crates offer.

| Setting | Default | Whose | What it does |
| --- | --- | --- | --- |
| `mcv_npc_loadout_year` | any | Server | US and VC soldiers only carry weapons first made by this year, from the game's own loadout for it. The years are 1918, 1941, 1945, 1953 and 1963 to 1970 |
| `mcv_npc_loadout_special` | off | Server | US and VC soldiers carry the game's special loadout, which has more and rarer weapons. It goes together with a year |
| `mcv_npc_ww2_all_weapons` | off | Server | WW2 American and German soldiers carry any weapon that their country made by 1945, and now and then a German has a captured one |

## Weapons

| Setting | Default | Whose | What it does |
| --- | --- | --- | --- |
| `mcv_binoculars_all_strikes` | off | Server | Binoculars of both sides call all four strikes, instead of air strikes for the US and artillery for the VC |
| `mcv_tripwire_width` | 0.08 | Server | Thickness of the wire of newly placed mines, in inches. Only how it looks |
| `mcv_tripwire_color` | plain wire | Server | Color of that wire: a name such as `red`, or a code such as `#59574d` |

### The creeping barrage

One of the strikes that binoculars can call. Its shells land one after another along the line of sight.

| Setting | Default | Whose | What it does |
| --- | --- | --- | --- |
| `mcv_barrage_shells` | 7 | Server | Number of shells |
| `mcv_barrage_step` | 384 | Server | Inches from one shell to the next |
| `mcv_barrage_spread` | 268.8 | Server | Inches a shell may land from its place in that line, to the side and along it |
| `mcv_barrage_delay` | 6 | Server | Seconds from the call until the first shell drops. It lands about a second later |
| `mcv_barrage_gap_min`, `mcv_barrage_gap_max` | 0.4, 0.6 | Server | Seconds between shells. The part of a gap above 0.99 seconds counts twice |
| `mcv_barrage_damage` | 125 | Server | Damage at the center of a shell's blast |
| `mcv_barrage_radius` | 384 | Server | Radius of a shell's blast, in inches |
