using System;

namespace Source1.Mcv;

/// <summary>The guns of a vehicle: what they do, and how they are added with whoever points them.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>A gun of a vehicle. One with a blast fires shells, and the others bullets, or burning fuel.</summary>
	/// <param name="Title">Name that players see.</param>
	/// <param name="FireSound">Sound of the game for a shot.</param>
	/// <param name="Flash">Particles of the game for the flash at the muzzle.</param>
	public sealed record Gun( string Title, string FireSound, string Flash )
	{
		/// <summary>Sound that is heard along with a shot, for a gun so big that the game has no sound of its own for it.</summary>
		public string Boom { get; init; }
		/// <summary>How far a flamethrower reaches, in inches. A round of it is a gallon of fuel. 0 for any other gun.</summary>
		public float FlameReach { get; init; }
		/// <summary>Sound that is heard for as long as the gun fires.</summary>
		public string LoopSound { get; init; }
		/// <summary>Sound that is heard when the gun stops firing.</summary>
		public string StopSound { get; init; }
		/// <summary>Sound that is heard when the next load is in.</summary>
		public string LoadSound { get; init; }
		/// <summary>Particles of the game for the empty cases that the gun throws out.</summary>
		public string Casings { get; init; }
		/// <summary>How many rounds the vehicle has room for.</summary>
		public required int Capacity { get; init; }
		/// <summary>How many rounds go into the gun at a time.</summary>
		public int Load { get; init; } = 1;
		/// <summary>How long loading takes, in seconds.</summary>
		public required float LoadTime { get; init; }
		/// <summary>Rounds per second, while there are any in the gun.</summary>
		public float FireRate { get; init; } = 10;
		/// <summary>Damage of a round.</summary>
		public required float Damage { get; init; }
		/// <summary>How far a shot can stray for each unit that it goes.</summary>
		public float Spread { get; init; }
		/// <summary>How hard a shot pushes the vehicle back, in newton-seconds.</summary>
		public float Kick { get; init; }
		/// <summary>How far the blast of a shell reaches, in inches. 0 for a gun that doesn't fire shells.</summary>
		public float BlastRadius { get; init; }
		/// <summary>Speed of a shell in meters per second.</summary>
		public float ShellSpeed { get; init; }
		/// <summary>Whether shells drop on their way.</summary>
		public bool ShellsFall { get; init; } = true;
		/// <summary>Damage of a shell to the vehicle that it hits, on top of its blast.</summary>
		public float Piercing { get; init; }
		/// <summary>Path of a shell's model in the game.</summary>
		public string ShellModel { get; init; }
		/// <summary>Which of the game's explosions a shell makes.</summary>
		public string BlastFamily { get; init; }
		/// <summary>Whether shells glow, so that they can be seen on their way.</summary>
		public bool ShellsGlow { get; init; }
		/// <summary>
		/// For missiles that are steered: how much faster they get while they burn, in meters per second each second. 0 for other guns.
		/// </summary>
		public float Thrust { get; init; }
		/// <summary>How long a missile burns, in seconds.</summary>
		public float BurnTime { get; init; }
		/// <summary>Particles of the game that a missile leaves behind it.</summary>
		public string ShellTrail { get; init; }
	}

	/// <summary>What a turret does. <see cref="TurretShape"/> says how it goes together.</summary>
	public sealed record TurretDrive
	{
		/// <summary>How fast the turret turns, in degrees per second.</summary>
		public required float TurnSpeed { get; init; }
		/// <summary>How fast the gun goes up and down, in degrees per second.</summary>
		public required float TiltSpeed { get; init; }
		/// <summary>The lowest and the highest that the gun points, in degrees above level.</summary>
		public required Vector2 Pitch { get; init; }
		/// <summary>
		/// The furthest that the turret turns to the right and to the left, in degrees to the left of ahead. Most go all the way around.
		/// </summary>
		public Vector2 Yaw { get; init; } = new( -180, 180 );
		/// <summary>
		/// Further from ahead than this, in degrees, the gun has to point at least <see cref="RearPitch"/> up, over what is behind the
		/// turret.
		/// </summary>
		public float RearYaw { get; init; } = 180;
		/// <summary>The lowest that the gun points to the rear, in degrees above level.</summary>
		public float RearPitch { get; init; } = -90;
		/// <summary>
		/// Nearer to ahead than this, in degrees, the gun has to point at least <see cref="FrontPitch"/> up, over what is in front of it.
		/// </summary>
		public float FrontYaw { get; init; }
		/// <summary>The lowest that the gun points to the front, in degrees above level.</summary>
		public float FrontPitch { get; init; } = -90;
		/// <summary>How far the barrel slides back with a shot, in inches.</summary>
		public float Recoil { get; init; } = 14;
		/// <summary>How long the barrel takes to come forward again, in seconds.</summary>
		public float ReturnTime { get; init; } = 0.9f;
		/// <summary>Degrees to the left that a loading tray is swung out of the way, if the shape has one.</summary>
		public float TrayAside { get; init; }
		/// <summary>Where the gunner sits. Inside, they see through a periscope in the roof that turns with the turret.</summary>
		public required Seat Gunner { get; init; }
		/// <summary>Place of the gunsight next to the gun.</summary>
		public required Vector3 Sight { get; init; }
		/// <summary>How many times nearer things look through the gunsight.</summary>
		public required float Zoom { get; init; }
		/// <summary>
		/// Whether the gunsight is out in the open, such as rings on the gun, so that the turret can still be seen through it.
		/// </summary>
		public bool IsOpenSight { get; init; }
		/// <summary>The main gun.</summary>
		public required Gun Main { get; init; }
		/// <summary>The machine gun next to the main gun.</summary>
		public Gun Beside { get; init; }
		/// <summary>Where the gunner of the machine gun on the roof stands.</summary>
		public Seat TopGunner { get; init; }
		/// <summary>The machine gun on the roof.</summary>
		public Gun Top { get; init; }
		/// <summary>The lowest and the highest that the machine gun on the roof points, in degrees above level.</summary>
		public Vector2 TopPitch { get; init; } = new( -5, 60 );
		/// <summary>The furthest that it turns to the right and to the left, in degrees to the left of ahead.</summary>
		public Vector2 TopYaw { get; init; } = new( -180, 180 );
		/// <summary>
		/// How far behind its grips its gunner stands, in inches. Only for a gun that doesn't turn about the hatch that its gunner stands
		/// in.
		/// </summary>
		public float TopArmLength { get; init; }
		/// <summary>Where there is floor for its gunner to stand on.</summary>
		public BBox TopFloor { get; init; }
		/// <summary>The others who are in the turret and turn with it. Their seats come after those of the gunners.</summary>
		public Seat[] Crew { get; init; } = [];
	}

	/// <summary>What a gun out in the open does. <see cref="MountShape"/> says how it goes together.</summary>
	public sealed record MountDrive
	{
		/// <summary>What the facts about the vehicle call the gun, for a vehicle with more than one.</summary>
		public string Name { get; init; } = "Gun";
		/// <summary>How fast the gun turns by hand, in degrees per second.</summary>
		public float TurnSpeed { get; init; } = 90;
		/// <summary>How fast the gun goes up and down by hand, in degrees per second.</summary>
		public float TiltSpeed { get; init; } = 60;
		/// <summary>The lowest and the highest that the gun points, in degrees above level.</summary>
		public required Vector2 Pitch { get; init; }
		/// <summary>The furthest that the gun turns to the right and to the left, in degrees to the left of ahead.</summary>
		public Vector2 Yaw { get; init; } = new( -180, 180 );
		/// <summary>How far a barrel that slides back does so, in inches.</summary>
		public float Recoil { get; init; }
		/// <summary>How long that barrel takes to come forward again, in seconds.</summary>
		public float ReturnTime { get; init; } = 0.9f;
		/// <summary>
		/// Nearer to ahead than this, in degrees, the gun has to point at least <see cref="FrontPitch"/> up, over what is in front of it.
		/// </summary>
		public float FrontYaw { get; init; }
		/// <summary>The lowest that the gun points to the front, in degrees above level.</summary>
		public float FrontPitch { get; init; } = -90;
		/// <summary>
		/// Further from ahead than this, in degrees, the gun has to point at least <see cref="RearPitch"/> up, over what is behind it.
		/// </summary>
		public float RearYaw { get; init; } = 180;
		/// <summary>The lowest that the gun points to the rear, in degrees above level.</summary>
		public float RearPitch { get; init; } = -90;
		/// <summary>Where the gunner stands or sits.</summary>
		public required Seat Gunner { get; init; }
		/// <summary>Whether the gunner sits still behind the gun instead of going around with it.</summary>
		public bool IsSeated { get; init; }
		/// <summary>Whether the gunner holds the gun. Otherwise they work it from where they are.</summary>
		public bool HasHands { get; init; } = true;
		/// <summary>How far behind the grips the gunner stands, in inches. Only for a gunner who doesn't just turn with the gun.</summary>
		public float ArmLength { get; init; }
		/// <summary>Where there is floor for that gunner to stand on.</summary>
		public BBox Floor { get; init; }
		/// <summary>Place of the gunsight, for a gun that has one.</summary>
		public Vector3? Sight { get; init; }
		/// <summary>How many times nearer things look through the gunsight.</summary>
		public float Zoom { get; init; } = 1;
		/// <summary>The gun itself.</summary>
		public required Gun Main { get; init; }
		/// <summary>A second gun next to it.</summary>
		public Gun Beside { get; init; }
	}

	/// <summary>How far ahead the lines of a turret's many barrels cross, in inches.</summary>
	const float Crossing = 6000;

	/// <summary>
	/// Adds the turret with its guns, and the seats of whoever is in it. On every player's machine, it turns as the host says.
	/// </summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="mount">Name of the mount.</param>
	/// <param name="driver">Whoever points the turret while no player is its gunner, or null.</param>
	/// <param name="vehicle">Box around the vehicle.</param>
	/// <returns>The seats of the gunners, and then those of the others.</returns>
	VehicleSeat[] AddTurret( GameObject root, string mount, VehicleSeat driver, BBox vehicle )
	{
		var shape = Shape.Turret;
		var moving = AddMovingModel( root, "turret", shape.Bones, ModelPath( mount, shape.Path ) );
		var bones = moving.Bones;

		var turret = root.AddComponent<VehicleTurret>();
		var gunnerHolder = moving.AddPoint( TurretShape.Turn, "gunner_seat", Vector3.Zero );
		turret.Gunner = AddGunner( root, "gunner_seat", Turret.Gunner, vehicle, turret, gunnerHolder );
		turret.StandIn = driver;
		(turret.Turn, turret.Tilt, turret.Barrel) = (bones[TurretShape.Turn], bones[TurretShape.Gun], bones[TurretShape.Barrel]);
		(turret.TurnSpeed, turret.TiltSpeed) = (Turret.TurnSpeed, Turret.TiltSpeed);
		(turret.PitchRange, turret.YawRange) = (Turret.Pitch, Turret.Yaw);
		(turret.RearYaw, turret.RearPitch) = (Turret.RearYaw, Turret.RearPitch);
		(turret.FrontYaw, turret.FrontPitch) = (Turret.FrontYaw, Turret.FrontPitch);
		(turret.Recoil, turret.ReturnTime, turret.Above) = (Turret.Recoil, Turret.ReturnTime, shape.Muzzle.z - shape.Trunnion.z);
		if ( shape.Tray is not null ) (turret.Tray, turret.TrayAside) = (bones[TurretShape.LoadingTray], Turret.TrayAside);
		turret.Sight = moving.AddPoint( TurretShape.Gun, "sight", Turret.Sight );
		turret.Zoom = Turret.Zoom;
		if ( !Turret.IsOpenSight ) turret.Hull = moving.Renderer;
		turret.OutsideDistance = 380;
		AddMainGun( root, mount, turret, moving );
		foreach ( var plate in shape.Plates ) AddTarget( root, plate, turret.Turn, shape.Ring );
		if ( Turret.Beside is { } beside )
			AddGun( root, mount, turret, beside, moving.AddPoint( TurretShape.Gun, "muzzle_beside", shape.BesideMuzzle ), "attack2" );

		var seats = new List<VehicleSeat> { turret.Gunner };
		if ( shape.Top is not null && Turret.Top is not null ) seats.Add( AddTopGun( root, mount, moving, vehicle ) );
		for ( var i = 0; i < Turret.Crew.Length; i++ )
		{
			var name = $"crew_seat_{i + 1}";
			var holder = moving.AddPoint( TurretShape.Turn, name, Vector3.Zero );
			seats.Add( AddSeat( root, name, "Ride", Turret.Crew[i], vehicle, on: holder ) );
		}
		return [.. seats];
	}

	/// <summary>Adds the main gun of a turret, with all its barrels.</summary>
	void AddMainGun( GameObject root, string mount, VehicleTurret turret, MovingModel moving )
	{
		var shape = Shape.Turret;
		var muzzle = moving.AddPoint( TurretShape.Barrel, "muzzle", shape.Muzzle );
		var main = AddGun( root, mount, turret, Turret.Main, muzzle, "attack1" );
		if ( shape.OtherMuzzle is { } other )
		{
			turret.OtherBarrel = moving.Bones[TurretShape.OtherBarrel];
			main.OtherMuzzle = moving.AddPoint( TurretShape.OtherBarrel, "other_muzzle", other );
		}
		main.Barrels = [.. shape.Muzzles.Select( ( end, i ) => moving.AddPoint( TurretShape.Gun, $"muzzle_{i + 1}", end ) )];
		// The lines of many barrels cross a little way off. Otherwise, shots of those far out to the sides would pass what is between them.
		foreach ( var barrel in main.Barrels )
			barrel.LocalRotation = Rotation.LookAt( shape.Muzzle + Vector3.Forward * Crossing - (barrel.LocalPosition + shape.Trunnion) );
	}

	/// <summary>Adds the machine gun on a turret's roof, which its gunner pushes around by hand.</summary>
	/// <returns>The gunner's seat.</returns>
	VehicleSeat AddTopGun( GameObject root, string mount, MovingModel moving, BBox vehicle )
	{
		var (shape, bones) = (Shape.Turret, moving.Bones);
		var top = root.AddComponent<VehicleTurret>();
		var gunnerHolder = moving.AddPoint( TurretShape.TopTurn, "top_gunner_seat", Vector3.Zero );
		top.Gunner = AddGunner( root, "top_gunner_seat", Turret.TopGunner, vehicle, top, gunnerHolder );
		(top.Turn, top.Tilt, top.Lid) = (bones[TurretShape.TopTurn], bones[TurretShape.TopGun], bones[TurretShape.Lid]);
		(top.TurnSpeed, top.TiltSpeed, top.PitchRange, top.YawRange) = (90, 60, Turret.TopPitch, Turret.TopYaw);
		top.Above = shape.Top.Muzzle.z - shape.Top.Trunnion.z;
		(top.ArmLength, top.Floor) = (Turret.TopArmLength, Turret.TopFloor.Translate( -shape.Ring ));
		AddHands( top, moving, TurretShape.TopGun, shape.Top.LeftHand, shape.Top.RightHand );
		var muzzle = moving.AddPoint( TurretShape.TopGun, "muzzle_top", shape.Top.Muzzle );
		var gun = AddGun( root, mount, top, Turret.Top, muzzle, "attack1" );
		gun.Ejector = moving.AddPoint( TurretShape.TopGun, "ejector_top", shape.Top.Ejector );
		gun.Ejector.LocalRotation = Rotation.FromYaw( -90 );
		gun.Belt = AddBelt( root, mount, moving, shape.Top.Added, 0, shape.Top.Trunnion );
		return top.Gunner;
	}

	/// <summary>Adds a gun out in the open, and the seat of whoever is at it. The driver can't point it from where they are.</summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="mount">Name of the mount.</param>
	/// <param name="index">Number of the gun, from 0.</param>
	/// <param name="vehicle">Box around the vehicle.</param>
	/// <returns>The gunner's seat.</returns>
	VehicleSeat AddMount( GameObject root, string mount, int index, BBox vehicle )
	{
		var (shape, drive, name) = (Shape.Mounts[index], Mounts[index], $"mount_{index + 1}");
		var moving = AddMovingModel( root, name, shape.Bones, ModelPath( mount, shape.Path ) );
		var turret = root.AddComponent<VehicleTurret>();
		var gunnerHolder = drive.IsSeated ? null : moving.AddPoint( MountShape.Turn, $"{name}_seat", Vector3.Zero );
		turret.Gunner = AddGunner( root, $"{name}_seat", drive.Gunner, vehicle, turret, gunnerHolder );
		(turret.Turn, turret.Tilt) = (moving.Bones[MountShape.Turn], moving.Bones[MountShape.Tilt]);
		(turret.TurnSpeed, turret.TiltSpeed) = (drive.TurnSpeed, drive.TiltSpeed);
		(turret.PitchRange, turret.YawRange) = (drive.Pitch, drive.Yaw);
		(turret.FrontYaw, turret.FrontPitch, turret.Above) = (drive.FrontYaw, drive.FrontPitch, shape.Muzzle.z - shape.Trunnion.z);
		(turret.RearYaw, turret.RearPitch, turret.RestYaw) = (drive.RearYaw, drive.RearPitch, shape.Facing);
		(turret.ArmLength, turret.Floor) = (drive.ArmLength, drive.Floor);
		if ( drive.HasHands ) AddHands( turret, moving, MountShape.Tilt, shape.LeftHand, shape.RightHand );
		if ( drive.Sight is { } sight )
		{
			turret.Sight = moving.AddPoint( MountShape.Tilt, "sight", sight );
			turret.Zoom = drive.Zoom;
			turret.Hull = moving.Renderer;
		}
		AddMountedGun( root, mount, turret, shape, drive, moving );
		if ( drive.Beside is { } beside )
			AddGun( root, mount, turret, beside, moving.AddPoint( MountShape.Tilt, "muzzle_beside", shape.BesideMuzzle ), "attack2" );
		foreach ( var shield in shape.Shields ) AddTarget( root, shield, moving.Bones[MountShape.Turn], shape.Axis );
		return turret.Gunner;
	}

	/// <summary>Adds what a gun out in the open fires with: its barrels, missiles, belts, and what slides on it.</summary>
	static void AddMountedGun(
		GameObject root, string mount, VehicleTurret turret, MountShape shape, MountDrive drive, MovingModel moving )
	{
		var slides = shape.Sliding.Length > 0;
		if ( slides )
			(turret.Barrel, turret.Recoil, turret.ReturnTime) = (moving.Bones[MountShape.Barrel], drive.Recoil, drive.ReturnTime);
		var muzzle = moving.AddPoint( slides ? MountShape.Barrel : MountShape.Tilt, "muzzle", shape.Muzzle );
		var main = AddGun( root, mount, turret, drive.Main, muzzle, "attack1" );
		if ( shape.OtherMuzzle is { } other ) main.OtherMuzzle = moving.AddPoint( MountShape.Tilt, "other_muzzle", other );
		if ( shape.Following.Length > 0 )
		{
			turret.Rod = moving.Bones[MountShape.Rod];
			turret.RodEnd = shape.SlidingEnd - shape.Trunnion;
			turret.RodRaised = shape.Raised;
		}
		if ( shape.Missiles is { } missiles )
		{
			main.Barrels = [.. missiles.Tips.Select( ( tip, i ) => moving.AddPoint( MountShape.Tilt, $"missile_{i + 1}", tip ) )];
			main.Missiles = [.. main.Barrels.Select( rail =>
			{
				var missile = rail.AddComponent<ModelRenderer>();
				missile.Model = Model.Load( ModelPath( mount, missiles.Path ) );
				return missile;
			} )];
		}
		main.Ejector = moving.AddPoint( MountShape.Tilt, "ejector", shape.Ejector );
		main.Ejector.LocalRotation = Rotation.FromYaw( -90 );
		main.Belt = AddBelt( root, mount, moving, shape.Added, 0, shape.Trunnion, shape.Facing, shape.Axis );
		main.OtherBelt = AddBelt( root, mount, moving, shape.Added, 1, shape.Trunnion, shape.Facing, shape.Axis );
	}

	/// <summary>Adds what moves the rounds of a gun's belt.</summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="mount">Name of the mount.</param>
	/// <param name="moving">The part of the vehicle that the gun is on.</param>
	/// <param name="guns">The guns on that part.</param>
	/// <param name="index">Number of the gun among those.</param>
	/// <param name="trunnion">Point that the gun goes up and down about.</param>
	/// <param name="facing">Degrees to the left of ahead that the gun points in the vehicle's model.</param>
	/// <param name="axis">Point that the gun turns about.</param>
	/// <returns>Null if there is no such gun, or if it has no belt that moves.</returns>
	static VehicleGunBelt AddBelt(
		GameObject root, string mount, MovingModel moving, VehicleShape.Piece[] guns, int index,
		Vector3 trunnion, float facing = 0, Vector3 axis = default )
	{
		if ( index >= guns.Length || guns[index].Belt is not { } bones ) return null;
		var place = guns[index].Ahead( facing, axis );
		var belt = root.AddComponent<VehicleGunBelt>();
		(belt.MountName, belt.Gun, belt.Bones) = (mount, guns[index].Path, [.. bones]);
		belt.Links = [.. bones.Select( ( _, link ) => moving.Bones[VehicleShape.BeltBone( index, link )] )];
		belt.Place = place.WithPosition( place.Position - trunnion );
		return belt;
	}

	/// <summary>Adds the points that a gunner's hands hold on to, turned as those of the game's own gunners are on its guns.</summary>
	static void AddHands( VehicleTurret turret, MovingModel moving, string bone, Vector3 left, Vector3 right )
	{
		turret.LeftHand = moving.AddPoint( bone, "hand_left", left );
		turret.LeftHand.LocalRotation = Rotation.FromYaw( 74 );
		turret.RightHand = moving.AddPoint( bone, "hand_right", right );
		turret.RightHand.LocalRotation = Rotation.FromYaw( 109 );
	}

	/// <summary>Adds what fires a gun.</summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="mount">Name of the mount.</param>
	/// <param name="turret">What points the gun, or null for one that is fixed.</param>
	/// <param name="gun">What the gun does.</param>
	/// <param name="muzzle">The end of its barrel.</param>
	/// <param name="action">The button that fires it.</param>
	static VehicleGun AddGun( GameObject root, string mount, VehicleTurret turret, Gun gun, GameObject muzzle, string action )
	{
		var part = root.AddComponent<VehicleGun>();
		(part.MountName, part.Turret, part.Muzzle, part.Action) = (mount, turret, muzzle, action);
		part.Boom = gun.Boom;
		(part.FlameReach, part.LoopSound, part.StopSound) = (gun.FlameReach, gun.LoopSound, gun.StopSound);
		(part.Title, part.FireSound, part.LoadSound) = (gun.Title, gun.FireSound, gun.LoadSound);
		(part.Flash, part.Casings) = (gun.Flash, gun.Casings);
		(part.Capacity, part.Load, part.LoadTime, part.FireRate) = (gun.Capacity, gun.Load, gun.LoadTime, gun.FireRate);
		(part.Damage, part.Spread, part.Kick) = (gun.Damage, gun.Spread, gun.Kick);
		(part.BlastRadius, part.Piercing) = (gun.BlastRadius, gun.Piercing);
		(part.ShellSpeed, part.ShellsFall) = (gun.ShellSpeed * VehicleGun.InchesPerMeter, gun.ShellsFall);
		(part.ShellModel, part.BlastFamily, part.ShellsGlow) = (gun.ShellModel, gun.BlastFamily, gun.ShellsGlow);
		(part.Thrust, part.BurnTime, part.ShellTrail) = (gun.Thrust * VehicleGun.InchesPerMeter, gun.BurnTime, gun.ShellTrail);
		turret?.Guns.Add( part );
		return part;
	}
}
