# Maps, models, materials and particles

How the mount turns the content of Military Conflict: Vietnam (MCV) into s&box's, beyond what it shares with the other Source games. The shared importer does most of the work. MCV is a fork of the CS:GO branch of Source, so many of the additions are features of that branch.

## How it hangs together

The shared classes (`BspFile`, `MapLoader`, `MdlFile`, `SourceModelBuilder`, `SourceMaterialBuilder`, `SourceParticlePrefabLoader`) are `partial`. A shared file calls a method in one line, and the method is in an `Mcv` folder. What it does depends on a switch: a `virtual` member in `Mounts/Mcv/SourceGameMount.Mcv.cs` that does nothing by default, with an `override` in `Mounts/Mcv/Mount.cs`. Differences of the map file itself are switches of `BspFormat`, overridden in `Mounts/Mcv/MapFormat.cs`.

| Folder | What it does |
| --- | --- |
| `Formats/Mcv` | Reads what the files have beyond the shared formats: detail sprites, sun amounts, rope light, fading animation layers |
| `Resource/Map/Entities/Mcv` | Map entities. `Map.MountEntities.cs` has the table from class name to loader |
| `Resource/Mcv/Maps` | The baked sun, grass, clips, the sky's picture, post-processing |
| `Resource/Mcv/Materials`, `Models`, `Particles`, `Sounds` | The other kinds of content |
| `Components/Mcv/Maps` | Components that a loaded map gets |
| `Components/Mcv/Particles` | Components on particle prefabs, one for each Source operator that s&box has no match for |

Distances are in inches, the unit of Source and of s&box. Angles are in degrees, times in seconds.

## What runs where

Map content is decoration, so every machine loads the map and runs these components for itself. A dedicated server skips whatever is only seen or heard. Three cases need care:

- `MapTrains` simulates its entities on every machine from the moment it loads the map. If a carried prop is networked, only the machine that owns it moves it.
- `PropFade` changes materials on the renderer. A guest gets the host's renderer, so the component clears all material overrides when it is enabled.
- `MapSpotlight` and `MapParticleSystem` can be switched by the map's logic. That state isn't synced.

Particles are also created on worker threads. What initializers share (`PrecipitationVolumes`, `SourceParticleLifetimes`, `SourceParticleImpactLifetime`) is behind a lock or replaced as a whole.

## Light

**The baked sun.** CS:GO's branch stores how much of the baked light is the sun's, so that a live shadow can take only that part away.

- Lightmaps have it in an extra plane after the planes of light. `WriteSunAmounts` puts it into the alpha of the encoded light, as `amount * 4096` in 16 bits.
- Static props have it in the fourth byte of each of a vertex's three light samples. Their baked colors leave the sun out, so `StaticPropLighting.AddBakedSun` adds `sun * amount`.
- Four-layer surfaces without live shadows get the sun's color (`ExcludeLiveSun`), or the sun would be on them twice.

**Live shadows** only reach as far as the `SunShadowDistance` switch says. `MapShadowRange` sets the engine's console setting for it and puts the player's value back later.

**Exposure** (`MapBloom`, `BrightnessHistogram`). A compute shader sorts 256 × 128 samples of the screen's middle into 512 ranges of brightness, from 2^-14 to 2^8. The exposure is the larger of `0.6 / brightness of the brightest 2%` and `0.03 / median brightness`, within the limits of the map's `env_tonemap_controller`. The counts are read back a frame later, five times a second.

**Ambient occlusion** has the defaults of the game's `mat_ssao_*` settings, and **sun shafts** those of the `vol_*` keys of `light_environment`.

**Ropes** (`BspFile.ComputePointLight`) have the color of the light from all sides together and the brightness of the brightest side, at most 1.

**Smoke and other effects that a map places** take the same light, where they stand (`SourceParticleWorldTint`). An effect's `Color Random` step says how far its color moves toward the light (`tint_perc`), how the two are mixed (`tint blend mode`), and between which limits the light counts. Effects that the game plays later, such as explosions, keep their own colors.

## Things on the map

- **Grass and other detail sprites** come from the `dprp` game lump. The game ignores the angles stored there and derives a direction from the position (`ComputeDetailYaw`). Sprites in the same cell of 1024 inches share a mesh.
- **Cables** at rest are drawn in batches by `MapCables`. A cable that something moves, or that breaks, leaves its batch (`SourceMapCable.TryStayBatched`) and is simulated as before.
- **Props that fade** (`PropFade`): the opacity is `(end² - distance²) / (end² - start²)`, which is the game's rule. It changes in 64 steps to save updates. Through a scope, props count as nearer.
- **Spotlights** follow Source's `point_spotlight`. The strip fades between 4 and 1 times the beam's width from its axis. The halo's strength is `(2 * cosine)²`, at most 1, for the angle between the beam and the viewer.
- **Hanging props**, such as chandeliers and signs, hang on the map's `phys_ragdollconstraint` and `phys_hinge` (`Map.HangingProps.cs`). Glows that the map puts on a prop move along with it. Joints between two props aren't made.
- **Shopkeepers**: a `cycler` plays one animation over and over, like a `prop_dynamic` with a default animation.
- **Player clips** are hidden from traces unless somebody can walk on them: a normal at least 0.7 upright, or a level top on a clip that is at most 56 inches high.
- **Precipitation** (`func_precipitation` of type 8) plays three particle systems around the viewer. Older types aren't drawn. `r_rainparticledensity` scales it.
- **Light on characters, vehicles and loose props** comes from light probes in the cells of the map (BSP leaves). s&box searches the list of probe volumes from start to end for each moving model in view, in every frame, and a map has 1,800 to 4,500 cells. `LightProbeJoiner` joins neighboring ones (`JoinsLightProbeCells`) from the smallest up, as long as one grid of probes gives the same light at test points all over the box and at most four lamps shine into it, which is as many as the engine keeps per volume. It compares each side of a test point as it looks on the screen: with the average of all sides instead, doors were too bright on their dark side. Between a quarter and two thirds of the volumes are left. Cells that stay on their own have the same probes as from the shared loader. At half of the places in a map the light is within 0.4% of what it was, at 90% within 3%, and at 99% within 4 to 20%, depending on the map. It pays off in large fights: with 30 soldiers running on `mcv_saigon`, this and the draw distance of effects together gave 73 instead of 30 frames per second.
- **Parts that can't be seen** are skipped by the shared `SourceVisibility`, from the visibility data and area portals that the map was compiled with. It covers the walls and ground, water, and props that never move. Grass and cables aren't in it. With `CullsFromFinalView` it goes by the view after vehicles and gun sights have moved the camera. From the player's own view, rooms would be missing behind a car.
- **Trains** (`Map.Trains.cs`, `MapTrains`): the loader starts from props on a `func_tracktrain` and collects every entity that is connected with them. If a path misses a point, it goes on with the nearest other piece. The shared loader has simpler trains for other games (`TrackTrain`). `RunsTrackTrains` turns those off, because they stay out of the 3D skybox and never turn.

## Models

- `Model.EyeBones.cs` adds the bones `eye_L` and `eye_R`, so that tools can turn the eyes.
- `Model.FaceShapes.cs` gives a face without shapes those of another model. The two are aligned by the eyes, and each vertex within 9 inches of them moves as the donor's four nearest vertices do. Beyond 0.9 inches from the nearest one it doesn't move.
- `ViewModelPropLoader` makes a prop of a view model: at rest, centered, with a hull. Loose pieces with less than a quarter of the largest piece's area are left out.
- `MdlFile.LayerFades.cs` reads animation layers that a pose parameter fades in. In the file, such a layer has an end equal to its start.

## Particles

`TryExtraInitializer`, `TryExtraOperator` and `TryExtraRenderer` get each step of a PCF file before the shared loader does. They return false for what they don't know. Some limits of s&box shape the code:

- A particle with a lifetime below about 0.0001 seconds never ends, so the shortest is 0.001.
- The fraction of an emission rate is dropped, so `SourceParticleSlowEmission` emits below one particle per second.
- `DeathTime` is worked out again every step, so `SourceParticleLifetimes` kills particles itself.
- Sprites with a Refract material bend a copy of the scene from before anything translucent was drawn, so they wipe out smoke and flames behind them. Only raindrops are drawn that way (`DrawsRefractParticles`). A negative amount draws nothing, so `FinishSprite` takes the absolute value.
- `SourceParticleDrawDistance` hides an effect beyond its "maximum draw distance" by the game's rule: from the camera to the box around its particles, without a fade, and only for the effect as a whole. Model particles, such as falling leaves, have to be removed instead of hidden, because s&box searches for the light of hidden models too.
- Additive sprites aren't sorted among translucent ones. `SourceParticleSortedGlow` draws them as translucent ones with an opacity of 2/255 and brightens them to match.
- A sprite has one sequence. For `$dualsequence`, `SourceTexture.GetColoredShapes` makes a new sheet of shapes in colors.

## Engine sounds

The game has recordings of idling engines only. `EngineSynthesizer` cuts them into beats (`BeatRecording`) and lays these out at the rate of a faster engine, once for each speed in its table, under load and coasting. It works on a thread when an engine is first heard. Until then `GetLayers` returns null. The random numbers have a fixed seed, so all machines make the same sound.

## Adding something

- **An entity**: a loader class and a `Build…` method in a new file in `Resource/Map/Entities/Mcv`, and a line in `FindMountSpecificLoader`. That list is only asked for what the shared list in `Map.Entities.Loaders.cs` doesn't have. If other games have the entity too, put it behind a switch. For an entity that is only a volume, use `CreateVolume`.
- **A particle operator**: a `case` in `Particle.Initializers.cs` or `.Operators.cs` with its name in small letters, or a test in `TryExtraRenderer` with its name as written, and a component if s&box has no match. An initializer that reads the velocity has to be added with `AddLateInitializer`.
- **An engine**: a member of `EngineSynthesizer.EngineKind` just before `Tracks`, a row in `Synthesizers`, and the same member at the end of `VehicleEngineSound.EngineKind`. One is cast to the other by number. Also add a rule that picks it in `VehicleBuilder.EngineKind`.
- **A mesh vertex or shader input**: names of parameters and attributes have to match the shader in `Assets/shaders/source1/mcv`. Vertex fields are matched by their `[VertexLayout]` attribute.

## Known limits

- Entities that a `point_template` holds are left out, because nothing spawns them.
- Screen-space particle systems, such as drops on the lens, and the older kinds of rain aren't drawn.
- Detail models and crossed detail sprites aren't drawn.
- `$phong_nocsm` highlights aren't drawn, because the game's engine picks their light.
- Trains that carry no props aren't simulated.
