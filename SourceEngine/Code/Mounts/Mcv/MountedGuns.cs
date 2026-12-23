using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// The game's guns on mountings. The numbers are the ones its server sets for ordinary play; only its zombie and training
/// configs change them.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	internal override bool HasTwoFramePoses => true;

	sealed record GunKind( string Name, string Title, string Model, string Sounds )
	{
		public int Capacity { get; init; } = 300;
		public float FireRate { get; init; } = 8;
		public float Damage { get; init; } = 55;
		public float Spread { get; init; } = 0.0025f;
		public float Heat { get; init; } = 0.013f;
		public float WindUp { get; init; }
		public float WindDown { get; init; }
		public string SpinBone { get; init; }
		public float UpPose { get; init; } = 1;
		public float Blast { get; init; }
		public float Speed { get; init; }
		public float Fall { get; init; }
		public string Round { get; init; }
		public string Trail { get; init; }
		public string Family { get; init; }
		public string Flash { get; init; } = "vietnam_turrets_muzzleflash_dshk";
		public string Casings { get; init; }
		public bool Loads { get; init; }
		/// <summary>How far down and up it aims, as angles, where down counts up.</summary>
		public Vector2 Pitch { get; init; } = new( -45, 45 );
		/// <summary>Where its gunner stands.</summary>
		public float Behind { get; init; } = 36;
	}

	static IEnumerable<GunKind> Guns()
	{
		const string casings = "vietnam_weaponeffect_shelleject_side_mg_";
		yield return new( "m2browning", "M2 Browning", "w_m2browning", "M2Browning" ) { Casings = casings + "m2b" };
		yield return new( "dshk", "DShK-M", "w_dshk", "DSHK" ) { Casings = casings + "dshk" };
		yield return new( "m134", "M134 Minigun", "w_m134minigun", "M134" )
		{
			Capacity = 500, FireRate = 20, Spread = 0.08f, WindUp = 0.7f, WindDown = 0.9f, Casings = casings + "m60", SpinBone = "Barrel_rotate",
			// Its barrel only rises 26.6 degrees at the top of the pose, so it aims no higher.
			Pitch = new( -26.6f, 45 ), UpPose = 45 / 26.6f
		};
		yield return new( "mk19", "Mk 19 Grenade Launcher", "w_mk19", "MK19" )
		{
			Capacity = 34, FireRate = 2, Damage = 250, Spread = 0, Heat = 0.1f, Blast = 384, Speed = 2500, Fall = Source1.Mcv.Rounds.Gravity,
			Round = Rounds + "gren.mdl", Trail = "vietnam_weaponeffect_ubgrenade", Family = "underbarrelgrenade", Flash = "vietnam_turrets_muzzleflash_mk19"
		};
		foreach ( var (name, title, model, sounds, round) in new[] { ("spg9", "SPG-9 Recoilless Gun", "w_spg9", "SPG9", "spg9_missile.mdl"),
			("m40rr", "M40 Recoilless Rifle", "w_m40rr", "M40RR", "m40rr_shell.mdl") } )
			yield return new( name, title, model, sounds )
			{
				Capacity = 30, FireRate = 0.3f, Damage = 250, Spread = 0, Heat = 0, Blast = 384, Speed = 2500,
				Round = Rounds + round, Trail = "rpg_missile_trail", Family = "rpgrocket", Flash = "vietnam_turrets_muzzleflash_recoilless",
				Loads = true, Pitch = new( -15.08f, 12.92f )
			};
	}

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> MountedGuns() => Guns().Select( MountedGunDefinition );

	/// <summary>
	/// The gun as it stands, for the spawn menu's picture and the outline shown while placing it. Its model's rest pose has
	/// the tripod upside down with the gun hanging under it, and only the gun's animations set it up, which a picture never plays.
	/// </summary>
	static string StandingModel( GunKind kind ) => $"models/weapons/{kind.Model}_standing";

	/// <summary>The gun in the first frame of its idle animation: on its tripod, barrel level, as the game's own icon draws it.</summary>
	sealed class StandingGunLoader( string model ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load()
		{
			var source = Host.ReadSourceModel( model, animated: true );
			var idle = source.Animations?.Clips.FirstOrDefault( clip => clip.Name.Equals( "idle", System.StringComparison.OrdinalIgnoreCase ) && !clip.Delta );
			if ( idle?.ReadFrames().Frames is not [var pose, ..] ) return source.Build( Path );
			var (mdl, vtx, physics) = source.Source;
			return new SourceModelBuilder( Host, model ).BuildModel( mdl, vtx, physics, Path, pose );
		}
	}

	/// <summary>Registers <see cref="StandingModel"/> of each gun, before the entities that show it.</summary>
	void MountStandingGuns( MountContext context )
	{
		foreach ( var kind in Guns().Where( kind => GetContentPath( $"models/weapons/{kind.Model}.mdl" ) is not null ) )
			context.Add( ResourceType.Model, StandingModel( kind ), new StandingGunLoader( $"models/weapons/{kind.Model}.mdl" ) { Flags = ResourceFlags.DeveloperOnly } );
	}

	static EntityDefinition MountedGunDefinition( GunKind kind )
	{
		const string mount = "mcv";
		return new( mount, EntityKind.Building, kind.Name, kind.Title, StandingModel( kind ), "idle" )
		{
			ModelPath = $"models/weapons/{kind.Model}.mdl",
			Build = p =>
			{
				p.Root.NetworkMode = NetworkMode.Object;
				p.Root.Tags.Add( "removable" );
				p.AddModel( p.Root );
				p.Renderer.CreateAttachments = true;
				p.Renderer.CreateBoneObjects = kind.SpinBone is not null;
				p.Model.Collider = p.Root.AddComponent<ModelCollider>();
				// The use key finds it anywhere about the gun, not only on its thin legs and barrel.
				var reach = p.Root.AddComponent<BoxCollider>();
				reach.IsTrigger = true;
				reach.Center = Vector3.Up * 25;
				reach.Scale = new Vector3( 30, 30, 50 );
				var gun = p.Root.AddComponent<MountedGun>();
				gun.MountName = mount;
				gun.Renderer = p.Renderer;
				gun.Title = kind.Title;
				gun.Gun = kind.Sounds;
				(gun.Capacity, gun.FireRate, gun.Damage, gun.Spread, gun.HeatPerShot) = (kind.Capacity, kind.FireRate, kind.Damage, kind.Spread, kind.Heat);
				(gun.WindUp, gun.WindDown, gun.SpinBone, gun.UpPose) = (kind.WindUp, kind.WindDown, kind.SpinBone, kind.UpPose);
				(gun.BlastRadius, gun.RoundSpeed, gun.RoundFall, gun.RoundModel, gun.RoundTrail, gun.BlastFamily) =
					(kind.Blast, kind.Speed, kind.Fall, kind.Round, kind.Trail, kind.Family);
				(gun.MuzzleFlash, gun.Casings, gun.Loads) = (kind.Flash, kind.Casings, kind.Loads);
				gun.SeatPosition = new GameObject( p.Root, true, "Operator" ) { LocalPosition = Vector3.Backward * kind.Behind };
				gun.SitPose = BaseChair.AnimatorSitPose.Standing;
				// Weapons are put away to man it, and its gunner steps back from it.
				gun.AllowWeapons = false;
				gun.ExitPoints = [.. new[] { 0f, 50f, -50f }.Select( yaw => new GameObject( p.Root, true, "Exit" )
					{ LocalPosition = Vector3.Backward * kind.Behind + Rotation.FromYaw( yaw ) * Vector3.Backward * 20 } )];
				gun.TooltipTitle = $"Use {kind.Title}";
				gun.PitchRange = kind.Pitch;
				gun.YawRange = new Vector2( -90, 90 );
			}
		};
	}

	internal override Component CreateMapPoint( MapEntity entity, GameObject world, BspFile bsp, string contentRoot )
	{
		const string prefix = "prop_mountedgun_";
		var className = entity.Get( "classname" );
		if ( className == "func_fish_pool" ) return StockPool( entity, world );
		if ( className?.StartsWith( prefix, System.StringComparison.OrdinalIgnoreCase ) != true || bsp.IsSkyboxPosition( entity.Vector( "origin" ) ) )
			return null;
		// The game calls the M40 what the others call by the gun alone.
		var prefab = GameObject.GetPrefab( $"mount://{Ident}/entities/items/{className[prefix.Length..].ToLowerInvariant()}.prefab" );
		if ( !prefab.IsValid() ) return null;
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
		return gun;
	}
}
