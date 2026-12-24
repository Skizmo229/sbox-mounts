using System;

namespace Source1.Mcv;

/// <summary>The parts of a Military Conflict: Vietnam weapon script the shared data has no place for.</summary>
public sealed class ScriptWeapon : SourceModelWeaponData
{
	/// <summary>Full hip-fire and aimed cones in degrees.</summary>
	public float Spread { get; set; }
	public float AimedSpread { get; set; }
	/// <summary>The same cones with the bipod down.</summary>
	public float BipodSpread { get; set; }
	public float BipodAimedSpread { get; set; }
	/// <summary>The cone's scale while moving, sneaking, crouched, moving crouched and off the ground.</summary>
	public float MoveSpread { get; set; } = 1;
	public float SneakSpread { get; set; } = 1;
	public float CrouchSpread { get; set; } = 1;
	public float CrouchMoveSpread { get; set; } = 1;
	public float JumpSpread { get; set; } = 1;

	/// <summary>How a trigger pull works. A gun starts in the first mode its script lists.</summary>
	public List<FireModes> Modes { get; set; } = [];
	/// <summary>Seconds between shots in the modes that don't use the gun's main rate.</summary>
	public Dictionary<FireModes, float> ModeDelays { get; set; } = [];
	public Dictionary<FireModes, float> ModeSpreads { get; set; } = [];

	/// <summary>The cone that a shot goes somewhere in while its holder stands still, with the sights this far up and the gun on its bipod or not.</summary>
	internal float Cone( FireModes mode, float aim, bool isRested )
	{
		var (hip, aimed) = isRested && BipodSpread > 0 ? (BipodSpread, BipodAimedSpread) : (Spread, AimedSpread);
		return MathX.Lerp( hip, aimed, aim ) * ModeSpreads.GetValueOrDefault( mode, 1 );
	}

	/// <summary>Degrees the view climbs and drifts to either side with each shot, from the hip and aimed.</summary>
	public Vector2 Slide { get; set; }
	public Vector2 AimedSlide { get; set; }
	/// <summary>What the aimed one has become once an automatic was held for <see cref="SlideTime"/> seconds. From the hip it stays the same.</summary>
	public Vector2 HeldSlide { get; set; }
	public float SlideTime { get; set; }
	/// <summary>The range each shot's jolt to the view is picked from, in degrees before the gun's own kick scales it.</summary>
	public Angles KickMin { get; set; }
	public Angles KickMax { get; set; }
	/// <summary>Strength, shakes a second and seconds.</summary>
	public (float Scale, float Frequency, float Duration) Shake { get; set; }
	/// <summary>The most units the gun is pushed back by firing on.</summary>
	public float PushBack { get; set; }

	/// <summary>The names of the texts that say what it fires and where it is from.</summary>
	public string Caliber { get; set; }
	public string Origin { get; set; }
	/// <summary>In kilograms.</summary>
	public float Mass { get; set; }
	public float BulletMass { get; set; }
	/// <summary>In metres a second.</summary>
	public float MuzzleSpeed { get; set; }

	/// <summary>What a hit does to each part of the body, as a share of the gun's damage.</summary>
	public Dictionary<string, float> BodyDamage { get; set; } = [];
	/// <summary>The most units of each material a bullet gets through, and what its damage is divided by on the way out.</summary>
	public Dictionary<Materials, (float Depth, float Divisor)> Penetration { get; set; } = [];
	public enum Materials { Metal, Glass, Concrete, Wood, Other }

	/// <summary>Rounds that fit on top of a magazine changed with one still in the chamber.</summary>
	public int ChamberedRounds { get; set; }
	public bool HasBayonet { get; set; }
	public bool HasBipod { get; set; }
	/// <summary>How many barrels the special attack fires at once. Only guns that can have a sound for it and more than one shell.</summary>
	internal int Barrels => Bullets > 1 && ClipSize > 1 && Sounds.ContainsKey( "double_shot" ) ? ClipSize : 1;
	/// <summary>Whether it does something with use and attack2, which is the game's special attack key.</summary>
	internal bool HasSpecial => HasBayonet || HasBipod || Barrels > 1;
	/// <summary>How close a wall has to be for the gun to be drawn in.</summary>
	public float WallDistance { get; set; }
	/// <summary>Heat per shot, up to 1, the seconds it can't fire for after that, and what it loses a second.</summary>
	public (float Rate, float Duration, float Cooling) Heat { get; set; }

	/// <summary>The gap in the crosshair at rest, and what each shot adds to it, in pixels of a 480 line screen.</summary>
	public float CrosshairGap { get; set; }
	public float CrosshairGrowth { get; set; }
	/// <summary>How far the gun bobs as its holder walks with the sights up.</summary>
	public float AimedBob { get; set; }
	public bool BlursScope { get; set; }

	public bool CanAim { get; set; }
	/// <summary>How fast the gun comes up, relative to the others.</summary>
	public float AimSpeed { get; set; } = 1;
	/// <summary>Degrees added to the view's 90 while aimed.</summary>
	public float AimedFov { get; set; }
	/// <summary>Field of view of each step of a scope's lens, in degrees.</summary>
	public List<float> ScopeLevels { get; set; } = [];
	/// <summary>The lens's share of the aimed view.</summary>
	public float ScopeSize { get; set; }

	/// <summary>Where the script moves and turns the viewmodel at the hip and aimed, on top of its animation.</summary>
	public Vector3 HipOffset { get; set; }
	public Angles HipAngles { get; set; }
	public Vector3 AimedOffset { get; set; }
	public Angles AimedAngles { get; set; }

	public string Flash { get; set; }
	public string FlashSmoke { get; set; }
	public string AimedFlash { get; set; }
	public string AimedFlashSmoke { get; set; }
	public string Shell { get; set; }
	public string ShellSmoke { get; set; }
	public string ShellTrail { get; set; }
	public string ShellBounce { get; set; }
	public string EjectedClip { get; set; }
	/// <summary>What drifts off the muzzle after this many shots in quick succession.</summary>
	public string AfterSmoke { get; set; }
	public int AfterSmokeShots { get; set; }
	/// <summary>One tracer in every few is drawn, and one in <see cref="TracerVariety"/> + 1 of those is the brighter kind.</summary>
	public string Tracer { get; set; }
	public string FaintTracer { get; set; }
	public int TracerVariety { get; set; }
	public int TracerFrequency { get; set; }
	internal MuzzleLight.Settings Light { get; set; }

	internal override string HandsFor( Model wearer ) => SoldierHands.ArmsOf( wearer ) ?? SeparateHandsModel;

	public int Skin { get; set; }
	/// <summary>What each skin of its model is called, for a weapon whose player can change between them. Null where there is no choice.</summary>
	internal string[] SkinNames { get; set; }
	/// <summary>The choices its models' parts are set to, such as a scope taken off. Several weapons share one model.</summary>
	public Dictionary<string, int> Parts { get; set; } = [];

	public float ExplosionDamage { get; set; }
	public float ExplosionRadius { get; set; }
	public float IgniteRadius { get; set; }
	/// <summary>The script's radius is how much farther than the explosion it burns.</summary>
	internal float IgniteReach => IgniteRadius > 0 ? ExplosionRadius + IgniteRadius : 0;
	public Vector2 Fuse { get; set; }
	/// <summary>A launcher's muzzle speed in metres a second.</summary>
	public float LaunchSpeed { get; set; }
	public float AlternateDelay { get; set; }
	public float AlternateDamage { get; set; }
	public float MeleeRange { get; set; }
	public float AlternateRange { get; set; }
	/// <summary>By the canister's skin.</summary>
	public List<Color> SmokeColors { get; set; } = [];

	// EjectBrassType numbers the game's casings. Those without a model of their own borrow the nearest in size.
	static readonly string[] Shells =
	[
		"9x18m", "9x19", "556x45n", "762x25t", "762x38mmr", "762x39sov", "762x51n", "762x54mmr", "792x33ku", "792x57ma", "x22lr", "x30", "x30-06",
		"x45apc", "145x114", "x50bmg", "9x19", "9x19", null, "9x18m", "9x19", "x30-06", "762x51n", null, "9x18m", null, "762x25t", "12g", "flare", "gren", "12g", "flare"
	];

	internal static ScriptWeapon Read( VmtParameters script, VmtNode root )
	{
		VmtParameters Block( string name ) => new( root.GetBlock( name )?.Values ?? new Dictionary<string, string>(), name );
		// "null" turns an effect off.
		string Name( string key ) => script.String( key )?.Trim() is { Length: > 0 } name && !name.Equals( "null", StringComparison.OrdinalIgnoreCase ) ? name : null;
		float Scale( string key ) => script.Float( key ) is > 0 and var scale ? scale : 1;
		Vector3 Offset( VmtParameters from, string prefix ) => new( from.Float( prefix + "forward" ), -from.Float( prefix + "right" ), from.Float( prefix + "up" ) );
		Angles Turn( VmtParameters from, string prefix ) => new( from.Float( prefix + "pitch" ), from.Float( prefix + "yaw" ), from.Float( prefix + "roll" ) );

		var slide = Block( "ViewSlideRecoil" );
		var aimedSlide = Block( "ViewSlideRecoilIronsight" );
		var slideUp = new Vector2( aimedSlide.Float( "Up" ), aimedSlide.Float( "Right" ) );
		var slideTime = script.Float( "ViewSlideRecoilTransitionTimeSeconds" );
		var hip = Block( "CustomOffset" );
		var shell = script.Integer( "EjectBrassType", -1 );
		static Color? Shade( string text ) => text?.Split( ' ', StringSplitOptions.RemoveEmptyEntries ).Select( x => int.TryParse( x, out var value ) ? value : 0 ).ToArray() is [var r, var g, var b]
			? new Color( r / 255f, g / 255f, b / 255f ) : default( Color? ); // a bare null would convert to a colour, through string
		var kick = new Angles( script.Float( "ViewKickPITCH" ), script.Float( "ViewKickYAW" ), script.Float( "ViewKickROLL" ) );
		var kickMin = new Angles( script.Float( "ViewMinKickPITCH" ), script.Float( "ViewMinKickYAW" ), script.Float( "ViewMinKickROLL" ) );
		Vector2 Range( string key, float low, float high ) => new( script.Float( key + "Lower", low ), script.Float( key + "Upper", high ) );
		var smokes = Block( "SmokeColors" );
		var shades = Enumerable.Range( 0, 6 ).Select( skin => Shade( smokes.String( skin.ToString() ) ) ).Append( Shade( script.String( "SmokeColor" ) ) );
		var data = new ScriptWeapon
		{
			Spread = script.Float( "BulletSpreadDegrees" ),
			AimedSpread = script.Float( "BulletSpreadDegreesIronsighted" ),
			BipodSpread = script.Float( "BulletSpreadDegreesBipod" ),
			BipodAimedSpread = script.Float( "BulletSpreadDegreesBipodIronsighted" ),
			MoveSpread = Scale( "StandMoveSpreadMultiplier" ),
			SneakSpread = Scale( "SneakMoveSpreadMultiplier" ),
			CrouchSpread = Scale( "CrouchSpreadMultiplier" ),
			CrouchMoveSpread = Scale( "CrouchMoveSpreadMultiplier" ),
			JumpSpread = Scale( "JumpSpreadMultiplier" ),
			Slide = new( slide.Float( "Up" ), slide.Float( "Right" ) ),
			AimedSlide = slideUp,
			// The game goes only as far towards the script's maximum as that time is of a second, and one left out counts as 0.
			HeldSlide = Vector2.Lerp( slideUp, new( aimedSlide.Float( "Up_max" ), aimedSlide.Float( "Right_max" ) ), slideTime ),
			SlideTime = slideTime,
			KickMin = kickMin,
			KickMax = kick,
			Shake = (script.Float( "ShakeScale" ), script.Float( "ShakeFreq" ), script.Float( "ShakeDuration" )),
			PushBack = script.Float( "recoilpushbackvalue" ),
			Caliber = script.String( "ammo_id_display" ),
			Origin = script.String( "origin" ),
			Mass = script.Float( "weight" ),
			BulletMass = script.Float( "bullet_weight" ),
			MuzzleSpeed = script.Float( "muzzle_velocity" ),
			BodyDamage = new()
			{
				["head"] = Scale( "DamageHeadMultiplier" ),
				["chest"] = Scale( "DamageChestMultiplier" ),
				["stomach"] = Scale( "DamageStomachMultiplier" ),
				["arm"] = Scale( "DamageArmMultiplier" ),
				["leg"] = Scale( "DamageLegMultiplier" )
			},
			Penetration = Enum.GetValues<Materials>().ToDictionary( material => material, material => (script.Float( $"{material}PenetrationDepth" ), Scale( $"{material}DamageModifier" )) ),
			ChamberedRounds = script.Integer( "ExtraBulletChamber" ),
			HasBayonet = script.Integer( "HasBayonet" ) != 0,
			HasBipod = script.Integer( "HasBipod" ) != 0,
			WallDistance = script.Float( "NearwallDistance" ),
			Heat = (script.Float( "OverheatRate" ), script.Float( "OverheatDuration" ), script.Float( "CooldownRate" )),
			CrosshairGap = script.Float( "CrosshairMinDistance", 4 ),
			CrosshairGrowth = script.Float( "CrosshairDeltaDistance", 3 ),
			AimedBob = script.Float( "ironsightwalkbobbingstrength" ),
			BlursScope = script.Integer( "BlurScope" ) != 0,
			CanAim = script.Integer( "IronSight" ) != 0,
			AimSpeed = Scale( "IronsightSpeedScale" ),
			AimedFov = script.Float( "IronsightedFovOffset" ),
			ScopeLevels = new[] { script.Float( "ScopeLensFov" ), script.Float( "ScopeLensFov2" ) }.Where( fov => fov > 0 ).ToList(),
			ScopeSize = Scale( "ScopeLensTeleFovScale" ),
			HipOffset = Offset( hip, "" ),
			HipAngles = Turn( hip, "" ),
			AimedOffset = Offset( script, "ironsight" ),
			AimedAngles = Turn( script, "ironsight" ),
			Flash = Name( "MuzzleParticle" ),
			FlashSmoke = Name( "MuzzleParticle_Smoke" ),
			AimedFlash = Name( "MuzzleParticle_Ironsighted" ),
			AimedFlashSmoke = Name( "MuzzleParticle_IronsightedSmoke" ),
			WorldMuzzleParticle = Name( "MuzzleParticle3rdPerson" ),
			Shell = shell >= 0 && shell < Shells.Length && Shells[shell] is { } casing ? $"models/weapons/shells/shell_{casing}.mdl" : null,
			ShellSmoke = Name( "EjectBrassParticle" ),
			ShellTrail = Name( "EjectBrassTrail" ),
			ShellBounce = Name( "EjectBrassSound" ),
			EjectedClip = Name( "EjectMiscModel" ),
			AfterSmoke = Name( "MuzzleSmokeParticle" ),
			AfterSmokeShots = script.Integer( "MuzzleSmokeShotCount" ),
			Tracer = Name( "TracerParticle" ),
			FaintTracer = Name( "TracerParticle2" ),
			TracerVariety = script.Integer( "TracerRandomness" ),
			TracerFrequency = script.Integer( "TracerFrequency" ),
			// A gun whose script says nothing has the light the game gives every gun.
			Light = "None".Equals( script.String( "MuzzleLight" ), StringComparison.OrdinalIgnoreCase ) ? null : new()
			{
				Texture = script.String( "MuzzleLight" ) is { Length: > 0 } texture ? texture : "effects/flashlight_muzzleflash",
				Brightness = Range( "MuzzleLightBrightness", 0.4f, 0.7f ),
				FieldOfView = Range( "MuzzleLightFOV", 85, 95 ),
				FadeIn = script.Float( "MuzzleLightFadeIn" ),
				Duration = script.Float( "MuzzleLightDuration", 0.05f ),
				FadeOut = script.Float( "MuzzleLightFadeOut", 0.026f ),
				Distance = script.Float( "MuzzleLightDistance", 600 )
			},
			Skin = script.Integer( "skin" ),
			ExplosionDamage = script.Float( "ExplosionDamage" ),
			ExplosionRadius = script.Float( "ExplosionRadius" ),
			IgniteRadius = script.Float( "IgniteRadius" ),
			Fuse = new( script.Float( "FuseTimeMin" ), script.Float( "FuseTimeMax" ) ),
			LaunchSpeed = script.Float( "GL_Velocity" ),
			AlternateDelay = Delay( "SecondaryFireRate" ),
			AlternateDamage = script.Float( "DamageGenericAlt" ),
			MeleeRange = script.Float( "MeleeRange" ),
			AlternateRange = script.Float( "MeleeRangeAlt" ),
			SmokeColors = shades.OfType<Color>().ToList()
		};
		if ( root.GetBlock( "BodygroupData" )?.Values is { } parts )
			foreach ( var (part, choice) in parts )
				if ( int.TryParse( choice, out var index ) ) data.Parts[part] = index;

		var scales = Block( "FiremodeSpreadMultiplier" );
		if ( script.Contains( "doubleaction" ) )
		{
			// A revolver's hammer is cocked by each shot. It can be left to the trigger, or worked by the other hand.
			data.Modes = [FireModes.SingleAction];
			if ( script.Integer( "fanning" ) != 0 ) data.Modes.Add( FireModes.Fanning );
			if ( script.Integer( "doubleaction" ) != 0 ) data.Modes.Add( FireModes.DoubleAction );
			data.ModeDelays = new() { [FireModes.DoubleAction] = data.AlternateDelay, [FireModes.Fanning] = Delay( "TertiaryFireRate" ) };
			data.ModeSpreads = new() { [FireModes.DoubleAction] = scales.Float( "0", 1 ), [FireModes.SingleAction] = scales.Float( "1", 1 ), [FireModes.Fanning] = scales.Float( "2", 1 ) };
		}
		else
		{
			data.Modes = (script.String( "SupportedFireModes" ) ?? "").Split( '+' ).Where( mode => Enum.TryParse<FireModes>( mode, true, out _ ) ).Select( mode => Enum.Parse<FireModes>( mode, true ) ).ToList();
			data.ModeDelays = new() { [FireModes.Slow] = data.AlternateDelay, [FireModes.Burst] = data.AlternateDelay };
			// The game steadies a gun set to single shots, and the other way about for one made for them.
			if ( data.Modes.Contains( FireModes.Auto ) ) data.ModeSpreads[FireModes.Semi] = 0.8f;
			if ( data.Modes is [FireModes.Semi, ..] ) data.ModeSpreads[FireModes.Auto] = 1.2f;
		}
		return data;

		// Rounds per minute.
		float Delay( string key ) => script.Float( key ) is > 0 and var rate ? 60 / rate : 0;
	}

	/// <summary>How much of the gun's damage a hit on this part of a body does.</summary>
	internal float HitScale( ITagSet part )
	{
		if ( part is null ) return 1;
		// A player's hands aren't tagged as part of the arm.
		if ( part.Has( "hand" ) ) return BodyDamage.GetValueOrDefault( "arm", 1 );
		foreach ( var (name, scale) in BodyDamage )
			if ( part.Has( name ) || part.Has( $"left_{name}" ) || part.Has( $"right_{name}" ) ) return scale;
		return 1;
	}

	/// <summary>Dresses a model as this weapon wears it, in the skin its player chose, if they did.</summary>
	internal void Dress( SkinnedModelRenderer renderer, int? skin = null )
	{
		if ( renderer?.Model is not { } model ) return;
		foreach ( var (part, choice) in Parts )
			if ( model.Parts.Get( part ) is not null ) renderer.SetBodyGroup( part, choice );
		DressSkin( renderer, skin ?? Skin );
	}

	internal static void DressSkin( SkinnedModelRenderer renderer, int skin )
	{
		var name = $"Skin {skin}";
		// The first skin is the model's own, which only needs asking for once another has been put on.
		for ( var i = 0; (skin > 0 || renderer.MaterialGroup is not null) && i < renderer.Model.MaterialGroupCount; i++ )
			if ( renderer.Model.GetMaterialGroupName( i ) == name ) renderer.MaterialGroup = name;
	}
}

/// <summary>A weapon whose player can change the skin of its model, as the smoke grenades and a few guns have.</summary>
interface ISkinChoice
{
	/// <summary>The number of the skin it is in now.</summary>
	int ChosenSkin { get; }
}

/// <summary>How a gun fires with the trigger held.</summary>
public enum FireModes { Auto, Semi, Burst, Slow, Fast, SingleAction, DoubleAction, Fanning }

/// <summary>Dresses a weapon's dropped and held models once each has loaded.</summary>
sealed class WorldDress
{
	(Model Model, bool Bayonet, bool Bipod, bool Grenade, int Skin) _dropped, _held;

	public void Update( Weapon weapon )
	{
		if ( Application.IsDedicatedServer || weapon.Setup.Data is not ScriptWeapon script ) return;
		var gun = weapon as Firearm;
		var skin = (weapon as ISkinChoice)?.ChosenSkin ?? script.Skin;
		Dress( script, weapon.IsHeld ? null : weapon.DroppedGameObject, gun, skin, ref _dropped );
		Dress( script, weapon.WorldModel, gun, skin, ref _held );
	}

	static void Dress( ScriptWeapon script, GameObject root, Firearm gun, int skin, ref (Model, bool, bool, bool, int) dressed )
	{
		if ( !root.IsValid() )
		{
			dressed = default;
			return;
		}
		if ( root.GetComponentInChildren<SkinnedModelRenderer>( true ) is not { Model: { } model } renderer ) return;
		var worn = (model, gun is { BayonetFixed: true }, gun is { BipodDown: true }, gun is { GrenadeMode: true }, skin);
		if ( worn == dressed ) return;
		dressed = worn;
		script.Dress( renderer, skin );
		if ( gun is null ) return;
		if ( gun.BayonetFixed || script.HasBayonet ) SetPart( renderer, "bayonet", gun.BayonetFixed ? 1 : script.Parts.GetValueOrDefault( "bayonet" ) );
		// The choice after the folded legs is the same legs stood on.
		if ( script.HasBipod ) SetPart( renderer, "bipod", script.Parts.GetValueOrDefault( "bipod" ) + (gun.BipodDown ? 1 : 0) );
		if ( gun is not { GrenadeScript: not null, GrenadeClips: WeaponViewModel.ClipSets.RifleGrenade } ) return;
		SetPart( renderer, "mount", gun.GrenadeMode ? 1 : 0 );
		SetPart( renderer, "grenade", gun.GrenadeMode ? 1 : 0 );
	}

	static void SetPart( SkinnedModelRenderer renderer, string part, int choice )
	{
		if ( renderer.Model.Parts.Get( part ) is not null ) renderer.SetBodyGroup( part, choice );
	}
}
