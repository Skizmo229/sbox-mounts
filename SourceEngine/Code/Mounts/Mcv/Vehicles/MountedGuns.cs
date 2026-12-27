namespace Source1.Mcv;

/// <summary>
/// The game's own guns on tripods, as prefabs to place and in the maps. Their numbers are those that the game's server sets for ordinary
/// play. Only its zombie and training configs change them.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>One kind of gun on a tripod. The defaults are those of the .50 caliber machine gun.</summary>
	/// <param name="Name">Name of its prefab, and the end of its class name in a map.</param>
	/// <param name="ModelName">Name of its model's file.</param>
	/// <param name="SoundName">Name that its sound scripts go by.</param>
	sealed record MountedGunKind( string Name, string Title, string ModelName, string SoundName )
	{
		public int Capacity { get; init; } = 300;
		/// <summary>Rounds per second.</summary>
		public float FireRate { get; init; } = 8;
		public float Damage { get; init; } = 55;
		/// <summary>How far a shot can stray for each unit that it goes.</summary>
		public float Spread { get; init; } = 0.0025f;
		/// <summary>Heat that each round adds, where 1 is overheated.</summary>
		public float HeatPerShot { get; init; } = 0.013f;

		/// <summary>Seconds that its barrels take to get up to speed. Zero for a gun whose barrels don't turn.</summary>
		public float SpinUpTime { get; init; }
		public float SpinDownTime { get; init; }
		/// <summary>The bone that turns its barrels.</summary>
		public string SpinBone { get; init; }
		/// <summary>Degrees of its aiming pose for each degree up. Over 1 for a model whose barrel rises less than its pose says.</summary>
		public float UpPoseScale { get; init; } = 1;

		/// <summary>In inches. Zero for a gun that fires bullets.</summary>
		public float BlastRadius { get; init; }
		/// <summary>In inches per second.</summary>
		public float RoundSpeed { get; init; }
		/// <summary>In inches per second squared.</summary>
		public float RoundGravity { get; init; }
		public string RoundModel { get; init; }
		/// <summary>The effect behind a round.</summary>
		public string RoundTrail { get; init; }
		/// <summary>Which of the game's explosions a round makes.</summary>
		public string ExplosionType { get; init; }

		public string MuzzleFlash { get; init; } = "vietnam_turrets_muzzleflash_dshk";
		public string Casings { get; init; }
		/// <summary>Whether each round is loaded by hand, which is heard after a shot.</summary>
		public bool IsHandLoaded { get; init; }

		/// <summary>In degrees. Up is negative.</summary>
		public Vector2 PitchRange { get; init; } = new( -45, 45 );
		/// <summary>How far behind the gun its gunner stands, in inches.</summary>
		public float GunnerDistance { get; init; } = 36;
	}

	static IEnumerable<MountedGunKind> GetMountedGunKinds()
	{
		const string casingsPrefix = "vietnam_weaponeffect_shelleject_side_mg_";
		yield return new( "m2browning", "M2 Browning", "w_m2browning", "M2Browning" ) { Casings = casingsPrefix + "m2b" };
		yield return new( "dshk", "DShK-M", "w_dshk", "DSHK" ) { Casings = casingsPrefix + "dshk" };
		yield return new( "m134", "M134 Minigun", "w_m134minigun", "M134" )
		{
			Capacity = 500, FireRate = 20, Spread = 0.08f,
			SpinUpTime = 0.7f, SpinDownTime = 0.9f,
			Casings = casingsPrefix + "m60",
			SpinBone = "Barrel_rotate",
			// The barrel only rises 26.6 degrees at the top of the pose, so it aims no higher.
			PitchRange = new( -26.6f, 45 ), UpPoseScale = 45 / 26.6f
		};
		yield return new( "mk19", "Mk 19 Grenade Launcher", "w_mk19", "MK19" )
		{
			Capacity = 34, FireRate = 2, Damage = 250, Spread = 0, HeatPerShot = 0.1f,
			BlastRadius = 384, RoundSpeed = 2500, RoundGravity = McvMount.RoundGravity,
			RoundModel = ShellModelFolder + "gren.mdl", RoundTrail = "vietnam_weaponeffect_ubgrenade", ExplosionType = "underbarrelgrenade",
			MuzzleFlash = "vietnam_turrets_muzzleflash_mk19"
		};
		foreach ( var (name, title, model, sounds, round) in new[]
		{
			("spg9", "SPG-9 Recoilless Gun", "w_spg9", "SPG9", "spg9_missile.mdl"),
			("m40rr", "M40 Recoilless Rifle", "w_m40rr", "M40RR", "m40rr_shell.mdl")
		} )
			yield return new( name, title, model, sounds )
			{
				Capacity = 30, FireRate = 0.3f, Damage = 250, Spread = 0, HeatPerShot = 0,
				BlastRadius = 384, RoundSpeed = 2500,
				RoundModel = ShellModelFolder + round, RoundTrail = "rpg_missile_trail", ExplosionType = "rpgrocket",
				MuzzleFlash = "vietnam_turrets_muzzleflash_recoilless",
				IsHandLoaded = true,
				PitchRange = new( -15.08f, 12.92f )
			};
	}

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> MountedGuns() => !Gameplay.Vehicles ? []
		// The titles start alike so that these guns stand together in the menu's Entities tab.
		: GetMountedGunKinds().Select( CreateMountedGunEntity )
			.Select( entity => entity with { Title = $"Emplaced Weapon: {entity.Title}" } );

	/// <summary>
	/// Path of a gun's model in its idle pose, for the spawn menu's picture and the outline shown while placing the gun. The rest pose of
	/// the game's model has the tripod upside down with the gun hanging under it. Only its animations set it up, and a picture never plays
	/// those.
	/// </summary>
	static string GetStandingModelPath( MountedGunKind kind ) => $"models/weapons/{kind.ModelName}_standing";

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

	/// <summary>Adds the model at <see cref="GetStandingModelPath"/> of each gun, before the entities that show it.</summary>
	partial void AddVehicleModels( MountContext context )
	{
		foreach ( var kind in GetMountedGunKinds().Where( kind => GetContentPath( $"models/weapons/{kind.ModelName}.mdl" ) is not null ) )
			AddDeveloperModel( context, GetStandingModelPath( kind ), new StandingGunLoader( $"models/weapons/{kind.ModelName}.mdl" ) );
	}

	static EntityDefinition CreateMountedGunEntity( MountedGunKind kind ) =>
		new( McvMount.Ident, EntityKind.Building, kind.Name, kind.Title, GetStandingModelPath( kind ), "idle" )
		{
			ModelPath = $"models/weapons/{kind.ModelName}.mdl",
			Build = p =>
			{
				BuildMountedGun( p, kind );
				ThumbnailView.Vehicle.AddTo( p.Root );
			}
		};

	static void BuildMountedGun( EntityPrefab p, MountedGunKind kind )
	{
		p.Root.NetworkMode = NetworkMode.Object;
		p.Root.Tags.Add( "removable" );
		p.AddModel( p.Root );
		p.Renderer.CreateAttachments = true;
		p.Renderer.CreateBoneObjects = kind.SpinBone is not null;
		p.Model.Collider = p.Root.AddComponent<ModelCollider>();
		// The use key finds the gun anywhere in this box, not only on its thin legs and barrel.
		var useArea = p.Root.AddComponent<BoxCollider>();
		useArea.IsTrigger = true;
		useArea.Center = Vector3.Up * 25;
		useArea.Scale = new Vector3( 30, 30, 50 );
		var gun = p.Root.AddComponent<MountedGun>();
		gun.MountName = McvMount.Ident;
		gun.Renderer = p.Renderer;
		gun.Title = kind.Title;
		gun.SoundName = kind.SoundName;
		CopyStats( gun, kind );
		gun.SeatPosition = new GameObject( p.Root, true, "Operator" ) { LocalPosition = Vector3.Backward * kind.GunnerDistance };
		gun.SitPose = BaseChair.AnimatorSitPose.Standing;
		// Gunners put their own weapon away, and step back from the gun when they leave it.
		gun.AllowWeapons = false;
		gun.ExitPoints =
		[
			.. new[] { 0f, 50f, -50f }.Select( yaw => new GameObject( p.Root, true, "Exit" )
			{
				LocalPosition = Vector3.Backward * kind.GunnerDistance + Rotation.FromYaw( yaw ) * Vector3.Backward * 20
			} )
		];
		gun.TooltipTitle = $"Use {kind.Title}";
		gun.PitchRange = kind.PitchRange;
		gun.YawRange = new Vector2( -90, 90 );
	}

	static void CopyStats( MountedGun gun, MountedGunKind kind )
	{
		gun.Capacity = kind.Capacity;
		gun.FireRate = kind.FireRate;
		gun.Damage = kind.Damage;
		gun.Spread = kind.Spread;
		gun.HeatPerShot = kind.HeatPerShot;
		gun.SpinUpTime = kind.SpinUpTime;
		gun.SpinDownTime = kind.SpinDownTime;
		gun.SpinBone = kind.SpinBone;
		gun.UpPoseScale = kind.UpPoseScale;
		gun.BlastRadius = kind.BlastRadius;
		gun.RoundSpeed = kind.RoundSpeed;
		gun.RoundGravity = kind.RoundGravity;
		gun.RoundModel = kind.RoundModel;
		gun.RoundTrail = kind.RoundTrail;
		gun.ExplosionType = kind.ExplosionType;
		gun.MuzzleFlash = kind.MuzzleFlash;
		gun.Casings = kind.Casings;
		gun.IsHandLoaded = kind.IsHandLoaded;
	}

	/// <summary>Puts a gun where a map has a prop_mountedgun_ entity, with the settings that the map gives it.</summary>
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
		// Players can't remove the map's guns.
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
