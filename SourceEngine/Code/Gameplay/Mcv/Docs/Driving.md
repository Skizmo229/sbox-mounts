# How vehicles move

Everything in `Gameplay/Mcv/Vehicles` that makes a vehicle drive, float, roll and carry people. Which vehicles there are, and how to add one, is in [Vehicles.md](Vehicles.md).

## The Sandbox game's vehicle underneath

Military Conflict: Vietnam only has vehicles as scenery, so nothing here comes from the game's own driving. Every vehicle except trailers, towed guns and the S-125 launcher has the Sandbox game's `FourWheelVehicle` on it, boats and bicycles too. That component reads the driver's keys, shifts gears, and poses the driver's hands and feet. Cars and trucks also drive on its four wheels. The same game's `VehicleCamera`, `VehicleLights` and `VehicleSounds` do the rest.

It's a class of another game that this mount can't reference. `SandboxVehicle` reads its properties by name, and returns the default value when the component or the property isn't there. `DriverControls` reads all of the driver's controls at once.

## Which component does what

| Component | On | Job |
| --- | --- | --- |
| `VehicleDrivetrain` | wheeled vehicles | Air drag, locked axles, low range |
| `VehicleTandemAxles` | vehicles with two rear axles | Poses the four rear wheels. The physics have one axle halfway between them |
| `VehicleTracks` | tracked vehicles | Suspension, belts and steering. The four wheels carry next to nothing |
| `VehicleHull` | boats, amphibious vehicles | Buoyancy, planing, jets or oars |
| `VehicleWake`, `VehicleOars`, `VehicleLongTailMotor`, `VehicleHose` | boats, and the wake also on amphibious vehicles | What can be seen and heard of those |
| `VehicleBike` | the bicycle, the moped and the motor scooter | Balance, lean, falling over, pedals |
| `VehicleCyclo` | the cyclo | Poses the rider's half, which swings behind the platform. Limits the steering |
| `VehicleTrailer` | trailers, towed guns | Hitching, wheels, spread legs, drawbar. No Sandbox vehicle |
| `VehicleCrew`, `VehicleSeat` | everything with seats | Getting in, changing seats, seating soldiers |
| `VehicleHealth` | all | Crashes, the explosion, the wreck |
| `VehicleEngineSound`, `VehicleExhaust` | vehicles with an engine | Sound, smoke, backfires |
| `VehicleSpade`, `VehicleLift` | the M107, the forklift | The recoil spade, the forks |

Each of these gets its numbers from `VehicleDefinition` when `VehicleBuilder` makes the prefab. The classes that end in `Shape` (`HullShape`, `TrackShape`, `BikeShape` and so on) say where a part is in the game's model, which bones it gets, and which triangles belong to it.

## Host and other machines

The host simulates all forces in fixed updates. It syncs little, such as the speeds of belts, a boat's engine speed and thrust, the rower's stroke, the height of the forks, whether the spade is down or a bike has fallen over, and which vehicle tows a trailer. Every machine works out the rest for itself: wheel heights by its own traces, sounds, smoke, spray and all bones.

`VehiclePoseSystem` poses what depends on order, once per frame. Everything else, such as a turret, poses itself.

1. Bikes, before the Sandbox game poses the rider, who reaches for the grips and pedals.
2. Soldiers in their seats, and tandem axles.
3. Trailers and cyclos.
4. Tracks, at the end of the frame, because they write to the drawn model directly.

## Units

Positions are in inches in the vehicle's space, with x ahead and y to the left. The origin is on the ground between the wheels. `VehicleHull` works in meters, kilograms, seconds and newtons, and converts when it applies the result. `VehicleTracks` and `VehicleTrailer` work in inches, kilograms and seconds. Names say so where a value is in something else (`TopSpeedMph`, `PowerWatts`). The conversions are in `Units`.

## Boats

`HullPanel.Cut` cuts the bottom into four panels for each cross section. In every tick, `VehicleHull` adds up for each panel:

- **Buoyancy**: the weight of the displaced water. A partly wetted panel counts by the mean depth of its wetted part.
- **Pressure**: ½ρA times a coefficient, times the speed, times the part of the speed that is along the panel's normal (ρ is the density of water, A the panel's area). It pushes along that normal. It is highest where the water first meets the bottom and falls to nothing at the stern. This lifts a planing hull.
- **Skin friction** along the panel.
- **Sideslip drag**, 0.4 m above the center of mass, which banks the boat into a turn. Without a keel it fades out 3.5 m behind the center of mass.

A boat also has to climb its own bow wave. The wave is steepest at a Froude number (speed / √(length × gravity)) of 0.47, where it is about 1.4 times as long as the boat. Beyond that a planing hull gets on top of the water. A displacement hull (`IsPlaningHull = false`) only gets a real wave near that speed.

Jets push with their mass flow times the speed that the water gains. The jet's speed follows from the power P, the mass flow ṁ and the boat's speed v: √(2P/ṁ + 0.7v²), where 0.7 is how much of the incoming water's energy the pump recovers. A long-tail's propeller and swimming tracks use the same formula. A governor takes the power away within 5% above the top speed.

A rower keeps up a constant power, so the force falls as the boat gets faster. All of it comes in the first half of each stroke.

The draft, which decides how high a boat is placed, is found by a binary search. If a model is bigger than the real vehicle, `ModelScale` makes the water lighter by the cube of that, so the model floats as deep for its size.

## Tracks

`FindContacts` sweeps cylinders as wide as the belt: one down under every road wheel, one between each pair of wheels, and three at each end. Contacts under road wheels are springs. All others are rigid.

`ApplySuspension` handles the springs first, with half of critical damping. `SolveImpulses` then goes over four kinds of constraints twelve times: brakes, steering gear, the turning of the body, and rigid contacts with friction. It works on a `SolverBody`, a copy of the body's velocity, and only the final impulses go to the physics.

The inside belt slows down by as much as the outside one speeds up. The driver never asks for more than 0.42 g sideways. With only a steering key held, the vehicle turns about its standing inside belt.

A parked vehicle is held where it was by `HoldParked`, as the solver alone would let it creep downhill. The Sandbox game then puts it to sleep.

Every link of a belt has a bone. All links look alike, so each one only moves up to where the next one was and starts over.

## Bikes

The Sandbox game's vehicle stands on two points for each wheel of the bike, a little to either side. While somebody is aboard, the physics body is held upright and only the drawn bike leans, by atan(speed × yaw rate / gravity). That is why the riders' mass is never put higher than the bike's own center of mass: an upright body with a high one would roll over in a turn. `CorneringLimit` keeps the front wheel within what 0.45 g allows at the current speed.

The cyclo has the same limit at 0.25 g. It stands on three wheels, isn't held upright, and tips over at about 0.4 g.

`BikeRider` fits the player to a bike. The Sandbox game seats them as in a car, and the game's bikes are bigger than real ones. So it searches for the least lean at which both hands reach the bars, turns the shoulders with the bars, and points the toes down where a leg is too short. Each frame it runs after the Sandbox game has posed the driver. On a cyclo, the hands also slide along the bar to the side that the rider has swung to.

## Trailers

Without a swinging drawbar, a trailer hangs on a ball joint. With one, `ApplyDrawbarForces` keeps trailer and vehicle at the drawbar's length, and the drawbar steers the front wheels. The engine never sees a parked trailer as still, because its springs push it in every tick, so `UpdateSleep` puts it to sleep.

A player hitches a trailer by using its tow eye, or from the driver's seat with the key in `mcv_hitch_key` (H). `VehicleTrailer.FindAt` finds the tow eye that someone looks at, even if the vehicle in front of it covers it. Every tow eye has a trigger around it, because the use key only finds colliders, and a gun's legs have none. `VehicleCrew.TowingHint` is what the driver reads about it: how far to back up, or what the key does now.

## Wheels and bullet marks

The engine makes the objects of a model's bones and puts them back in every frame, unless a component has taken them over (`VehiclePoseSystem.TakeOverBones`). The Sandbox game's vehicle does that for its four wheels, and `VehicleTrailer` for its own.

The engine also hangs a bullet mark on the nearest bone of what was hit, which on a vehicle is mostly a wheel. `VehicleBulletMarks` moves each mark to the body, or to the turret if it is on that. Otherwise, marks would bounce with the springs.

## What a definition turns on

Most vehicles need no code here. The components follow from what the definition's `Shape` has: `Tracks`, `Hull`, `Oars`, `LongTailMotor`, `Bike`, `Cyclo`, `Trailer`, `Spade` or `Lift`. The definition itself also needs `Bike` for a bike, `Oars` for a rowed boat, and `Jets` for a motor boat.

- **A tracked vehicle** needs the centers and radii of its wheels. If its belts are part of the body's model, it also needs the number of triangles in a pin and a plate, which is how links are recognized.
- **A boat** needs its cross sections from stern to bow, its nozzles and its intake.
- **A new kind of moving part**: see [Adding things](VehicleGuns.md#adding-things).

## Known limits

- Vehicles can only be driven in the Sandbox game. Other games get them as props.
- Belts have no collision of their own. They only touch what the sweeps find, and the vehicle's underside rises at both ends so that the belts meet a wall first.
- Hitching only works within 90 inches, and a vehicle tows one trailer. Boats, bikes and the cyclo tow none, and only the tractor takes the semi-trailer.
