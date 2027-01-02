namespace Source1.Mcv;

/// <summary>What the guns of a vehicle do.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>
	/// A gun. With a blast radius it fires shells, with a flame reach burning fuel, and otherwise bullets. The component is
	/// <see cref="VehicleGun"/>.
	/// </summary>
	/// <param name="Title">Name that players see.</param>
	/// <param name="FireSound">The game's sound of a shot.</param>
	/// <param name="MuzzleFlash">The game's particles at the muzzle.</param>
	public sealed record GunDefinition( string Title, string FireSound, string MuzzleFlash )
	{
		/// <summary>A second sound for a gun so big that the game has no shot for it.</summary>
		public string BoomSound { get; init; }
		/// <summary>The game's sound for as long as the gun fires.</summary>
		public string LoopSound { get; init; }
		/// <summary>The game's sound when the gun stops firing.</summary>
		public string StopSound { get; init; }
		/// <summary>The game's sound when the next load is in.</summary>
		public string LoadSound { get; init; }
		/// <summary>The game's particles of a tracer.</summary>
		public string Tracer { get; init; } = GunFire.TracerEffect;
		/// <summary>The game's particles of the empty cases.</summary>
		public string Casings { get; init; }

		/// <summary>Rounds that the vehicle has room for. A round of a flamethrower is a gallon of fuel.</summary>
		public required int Capacity { get; init; }
		/// <summary>Rounds that go into the gun at a time.</summary>
		public int RoundsPerLoad { get; init; } = 1;
		/// <summary>Seconds.</summary>
		public required float ReloadTime { get; init; }
		/// <summary>Rounds per second.</summary>
		public float FireRate { get; init; } = 10;
		/// <summary>Damage of a round.</summary>
		public required float Damage { get; init; }
		/// <summary>Tangent of the half angle that shots stray by.</summary>
		public float Spread { get; init; }
		/// <summary>Push of a shot on the vehicle, in newton-seconds.</summary>
		public float RecoilImpulse { get; init; }
		/// <summary>Reach of the flame in inches. 0 for any other gun.</summary>
		public float FlameReach { get; init; }

		// For shells, rockets, bombs and missiles.

		/// <summary>Inches. 0 for a gun that doesn't fire shells.</summary>
		public float BlastRadius { get; init; }
		/// <summary>Meters per second. For a missile it is the top speed, and 0 for a bomb.</summary>
		public float ShellSpeed { get; init; }
		/// <summary>Whether shells drop on their way.</summary>
		public bool ShellsFall { get; init; } = true;
		/// <summary>Damage to a vehicle that a shell hits, on top of the blast.</summary>
		public float PiercingDamage { get; init; }
		/// <summary>Path of a shell's model in the game.</summary>
		public string ShellModel { get; init; }
		/// <summary>The game's particles that a shell leaves behind it.</summary>
		public string ShellTrail { get; init; }
		/// <summary>Which of the game's explosions a shell makes.</summary>
		public string ExplosionType { get; init; }
		/// <summary>Whether shells have a tracer.</summary>
		public bool ShellsGlow { get; init; }
		/// <summary>For guided missiles: gain of speed while they burn, in meters per second squared. 0 for other guns.</summary>
		public float MissileAcceleration { get; init; }
		/// <summary>Seconds that a missile burns.</summary>
		public float BurnTime { get; init; }
	}

	/// <summary>
	/// What a turret does. <see cref="TurretShape"/> says where its parts are. Angles are in degrees above level and to the left of ahead,
	/// speeds in degrees per second.
	/// </summary>
	public sealed record TurretDefinition
	{
		public required float TraverseSpeed { get; init; }
		public required float ElevationSpeed { get; init; }
		/// <summary>Lowest and highest pitch of the gun.</summary>
		public required Vector2 PitchRange { get; init; }
		/// <summary>Furthest to the right and to the left. Most turrets go all the way around.</summary>
		public Vector2 YawRange { get; init; } = new( -180, 180 );
		/// <summary>Beyond this far from ahead, the gun has to stay above <see cref="RearMinPitch"/>.</summary>
		public float RearSectorYaw { get; init; } = 180;
		public float RearMinPitch { get; init; } = -90;
		/// <summary>Nearer to ahead than this, the gun has to stay above <see cref="FrontMinPitch"/>.</summary>
		public float FrontSectorYaw { get; init; }
		public float FrontMinPitch { get; init; } = -90;
		/// <summary>How far the barrel slides back, in inches.</summary>
		public float RecoilLength { get; init; } = 14;
		/// <summary>Seconds until the barrel is forward again.</summary>
		public float RecoilReturnTime { get; init; } = 0.9f;
		/// <summary>Yaw of the loading tray while nobody loads, if the shape has one.</summary>
		public float TrayStowedYaw { get; init; }

		/// <summary>Where the gunner sits. Inside, they see through a periscope in the roof that turns with the turret.</summary>
		public required Seat Gunner { get; init; }
		/// <summary>Position of the gunsight next to the gun.</summary>
		public required Vector3 Sight { get; init; }
		/// <summary>Magnification of the gunsight.</summary>
		public required float Zoom { get; init; }
		/// <summary>Whether the gunsight is in the open, such as a ring sight, so that the turret can still be seen through it.</summary>
		public bool IsOpenSight { get; init; }
		public required GunDefinition MainGun { get; init; }
		/// <summary>The machine gun beside the main gun.</summary>
		public GunDefinition CoaxialGun { get; init; }

		/// <summary>Where the gunner of the machine gun on the roof stands.</summary>
		public Seat RoofGunner { get; init; }
		public GunDefinition RoofGun { get; init; }
		public Vector2 RoofGunPitchRange { get; init; } = new( -5, 60 );
		public Vector2 RoofGunYawRange { get; init; } = new( -180, 180 );
		/// <summary>
		/// How far behind the grips the roof gunner stands, in inches. Only for a gun that doesn't turn about the hatch that they stand in.
		/// </summary>
		public float RoofGunnerArmLength { get; init; }
		/// <summary>The floor that such a gunner can stand on.</summary>
		public BBox RoofGunnerFloor { get; init; }

		/// <summary>Others in the turret, who turn with it. Their seats come after those of the gunners.</summary>
		public Seat[] Crew { get; init; } = [];
	}

	/// <summary>
	/// What a gun out in the open does. <see cref="MountShape"/> says where its parts are. What isn't explained here is as for a
	/// <see cref="TurretDefinition"/>.
	/// </summary>
	public sealed record MountDefinition
	{
		/// <summary>Its heading in the facts about the vehicle, for one with several guns.</summary>
		public string Name { get; init; } = "Gun";
		public float TraverseSpeed { get; init; } = 90;
		public float ElevationSpeed { get; init; } = 60;
		public required Vector2 PitchRange { get; init; }
		public Vector2 YawRange { get; init; } = new( -180, 180 );
		public float FrontSectorYaw { get; init; }
		public float FrontMinPitch { get; init; } = -90;
		public float RearSectorYaw { get; init; } = 180;
		public float RearMinPitch { get; init; } = -90;
		public float RecoilLength { get; init; }
		public float RecoilReturnTime { get; init; } = 0.9f;

		/// <summary>Where the gunner stands or sits.</summary>
		public required Seat Gunner { get; init; }
		/// <summary>Whether the gunner stays where they are instead of going around with the gun.</summary>
		public bool IsGunnerFixed { get; init; }
		/// <summary>Whether the gunner has their hands on the gun.</summary>
		public bool IsHeldByGunner { get; init; } = true;
		/// <summary>How far behind the grips the gunner stands, in inches. 0 for a gunner who only turns with the gun.</summary>
		public float ArmLength { get; init; }
		/// <summary>The floor that such a gunner can stand on.</summary>
		public BBox GunnerFloor { get; init; }
		/// <summary>Position of the gunsight, for a gun that has one.</summary>
		public Vector3? Sight { get; init; }
		public float Zoom { get; init; } = 1;
		public required GunDefinition MainGun { get; init; }
		/// <summary>A second gun beside it.</summary>
		public GunDefinition CoaxialGun { get; init; }
	}
}
