using System;

namespace Source1.Mcv;

/// <summary>Reads the values from the text of a weapon's script.</summary>
public sealed partial class ScriptWeapon
{
	/// <summary>
	/// The models of the casings, in the order that a script's EjectBrassType numbers them. Casings that have no model of their own borrow
	/// the nearest in size.
	/// </summary>
	static readonly string[] Shells =
	[
		"9x18m", "9x19", "556x45n", "762x25t", "762x38mmr", "762x39sov", "762x51n", "762x54mmr",
		"792x33ku", "792x57ma", "x22lr", "x30", "x30-06", "x45apc", "145x114", "x50bmg",
		"9x19", "9x19", null, "9x18m", "9x19", "x30-06", "762x51n", null,
		"9x18m", null, "762x25t", "12g", "flare", "gren", "12g", "flare"
	];

	/// <summary>Reads a weapon's script.</summary>
	/// <param name="script">The values of the script.</param>
	/// <param name="root">The whole script, for the blocks in it that have values of their own.</param>
	internal static ScriptWeapon Read( VmtParameters script, VmtNode root )
	{
		var data = new ScriptWeapon();
		data.ReadSpread( script );
		data.ReadRecoil( script, root );
		data.ReadBullet( script );
		data.ReadHandling( script );
		data.ReadSights( script, root );
		data.ReadEffects( script );
		data.ReadTracers( script );
		data.ReadExplosion( script, root );
		data.ReadMelee( script );
		data.ReadParts( script, root );
		data.ReadModes( script, root );
		return data;
	}

	void ReadSpread( VmtParameters script )
	{
		Spread = script.Float( "BulletSpreadDegrees" );
		AimedSpread = script.Float( "BulletSpreadDegreesIronsighted" );
		BipodSpread = script.Float( "BulletSpreadDegreesBipod" );
		BipodAimedSpread = script.Float( "BulletSpreadDegreesBipodIronsighted" );
		MoveSpread = Scale( script, "StandMoveSpreadMultiplier" );
		SneakSpread = Scale( script, "SneakMoveSpreadMultiplier" );
		CrouchSpread = Scale( script, "CrouchSpreadMultiplier" );
		CrouchMoveSpread = Scale( script, "CrouchMoveSpreadMultiplier" );
		JumpSpread = Scale( script, "JumpSpreadMultiplier" );
		CrosshairGap = script.Float( "CrosshairMinDistance", 4 );
		CrosshairGrowth = script.Float( "CrosshairDeltaDistance", 3 );
	}

	void ReadRecoil( VmtParameters script, VmtNode root )
	{
		var slide = Block( root, "ViewSlideRecoil" );
		Slide = new( slide.Float( "Up" ), slide.Float( "Right" ) );
		var aimedSlide = Block( root, "ViewSlideRecoilIronsight" );
		AimedSlide = new( aimedSlide.Float( "Up" ), aimedSlide.Float( "Right" ) );
		SlideTime = script.Float( "ViewSlideRecoilTransitionTimeSeconds" );
		// The game goes toward the script's maximum only by the share that SlideTime is of a second. A maximum that is left out counts as
		// 0.
		HeldSlide = Vector2.Lerp( AimedSlide, new( aimedSlide.Float( "Up_max" ), aimedSlide.Float( "Right_max" ) ), SlideTime );

		KickMin = new Angles( script.Float( "ViewMinKickPITCH" ), script.Float( "ViewMinKickYAW" ), script.Float( "ViewMinKickROLL" ) );
		KickMax = new Angles( script.Float( "ViewKickPITCH" ), script.Float( "ViewKickYAW" ), script.Float( "ViewKickROLL" ) );
		Shake = (script.Float( "ShakeScale" ), script.Float( "ShakeFreq" ), script.Float( "ShakeDuration" ));
		PushBack = script.Float( "recoilpushbackvalue" );
	}

	void ReadBullet( VmtParameters script )
	{
		Caliber = script.String( "ammo_id_display" );
		BulletMass = script.Float( "bullet_weight" );
		MuzzleSpeed = script.Float( "muzzle_velocity" );
		BodyDamage = new()
		{
			["head"] = Scale( script, "DamageHeadMultiplier" ),
			["chest"] = Scale( script, "DamageChestMultiplier" ),
			["stomach"] = Scale( script, "DamageStomachMultiplier" ),
			["arm"] = Scale( script, "DamageArmMultiplier" ),
			["leg"] = Scale( script, "DamageLegMultiplier" )
		};
		Penetration = Enum.GetValues<Materials>().ToDictionary(
			material => material,
			material => (script.Float( $"{material}PenetrationDepth" ), Scale( script, $"{material}DamageModifier" )) );
	}

	void ReadHandling( VmtParameters script )
	{
		Origin = script.String( "origin" );
		Mass = script.Float( "weight" );
		ChamberedRounds = script.Integer( "ExtraBulletChamber" );
		HasBayonet = script.Integer( "HasBayonet" ) != 0;
		HasBipod = script.Integer( "HasBipod" ) != 0;
		WallDistance = script.Float( "NearwallDistance" );
		Heat = (script.Float( "OverheatRate" ), script.Float( "OverheatDuration" ), script.Float( "CooldownRate" ));
	}

	void ReadSights( VmtParameters script, VmtNode root )
	{
		CanAim = script.Integer( "IronSight" ) != 0;
		AimSpeed = Scale( script, "IronsightSpeedScale" );
		AimedFov = script.Float( "IronsightedFovOffset" );
		AimedBob = script.Float( "ironsightwalkbobbingstrength" );
		BlursScope = script.Integer( "BlurScope" ) != 0;
		ScopeLevels = new[] { script.Float( "ScopeLensFov" ), script.Float( "ScopeLensFov2" ) }.Where( fov => fov > 0 ).ToList();
		ScopeSize = Scale( script, "ScopeLensTeleFovScale" );

		var hip = Block( root, "CustomOffset" );
		HipOffset = Offset( hip, "" );
		HipAngles = Turn( hip, "" );
		AimedOffset = Offset( script, "ironsight" );
		AimedAngles = Turn( script, "ironsight" );
	}

	void ReadEffects( VmtParameters script )
	{
		Flash = Name( script, "MuzzleParticle" );
		FlashSmoke = Name( script, "MuzzleParticle_Smoke" );
		AimedFlash = Name( script, "MuzzleParticle_Ironsighted" );
		AimedFlashSmoke = Name( script, "MuzzleParticle_IronsightedSmoke" );
		WorldMuzzleParticle = Name( script, "MuzzleParticle3rdPerson" );
		AfterSmoke = Name( script, "MuzzleSmokeParticle" );
		AfterSmokeShots = script.Integer( "MuzzleSmokeShotCount" );
		Light = ReadLight( script );

		var shell = script.Integer( "EjectBrassType", -1 );
		var casing = shell >= 0 && shell < Shells.Length ? Shells[shell] : null;
		Shell = casing is null ? null : $"models/weapons/shells/shell_{casing}.mdl";
		ShellSmoke = Name( script, "EjectBrassParticle" );
		ShellTrail = Name( script, "EjectBrassTrail" );
		ShellBounce = Name( script, "EjectBrassSound" );
		EjectedClip = Name( script, "EjectMiscModel" );
	}

	/// <summary>
	/// The light of the muzzle flash, or null if the script turns it off. A gun whose script says nothing has the light that the game gives
	/// every gun.
	/// </summary>
	static MuzzleLight.Settings ReadLight( VmtParameters script )
	{
		var texture = script.String( "MuzzleLight" );
		if ( "None".Equals( texture, StringComparison.OrdinalIgnoreCase ) ) return null;
		return new()
		{
			Texture = texture is { Length: > 0 } ? texture : "effects/flashlight_muzzleflash",
			Brightness = Range( "MuzzleLightBrightness", 0.4f, 0.7f ),
			FieldOfView = Range( "MuzzleLightFOV", 85, 95 ),
			FadeIn = script.Float( "MuzzleLightFadeIn" ),
			Duration = script.Float( "MuzzleLightDuration", 0.05f ),
			FadeOut = script.Float( "MuzzleLightFadeOut", 0.026f ),
			Distance = script.Float( "MuzzleLightDistance", 600 )
		};

		Vector2 Range( string key, float low, float high ) =>
			new( script.Float( key + "Lower", low ), script.Float( key + "Upper", high ) );
	}

	void ReadTracers( VmtParameters script )
	{
		Tracer = Name( script, "TracerParticle" );
		FaintTracer = Name( script, "TracerParticle2" );
		TracerVariety = script.Integer( "TracerRandomness" );
		TracerFrequency = script.Integer( "TracerFrequency" );
	}

	void ReadExplosion( VmtParameters script, VmtNode root )
	{
		ExplosionDamage = script.Float( "ExplosionDamage" );
		ExplosionRadius = script.Float( "ExplosionRadius" );
		IgniteRadius = script.Float( "IgniteRadius" );
		Fuse = new( script.Float( "FuseTimeMin" ), script.Float( "FuseTimeMax" ) );
		LaunchSpeed = script.Float( "GL_Velocity" );

		// The colors of up to six skins are in a block, by the number of the skin. A script for a single color has it outside of the block.
		var smokes = Block( root, "SmokeColors" );
		SmokeColors = Enumerable.Range( 0, 6 ).Select( skin => Shade( smokes.String( skin.ToString() ) ) )
			.Append( Shade( script.String( "SmokeColor" ) ) )
			.OfType<Color>().ToList();
	}

	void ReadMelee( VmtParameters script )
	{
		AlternateDelay = Delay( script, "SecondaryFireRate" );
		AlternateDamage = script.Float( "DamageGenericAlt" );
		MeleeRange = script.Float( "MeleeRange" );
		AlternateRange = script.Float( "MeleeRangeAlt" );
	}

	void ReadParts( VmtParameters script, VmtNode root )
	{
		Skin = script.Integer( "skin" );
		if ( root.GetBlock( "BodygroupData" )?.Values is not { } parts ) return;
		foreach ( var (part, choice) in parts )
			if ( int.TryParse( choice, out var index ) ) Parts[part] = index;
	}

	/// <summary>Reads how the gun can fire. <see cref="AlternateDelay"/> has to be known by then.</summary>
	void ReadModes( VmtParameters script, VmtNode root )
	{
		if ( script.Contains( "doubleaction" ) )
		{
			ReadRevolverModes( script, root );
			return;
		}
		Modes = (script.String( "SupportedFireModes" ) ?? "").Split( '+' )
			.Where( mode => Enum.TryParse<FireModes>( mode, true, out _ ) )
			.Select( mode => Enum.Parse<FireModes>( mode, true ) ).ToList();
		ModeDelays = new() { [FireModes.Slow] = AlternateDelay, [FireModes.Burst] = AlternateDelay };
		// In the game, a gun that can fire automatically has a narrower cone when it's set to single shots. A gun made for single shots has
		// a wider cone when it's set to automatic.
		if ( Modes.Contains( FireModes.Auto ) ) ModeSpreads[FireModes.Semi] = 0.8f;
		if ( Modes is [FireModes.Semi, ..] ) ModeSpreads[FireModes.Auto] = 1.2f;
	}

	void ReadRevolverModes( VmtParameters script, VmtNode root )
	{
		// A revolver starts in single action, where each shot cocks the hammer for the next one. In double action the trigger does that,
		// and in fanning the other hand.
		Modes = [FireModes.SingleAction];
		if ( script.Integer( "fanning" ) != 0 ) Modes.Add( FireModes.Fanning );
		if ( script.Integer( "doubleaction" ) != 0 ) Modes.Add( FireModes.DoubleAction );
		ModeDelays = new()
		{
			[FireModes.DoubleAction] = AlternateDelay,
			[FireModes.Fanning] = Delay( script, "TertiaryFireRate" )
		};
		var scales = Block( root, "FiremodeSpreadMultiplier" );
		ModeSpreads = new()
		{
			[FireModes.DoubleAction] = scales.Float( "0", 1 ),
			[FireModes.SingleAction] = scales.Float( "1", 1 ),
			[FireModes.Fanning] = scales.Float( "2", 1 )
		};
	}

	/// <summary>The values in a block of the script. There are none if the script doesn't have the block.</summary>
	static VmtParameters Block( VmtNode root, string name ) =>
		new( root.GetBlock( name )?.Values ?? new Dictionary<string, string>(), name );

	/// <summary>The name of an effect, sound or model, or null for none. Scripts write "null" to turn one off.</summary>
	static string Name( VmtParameters script, string key ) =>
		script.String( key )?.Trim() is { Length: > 0 } name && !name.Equals( "null", StringComparison.OrdinalIgnoreCase ) ? name : null;

	/// <summary>A number that something is multiplied by, which is 1 if the script doesn't have it.</summary>
	static float Scale( VmtParameters script, string key ) => script.Float( key ) is > 0 and var scale ? scale : 1;

	/// <summary>The seconds between two shots, from a rate in rounds per minute. 0 if the script doesn't have the rate.</summary>
	static float Delay( VmtParameters script, string key ) => script.Float( key ) is > 0 and var rate ? 60 / rate : 0;

	static Vector3 Offset( VmtParameters from, string prefix ) =>
		new( from.Float( prefix + "forward" ), -from.Float( prefix + "right" ), from.Float( prefix + "up" ) );

	static Angles Turn( VmtParameters from, string prefix ) =>
		new( from.Float( prefix + "pitch" ), from.Float( prefix + "yaw" ), from.Float( prefix + "roll" ) );

	/// <summary>A color from its red, green and blue as whole numbers up to 255, or null if the text doesn't have three of them.</summary>
	static Color? Shade( string text )
	{
		var parts = text?.Split( ' ', StringSplitOptions.RemoveEmptyEntries )
			.Select( part => int.TryParse( part, out var value ) ? value : 0 ).ToArray();
		if ( parts is not [var r, var g, var b] ) return null;
		return new Color( r / 255f, g / 255f, b / 255f );
	}
}
