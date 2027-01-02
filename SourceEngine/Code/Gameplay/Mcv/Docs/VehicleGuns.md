# How vehicles are built, and their guns

In the game, vehicles are scenery. This part of the mount turns their models into vehicles that can be driven and fought from. [Vehicles.md](Vehicles.md) is about the tables that describe them, and [Driving.md](Driving.md) about how they move.

## From a table entry to a vehicle

| Step | Type | Where |
| --- | --- | --- |
| What the real vehicle does | `VehicleDefinition` | `Vehicles/Definitions`, values in `Mounts/Mcv/Vehicles` |
| Where its parts are in the game's models | `VehicleShape` and the other shapes | `Vehicles/Models` and the folders of the parts |
| Finished models with bones | `SourceModelBuilder` (partial), started by the loaders in `VehicleModelLoaders.cs` | `Vehicles/Models` |
| The prefab | `VehicleBuilder` | `Vehicles/Building` |

A definition is a record without behavior. It has one record for each kind of part: `GunDefinition`, `TurretDefinition`, `MountDefinition`, `BikeDefinition`, `JetDefinition`, `RowingDefinition`, `Seat`. The shape has the matching positions: `TurretShape`, `MountShape`, `BikeShape` and so on. In `MountShape` and `MountDefinition`, a mount is what a gun stands on, not the s&box mount.

`VehicleDefinition.CreateEntity` makes the entity. Its build step runs `VehicleBuilder.Build`, which adds everything in a fixed order: the body, the seats with the turret and the guns, paint and health, the Sandbox game's vehicle, what moves it, display, camera, sounds and lights. Later steps use what earlier ones left in the builder's fields.

## The Sandbox game's vehicle

The Sandbox game's `FourWheelVehicle` does the driving. The mount has no reference to that game, so `SandboxComponent` adds its components by name and sets their properties by path, such as `Engine.MaxSpeed`. In a game without them, `VehicleBuilder.CanBuild` is false and the vehicle is only a prop.

Camera, sounds and lights are copied from that game's own buggy and then changed. Tracked vehicles and boats keep the component, but its wheels have no effect (`DisableWheels`).

## Units and axes

- Positions are in inches from the ground in the middle between the wheels: x ahead, y to the left, z up.
- Yaw is in degrees to the left of ahead, pitch in degrees above level.
- Definitions have the units of their sources: miles per hour, horsepower, feet, and meters per second for shells. The builder converts them with `Units`.
- Impulses are in newton-seconds, masses in kilograms, blast radii in inches.

## Finding the moving parts of a model

The game's vehicles have no bones for wheels or guns. But a wheel touches nothing else, so its triangles are islands of their own. `MeshIslands` finds the islands with a union-find over the positions of the vertices. Each island then gets a bone by where it is:

- A `VehicleShape.Disc` is the space that a wheel turns in. An island wholly inside of it belongs to the wheel.
- Most other parts are boxes in the shape, such as `MountShape.ElevatingParts`. An island belongs to a box that it lies wholly in.
- What stretches between two parts, such as a canvas cover or a strut, is blended between two bones.
- A cupola on a turret's roof turns with its gun. `RoofGunShape` tells its parts from the turret's by how far they are from the middle of the hatch (`RingRadius`, `PartRadius`) and how high. To check it, turn the gun to a side and look for what stays behind.

The body, the turret, each gun, the tracks and other moving parts become models of their own. `VehicleShape.Whole` has all of them in one model, for the picture in the spawn menu.

A gun that the game's model has raised (`ModelPitch`) is brought down level about its trunnion, the pin that it tilts on. If the gun faces to a side (`ModelYaw`), the model is turned to face ahead.

The engine takes a model to be no bigger than the space between its bones. `AddBones` therefore adds a bone at each corner of the box around every large part, or the part would vanish while it is still in view.

## Turrets and guns

`VehicleTurret` aims, `VehicleGun` fires. A gun out in the open on a mount uses the same two components as a turret.

1. The gunner's machine finds the point at the middle of the screen and sends it to the host 25 times a second. It sends the triggers when they change.
2. The host turns the turret toward that point in every fixed update, no faster than `TraverseSpeed` and `ElevationSpeed`, and syncs `Yaw` and `Pitch`.
3. Every machine draws the synced angles, smoothed.
4. The host fires along the barrel, not at the crosshair, and shows the shot on every machine with `ShowShot`.

With no player in the gunner's seat, the driver aims a turret (`FallbackGunner`).

**Aiming.** The barrel is beside the turret's axis (`trunnion.y`) and above the trunnion (`BoreHeight`). `AimAt` makes up for both:

```text
yaw   = atan2( y, x ) - asin( trunnion.y / distance )
pitch = atan2( height, reach ) - asin( BoreHeight / distance from the trunnion )
```

`reach` and `height` say how far the target is ahead of the trunnion and above it.

`FrontSectorYaw` and `RearSectorYaw` are sectors in which the gun has to stay above something, such as fuel drums. `GetMinPitch` has the gun rise early enough to be up when the turret gets there.

**Kinds of guns.** `VehicleGun.Fire` chooses by the values: `FlameReach` over 0 is a flamethrower whose rounds are gallons, `MissileAcceleration` over 0 a guided missile, `BlastRadius` over 0 a shell (or a bomb without a `ShellSpeed`), and anything else a bullet that hits at once.

**Guided missiles.** `GuidedMissile` flies to a point half a second ahead of it on the line from the gunner's eyes to their target. It turns with at most 250 m/s². A body that moves faster than 30 m/s within 3 m of that line is led instead. The missile explodes within 10 m of its target.

**Belts.** Machine guns with a moving belt are the game's guns on tripods. `FiringClip` reads how the rounds and the barrel move from the gun's own "fire" animation, and `VehicleGunBelt` plays that on the vehicle.

**Shared by all guns.** `GunFire` has the spread (even over the area of the cone), the fire rate (what a tick overshoots is carried over) and the refill (a box gives 38.5% of the capacity). `GunFire.ShowTracer` draws a tracer. It has to face the way that it flies, because the game's tracers start 90 inches ahead of the muzzle.

## Guns on tripods

`MountedGun` is a chair with a gun: the M2, the DShK, the minigun, the Mk 19 and two recoilless rifles. The defaults for its heat are those of the game's server settings, `vietnam_mountedgun_*`. Heat runs from 0 to 1. A machine gun gains 0.013 with each round, so it overheats after 77.

## Settings for players

`VehicleGunSettings` shows a gun's values in the inspector and in the Sandbox game's menu. That menu merges all components of one type, and groups the rows of all types by `[Group]`. So there are three classes with the same properties, one for each of a vehicle's first three guns. Further guns share the third.

## Adding things

- **A vehicle:** see [Adding a vehicle](Vehicles.md#adding-a-vehicle).
- **A gun on it:** a `MountShape` in the shape and a `MountDefinition` at the same place in the definition's `Mounts`.
- **Another kind of moving part.** `SpadeShape` and `VehicleSpade` are a small example to follow. It takes:
  1. A shape with `Bones` and `FindBoneIndex`, and a property for it in `VehicleShape`. Set that to null in `VehicleShape.Whole`.
  2. A method that builds its model, a loader in `VehicleModelLoaders.cs`, and a line in `AddPartModels` in `Vehicles.cs`.
  3. A line in `RemoveMovingParts` in `VehicleModel.cs`, or the body keeps the part as well.
  4. A component, and a method in `VehicleBuilder` that adds it, called from `Build`. If the order in which it is posed matters, call it from `VehiclePoseSystem`.

## Known limits

- A turret's collision is a round shape that doesn't turn with it.
- Boxes and discs are for one model of the game. If an update of the game changes the model, they have to be measured again.
