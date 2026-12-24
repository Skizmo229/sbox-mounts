using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// The game's own guns on tripods and other mountings, as prefabs to place and in the maps. Their numbers are the ones that the game's
/// server sets for ordinary play. Only its zombie and training configs change them.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	internal override bool HasTwoFramePoses => true;

	/// <summary>One kind of mounted gun. The defaults are those of the .50 caliber machine gun.</summary>
	/// <param name="Name">The name of its prefab, which is also how its class in a map ends.</param>
	/// <param name="Title">What players see as its name.</param>
	/// <param name="Model">The name of its model's file.</param>
	/// <param name="Sounds">The name that its sound scripts go by.</param>
	sealed record GunKind( string Name, string Title, string Model, string Sounds )
	{
		public int Capacity { get; init; } = 300;
		/// <summary>Rounds a second.</summary>
		public float FireRate { get; init; } = 8;
		public float Damage { get; init; } = 55;
		/// <summary>How far a shot can stray for each unit that it goes.</summary>
		public float Spread { get; init; } = 0.0025f;
		/// <summary>The heat that each round adds, where 1 is overheated.</summary>
		public float Heat { get; init; } = 0.013f;

		/// <summary>How many seconds its barrels take to get up to speed, and to stop. Zero for a gun whose barrels don't turn.</summary>
		public float WindUp { get; init; }
		public float WindDown { get; init; }
		/// <summary>The bone that turns its barrels.</summary>
		public string SpinBone { get; init; }
		/// <summary>
		/// How far its aiming pose goes for each degree up. This is over 1 for a model whose barrel rises less than its pose says.
		/// </summary>
		public float UpPose { get; init; } = 1;

		/// <summary>The radius of the blast of its rounds, in inches. Zero for a gun that fires bullets.</summary>
		public float Blast { get; init; }
		/// <summary>How fast its rounds fly, in inches per second, and how fast they fall, in inches per second squared.</summary>
		public float Speed { get; init; }
		public float Fall { get; init; }
		/// <summary>The model of a round, the effect behind it, and the game's kind of blast that it makes.</summary>
		public string Round { get; init; }
		public string Trail { get; init; }
		public string Family { get; init; }

		public string Flash { get; init; } = "vietnam_turrets_muzzleflash_dshk";
		public string Casings { get; init; }
		/// <summary>Whether each round is loaded by hand, which is heard after a shot.</summary>
		public bool Loads { get; init; }

		/// <summary>How far it aims up and down, in degrees. Up is negative.</summary>
		public Vector2 Pitch { get; init; } = new( -45, 45 );
		/// <summary>How far behind the gun its gunner stands, in inches.</summary>
		public float Behind { get; init; } = 36;
	}

	/// <summary>All of the kinds of mounted guns that the game has.</summary>
	static IEnumerable<GunKind> Guns()
	{
		const string casings = "vietnam_weaponeffect_shelleject_side_mg_";
		yield return new( "m2browning", "M2 Browning", "w_m2browning", "M2Browning" ) { Casings = casings + "m2b" };
		yield return new( "dshk", "DShK-M", "w_dshk", "DSHK" ) { Casings = casings + "dshk" };
		yield return new( "m134", "M134 Minigun", "w_m134minigun", "M134" )
		{
			Capacity = 500, FireRate = 20, Spread = 0.08f,
			WindUp = 0.7f, WindDown = 0.9f,
			Casings = casings + "m60",
			SpinBone = "Barrel_rotate",
			// Its barrel only rises 26.6 degrees at the top of the pose, so it aims no higher.
			Pitch = new( -26.6f, 45 ), UpPose = 45 / 26.6f
		};
		yield return new( "mk19", "Mk 19 Grenade Launcher", "w_mk19", "MK19" )
		{
			Capacity = 34, FireRate = 2, Damage = 250, Spread = 0, Heat = 0.1f,
			Blast = 384, Speed = 2500, Fall = Source1.Mcv.Rounds.Gravity,
			Round = Rounds + "gren.mdl", Trail = "vietnam_weaponeffect_ubgrenade", Family = "underbarrelgrenade",
			Flash = "vietnam_turrets_muzzleflash_mk19"
		};
		foreach ( var (name, title, model, sounds, round) in new[]
		{
			("spg9", "SPG-9 Recoilless Gun", "w_spg9", "SPG9", "spg9_missile.mdl"),
			("m40rr", "M40 Recoilless Rifle", "w_m40rr", "M40RR", "m40rr_shell.mdl")
		} )
			yield return new( name, title, model, sounds )
			{
				Capacity = 30, FireRate = 0.3f, Damage = 250, Spread = 0, Heat = 0,
				Blast = 384, Speed = 2500,
				Round = Rounds + round, Trail = "rpg_missile_trail", Family = "rpgrocket",
				Flash = "vietnam_turrets_muzzleflash_recoilless",
				Loads = true,
				Pitch = new( -15.08f, 12.92f )
			};
	}

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> MountedGuns() => !Gameplay.Vehicles ? []
		// The titles start like this so that these guns stand together in the menu's Entities tab.
		: Guns().Select( MountedGunDefinition ).Select( entity => entity with { Title = $"Emplaced Weapon: {entity.Title}" } );

	/// <summary>
	/// Where the model of a gun as it stands is in the mount, for the spawn menu's picture and the outline shown while placing the gun. The
	/// rest pose of the gun's own model has the tripod upside down with the gun hanging under it. Only the gun's animations set it up, and
	/// a picture never plays those.
	/// </summary>
	static string StandingModel( GunKind kind ) => $"models/weapons/{kind.Model}_standing";

	/// <summary>
	/// Loads a gun in the first frame of its idle animation: on its tripod with its barrel level, as the game's own icon draws it.
	/// </summary>
	sealed class StandingGunLoader( string model ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load()
		{
			var source = Host.ReadSourceModel( model, animated: true );
			var idle = source.Animations?.Clips.FirstOrDefault( clip =>
				clip.Name.Equals( "idle", System.StringComparison.OrdinalIgnoreCase ) && !clip.Delta );
			if ( idle?.ReadFrames().Frames is not [var pose, ..] ) return source.Build( Path );
			var (mdl, vtx, physics) = source.Source;
			return new SourceModelBuilder( Host, model ).BuildModel( mdl, vtx, physics, Path, pose );
		}
	}

	/// <summary>Registers <see cref="StandingModel"/> of each gun, before the entities that show it.</summary>
	partial void AddVehicleModels( MountContext context )
	{
		foreach ( var kind in Guns().Where( kind => GetContentPath( $"models/weapons/{kind.Model}.mdl" ) is not null ) )
			AddDeveloperModel( context, StandingModel( kind ), new StandingGunLoader( $"models/weapons/{kind.Model}.mdl" ) );
	}

	/// <summary>The prefab of one kind of gun.</summary>
	static EntityDefinition MountedGunDefinition( GunKind kind )
	{
		const string mount = "mcv";
		return new( mount, EntityKind.Building, kind.Name, kind.Title, StandingModel( kind ), "idle" )
		{
			ModelPath = $"models/weapons/{kind.Model}.mdl",
			Build = p =>
			{
				BuildMountedGun( p, mount, kind );
				MenuPicture.Vehicle.Set( p.Root );
			}
		};
	}

	static void BuildMountedGun( EntityPrefab p, string mount, GunKind kind )
	{
		p.Root.NetworkMode = NetworkMode.Object;
		p.Root.Tags.Add( "removable" );
		p.AddModel( p.Root );
		p.Renderer.CreateAttachments = true;
		p.Renderer.CreateBoneObjects = kind.SpinBone is not null;
		p.Model.Collider = p.Root.AddComponent<ModelCollider>();
		// The use key finds the gun anywhere about it, not only on its thin legs and barrel.
		var reach = p.Root.AddComponent<BoxCollider>();
		reach.IsTrigger = true;
		reach.Center = Vector3.Up * 25;
		reach.Scale = new Vector3( 30, 30, 50 );
		var gun = p.Root.AddComponent<MountedGun>();
		gun.MountName = mount;
		gun.Renderer = p.Renderer;
		gun.Title = kind.Title;
		gun.Gun = kind.Sounds;
		(gun.Capacity, gun.FireRate, gun.Damage, gun.Spread, gun.HeatPerShot) =
			(kind.Capacity, kind.FireRate, kind.Damage, kind.Spread, kind.Heat);
		(gun.WindUp, gun.WindDown, gun.SpinBone, gun.UpPose) = (kind.WindUp, kind.WindDown, kind.SpinBone, kind.UpPose);
		(gun.BlastRadius, gun.RoundSpeed, gun.RoundFall, gun.RoundModel, gun.RoundTrail, gun.BlastFamily) =
			(kind.Blast, kind.Speed, kind.Fall, kind.Round, kind.Trail, kind.Family);
		(gun.MuzzleFlash, gun.Casings, gun.Loads) = (kind.Flash, kind.Casings, kind.Loads);
		gun.SeatPosition = new GameObject( p.Root, true, "Operator" ) { LocalPosition = Vector3.Backward * kind.Behind };
		gun.SitPose = BaseChair.AnimatorSitPose.Standing;
		// Whoever mans the gun puts their weapon away, and steps back from the gun when they leave it.
		gun.AllowWeapons = false;
		gun.ExitPoints =
		[
			.. new[] { 0f, 50f, -50f }.Select( yaw => new GameObject( p.Root, true, "Exit" )
			{
				LocalPosition = Vector3.Backward * kind.Behind + Rotation.FromYaw( yaw ) * Vector3.Backward * 20
			} )
		];
		gun.TooltipTitle = $"Use {kind.Title}";
		gun.PitchRange = kind.Pitch;
		gun.YawRange = new Vector2( -90, 90 );
	}

	/// <summary>Puts a gun where a map has one, with the settings that the map gives it.</summary>
	partial void PlaceMountedGun( MapEntity entity, GameObject world, BspFile bsp, ref Component placed )
	{
		const string prefix = "prop_mountedgun_";
		var className = entity.Get( "classname" );
		if ( className?.StartsWith( prefix, System.StringComparison.OrdinalIgnoreCase ) != true
			|| bsp.IsSkyboxPosition( entity.Vector( "origin" ) ) )
			return;
		// The rest of the class name is the name of the gun's prefab, such as m2browning or m40rr.
		var prefab = GameObject.GetPrefab( $"mount://{Ident}/entities/items/{className[prefix.Length..].ToLowerInvariant()}.prefab" );
		if ( !prefab.IsValid() ) return;
		var obj = prefab.Clone( new CloneConfig { Parent = world, StartEnabled = false } );
		obj.Name = entity.Get( "targetname", className );
		obj.LocalTransform = new( entity.Vector( "origin" ), Rotation.From( entity.Angles ) );
		// The map's guns aren't a player's to remove.
		obj.Tags.Remove( "removable" );
		var gun = obj.GetComponent<MountedGun>( true );
		gun.RespawnTime = entity.Number( "RespawnTime", 30 );
		gun.ExplodeDamage = entity.Number( "ExplodeDamage", gun.ExplodeDamage );
		gun.ExplodeRadius = entity.Number( "ExplodeRadius", gun.ExplodeRadius );
		obj.NetworkMode = NetworkMode.Object;
		obj.Enabled = true;
		placed = gun;
	}
}
