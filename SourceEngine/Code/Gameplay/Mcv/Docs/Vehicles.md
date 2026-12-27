# Vehicles and aircraft

What every vehicle, trailer, boat, gun on a tripod and aircraft is made of, and how to add one. [Driving.md](Driving.md) is about how they move, and [VehicleGuns.md](VehicleGuns.md) about how they are built and fire.

In the game, vehicles are props. The mount puts drivable ones together from the game's model files and from the published figures of the real vehicles. The Sandbox game's own vehicle does the driving. A game without it gets the vehicle as a parked prop.

## Where things are

| File | What's in it |
| --- | --- |
| `Mounts/Mcv/Vehicles/Vehicles.cs` | The lists by spawn menu heading, and the registration. Its remarks explain the layout of a definition |
| `Mounts/Mcv/Vehicles/<kind>/*.cs` | The definitions, one file per family, such as `Tanks/M60.cs` with its three versions |
| `Mounts/Mcv/Vehicles/Vehicles.Helpers.cs` | What definitions are written with: model pieces, wrecks, boxes, wheels, seats |
| `Mounts/Mcv/Vehicles/SharedGuns.cs`, `TripodGun.cs` | Guns that several vehicles have, and the game's tripod guns put on vehicles |
| `Mounts/Mcv/Vehicles/MountedGuns.cs` | The game's guns on tripods, as prefabs and in maps |
| `Mounts/Mcv/Aircraft/*.cs` | Aircraft shapes, their weapons, and guns with a gunner's seat |
| `Gameplay/Mcv/Aircraft/*.cs` | Building the models of aircraft, and firing their fixed weapons |

## The main types

- `VehicleDefinition` is one vehicle: names, engine, speeds, seats, and what its guns do. It holds one `VehicleShape`.
- `VehicleShape` is the model: which files of the game it is made of (`Piece`), where wheels, tracks, hull, turret and guns are, mass, health and wreck.
- `AircraftShape` is the model of an aircraft: an `Airframe` (a `VehicleShape`), `SpinningParts` (rotors, propellers and wheels, each with a bone) and `BreakawayParts`.
- `TripodGun` is one of the game's tripod guns without its tripod. `PlaceAt` puts it on a vehicle, and `PlacedGun` says where its muzzle, grips and ejector are then.
- `MountedGunKind` is one kind of gun on a tripod.

The definitions are static properties of the mount class `MilitaryConflictVietnam`, so a version of a vehicle is written as `M60Tank with { … }`.

## From a definition to the spawn menu

1. `AddVehicles` goes through the lists. A vehicle is left out if the game lacks one of its model files.
2. Its models are registered: the body, each part that moves by itself, and `…_whole.mdl` with everything on, for the picture and for games that can't drive it. They are built when something first loads them.
3. Its prefab is registered as `entities/items/<Name>.prefab`. The title in the Entities tab starts with the kind, such as "Tank: T-55".
4. `AddVehiclePages` fills the pages under Your Spawnlists from the same lists.

This happens before the running game is known, so vehicles are listed everywhere. Whether they can be driven is decided when the prefab is built.

## Units and axes

- Positions are in inches from the ground in the middle between the wheels, with x ahead, y to the left and z up. A `Seat` or `Box` uses the same space.
- `Yaw` and `Offset` turn and move the game's files into that space.
- Speeds are in miles per hour, power in horsepower, turning circles and drafts in feet, masses in kilograms, drag areas in square meters, shell speeds in meters per second. The comment on a property says so where its name doesn't.
- Angles are in degrees to the left of ahead, and up is positive. Only `MountedGunKind.PitchRange` has up as negative, as in the game.

## Where the numbers come from

Each definition's remarks say it. "Sources" are published figures, "Estimates" have no source, "Differs" is what isn't as in the real vehicle on purpose, and "Model" is about the game's model. Positions are from the game's models. Drag, center of mass and brakes of the empty vehicle are always estimates.

Some values follow from others:

- `DriveWheelRadius` of a tracked vehicle is that of its sprocket: teeth x link length / (2 x pi). Nine links of 10.21 in give the M107 14.62 in. For wheels it is the real tire's radius, because the models' tires are often bigger.
- `DrivetrainEfficiency` covers what fan, gears and axles take of the engine's published power.
- `AxleRatio` includes gears that aren't in `Gears`, such as `6.706f * 0.7f` for the T-55's final drive and its step-up gears.
- Guns with a name in the game, such as the M2 Browning and the M60, have the game's damage and rate of fire. The M2 also has its spread. The game has no cannons, so `Cannon` borrows the recoilless rifle's sounds and shell.

## Adding a vehicle

1. Copy the definition that is most like it into the folder of its kind. `Datsun510` in `Cars/Cars.cs` is the simplest one.
2. Give it its own `Name` and `Path`, also for the paths of its tracks, turret and guns.
3. List the model files in `Pieces`. `ModelPieces` does it for files that share the start of their name. Shots go through pieces with `IsSolid: false`.
4. Set `Yaw` and `Offset`, so that the vehicle faces along x and stands on the ground. Measure all other positions after that, for example in Blender with an importer for Source models. Then set the wheels, the steering wheel and the seats. `Seat.On` takes the point that somebody sits on and the height of the floor.
5. For parts that move, give a box around them. What lies wholly in the box moves.
6. Keep the groups in the order that the remarks of `Vehicles.cs` give, and write down the sources.
7. Add the property to a heading in `Vehicles.cs`, and the name to `Mods.md`, with a higher `ModSupport.Version`.

A trailer or towed gun starts with `Unpowered with` instead of `new()` and has a `Trailer` in its shape. A gun on a tripod is one more `MountedGunKind` in `GetMountedGunKinds`; maps place it by the class name `prop_mountedgun_<Name>`.

## Aircraft

The mount only makes models, weapons and sounds. An addon makes them fly, and finds all of it by the paths in `Mods.md`, so those names can't change.

- `BuildAircraft` gives each spinning part a bone. Nothing solid is kept where a spinning part is.
- `BuildAircraftPart` cuts the model at the boxes of `BreakawayParts`, one after another. What is left in the end is the part `body`. Triangles across the edge of a box are cut in two. The last aircraft that was read is kept, because its parts are loaded one after another.
- A part's mass is an estimate until the addon sets it: 65% of the aircraft for `body`, and for any other part the cube of its size compared to the whole, at least 0.4%.
- `AircraftArmament` fires fixed weapons for whoever sits in the seat named `SeatName`. The shooter's machine sends which buttons are down, and the host fires and counts the rounds. Every 15 seconds that the aircraft stands still, each gun gets 38.5% of its rounds back. Bombs stay on below 600 inches.

To add an aircraft, write an `AircraftShape` with `Airframe = BareAirframe with { … }`, and add it to the list in `AddAircraft`.

## Known limits

- The Sandbox game's vehicle has two axles. A truck with two rear axles rests on a hidden one in the middle between them.
- Crews of closed vehicles look through a `Periscope`, because the models have no interior.
- Armaments and aircraft guns are registered without checking that their models are there.
