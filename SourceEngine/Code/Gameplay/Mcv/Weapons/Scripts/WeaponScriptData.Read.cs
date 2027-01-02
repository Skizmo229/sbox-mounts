using System;

namespace Source1.Mcv;

/// <summary>Reads a weapon's script. The strings are the script's keys.</summary>
public sealed partial class WeaponScriptData
{
	/// <summary>Models of casings by a script's EjectBrassType, without shell_. Those without a model have the nearest in size.</summary>
	static readonly string[] ShellNames =
	[
		"9x18m", "9x19", "556x45n", "762x25t", "762x38mmr", "762x39sov", "762x51n", "762x54mmr",
		"792x33ku", "792x57ma", "x22lr", "x30", "x30-06", "x45apc", "145x114", "x50bmg",
		"9x19", "9x19", null, "9x18m", "9x19", "x30-06", "762x51n", null,
		"9x18m", null, "762x25t", "12g", "flare", "gren", "12g", "flare"
	];

	/// <param name="script">The values at the script's top level.</param>
	/// <param name="root">The whole script, for the blocks in it.</param>
	internal static WeaponScriptData Read( VmtParameters script, VmtNode root )
	{
		var data = new WeaponScriptData();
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
		data.ReadAddOn( root );
		return data;
	}

	void ReadSpread( VmtParameters script )
	{
		HipSpread = script.Float( "BulletSpreadDegrees" );
		AimedSpread = script.Float( "BulletSpreadDegreesIronsighted" );
		BipodSpread = script.Float( "BulletSpreadDegreesBipod" );
		BipodAimedSpread = script.Float( "BulletSpreadDegreesBipodIronsighted" );
		MoveSpreadScale = ReadScale( script, "StandMoveSpreadMultiplier" );
		SneakSpreadScale = ReadScale( script, "SneakMoveSpreadMultiplier" );
		CrouchSpreadScale = ReadScale( script, "CrouchSpreadMultiplier" );
		CrouchMoveSpreadScale = ReadScale( script, "CrouchMoveSpreadMultiplier" );
		JumpSpreadScale = ReadScale( script, "JumpSpreadMultiplier" );
		CrosshairGap = script.Float( "CrosshairMinDistance", 4 );
		CrosshairGrowth = script.Float( "CrosshairDeltaDistance", 3 );
	}

	void ReadRecoil( VmtParameters script, VmtNode root )
	{
		var slide = ReadBlock( root, "ViewSlideRecoil" );
		HipRecoil = new( slide.Float( "Up" ), slide.Float( "Right" ) );
		var aimedSlide = ReadBlock( root, "ViewSlideRecoilIronsight" );
		AimedRecoil = new( aimedSlide.Float( "Up" ), aimedSlide.Float( "Right" ) );
		RecoilRampTime = script.Float( "ViewSlideRecoilTransitionTimeSeconds" );
		// The game only goes toward the script's maximum by the share that RecoilRampTime is of a second. A maximum that is left out
		// counts as 0.
		SustainedRecoil = Vector2.Lerp( AimedRecoil, new( aimedSlide.Float( "Up_max" ), aimedSlide.Float( "Right_max" ) ), RecoilRampTime );

		MinKick = new Angles( script.Float( "ViewMinKickPITCH" ), script.Float( "ViewMinKickYAW" ), script.Float( "ViewMinKickROLL" ) );
		MaxKick = new Angles( script.Float( "ViewKickPITCH" ), script.Float( "ViewKickYAW" ), script.Float( "ViewKickROLL" ) );
		Shake = new( script.Float( "ShakeScale" ), script.Float( "ShakeFreq" ), script.Float( "ShakeDuration" ) );
		MaxPushBack = script.Float( "recoilpushbackvalue" );
	}

	void ReadBullet( VmtParameters script )
	{
		Caliber = script.String( "ammo_id_display" );
		BulletMass = script.Float( "bullet_weight" );
		MuzzleVelocity = script.Float( "muzzle_velocity" );
		BodyDamageScales = new()
		{
			["head"] = ReadScale( script, "DamageHeadMultiplier" ),
			["chest"] = ReadScale( script, "DamageChestMultiplier" ),
			["stomach"] = ReadScale( script, "DamageStomachMultiplier" ),
			["arm"] = ReadScale( script, "DamageArmMultiplier" ),
			["leg"] = ReadScale( script, "DamageLegMultiplier" )
		};
		Penetration = Enum.GetValues<Materials>().ToDictionary(
			material => material,
			material => new MaterialPenetration(
				script.Float( $"{material}PenetrationDepth" ), ReadScale( script, $"{material}DamageModifier" ) ) );
	}

	void ReadHandling( VmtParameters script )
	{
		Origin = script.String( "origin" );
		Mass = script.Float( "weight" );
		ChamberedRounds = script.Integer( "ExtraBulletChamber" );
		HasBayonet = script.Integer( "HasBayonet" ) != 0;
		HasBipod = script.Integer( "HasBipod" ) != 0;
		NearWallDistance = script.Float( "NearwallDistance" );
		Overheating = new( script.Float( "OverheatRate" ), script.Float( "OverheatDuration" ), script.Float( "CooldownRate" ) );
	}

	void ReadSights( VmtParameters script, VmtNode root )
	{
		CanAim = script.Integer( "IronSight" ) != 0;
		AimSpeed = ReadScale( script, "IronsightSpeedScale" );
		AimedFovOffset = script.Float( "IronsightedFovOffset" );
		AimedBob = script.Float( "ironsightwalkbobbingstrength" );
		BlursScope = script.Integer( "BlurScope" ) != 0;
		ScopeFovs = new[] { script.Float( "ScopeLensFov" ), script.Float( "ScopeLensFov2" ) }.Where( fov => fov > 0 ).ToList();
		ScopeSize = ReadScale( script, "ScopeLensTeleFovScale" );

		var hip = ReadBlock( root, "CustomOffset" );
		HipOffset = ReadOffset( hip, "" );
		HipAngles = ReadAngles( hip, "" );
		AimedOffset = ReadOffset( script, "ironsight" );
		AimedAngles = ReadAngles( script, "ironsight" );
	}

	void ReadEffects( VmtParameters script )
	{
		Flash = ReadName( script, "MuzzleParticle" );
		FlashSmoke = ReadName( script, "MuzzleParticle_Smoke" );
		AimedFlash = ReadName( script, "MuzzleParticle_Ironsighted" );
		AimedFlashSmoke = ReadName( script, "MuzzleParticle_IronsightedSmoke" );
		WorldMuzzleParticle = ReadName( script, "MuzzleParticle3rdPerson" );
		BarrelSmoke = ReadName( script, "MuzzleSmokeParticle" );
		BarrelSmokeShots = script.Integer( "MuzzleSmokeShotCount" );
		MuzzleLightSettings = ReadLight( script );

		var shell = script.Integer( "EjectBrassType", -1 );
		var casing = shell >= 0 && shell < ShellNames.Length ? ShellNames[shell] : null;
		Shell = casing is null ? null
			: casing == "12g" && PaperShellLoader.IsFor( script.String( "viewmodel" ) ) ? PaperShellLoader.ModelPath
			: $"models/weapons/shells/shell_{casing}.mdl";
		ShellSmoke = ReadName( script, "EjectBrassParticle" );
		ShellTrail = ReadName( script, "EjectBrassTrail" );
		ShellBounce = ReadName( script, "EjectBrassSound" );
		EjectedClip = ReadName( script, "EjectMiscModel" );
	}

	/// <summary>Null if the script turns the light off. A script that says nothing gets the light that the game gives every gun.</summary>
	static MuzzleLight.Settings ReadLight( VmtParameters script )
	{
		var texture = script.String( "MuzzleLight" );
		if ( "None".Equals( texture, StringComparison.OrdinalIgnoreCase ) ) return null;
		return new()
		{
			TexturePath = texture is { Length: > 0 } ? texture : "effects/flashlight_muzzleflash",
			BrightnessRange = Range( "MuzzleLightBrightness", 0.4f, 0.7f ),
			FieldOfViewRange = Range( "MuzzleLightFOV", 85, 95 ),
			FadeInTime = script.Float( "MuzzleLightFadeIn" ),
			HoldTime = script.Float( "MuzzleLightDuration", 0.05f ),
			FadeOutTime = script.Float( "MuzzleLightFadeOut", 0.026f ),
			Distance = script.Float( "MuzzleLightDistance", 600 )
		};

		Vector2 Range( string key, float low, float high ) =>
			new( script.Float( key + "Lower", low ), script.Float( key + "Upper", high ) );
	}

	void ReadTracers( VmtParameters script )
	{
		Tracer = ReadName( script, "TracerParticle" );
		FaintTracer = ReadName( script, "TracerParticle2" );
		FaintTracersPerBright = script.Integer( "TracerRandomness" );
		TracerFrequency = script.Integer( "TracerFrequency" );
	}

	void ReadExplosion( VmtParameters script, VmtNode root )
	{
		ExplosionDamage = script.Float( "ExplosionDamage" );
		ExplosionRadius = script.Float( "ExplosionRadius" );
		ExtraIgniteRadius = script.Float( "IgniteRadius" );
		FuseTimeRange = new( script.Float( "FuseTimeMin" ), script.Float( "FuseTimeMax" ) );
		LaunchSpeed = script.Float( "GL_Velocity" );

		// A script with several colors has a block of up to six, by the number of the skin. One with a single color has it outside.
		var smokes = ReadBlock( root, "SmokeColors" );
		SmokeColors = Enumerable.Range( 0, 6 ).Select( skin => ParseColor( smokes.String( skin.ToString() ) ) )
			.Append( ParseColor( script.String( "SmokeColor" ) ) )
			.OfType<Color>().ToList();
	}

	void ReadMelee( VmtParameters script )
	{
		AlternateDelay = ReadInterval( script, "SecondaryFireRate" );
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

	/// <summary>Has to run after <see cref="ReadMelee"/>, which reads <see cref="AlternateDelay"/>.</summary>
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
		ModeIntervals = new() { [FireModes.Slow] = AlternateDelay, [FireModes.Burst] = AlternateDelay };
		// In the game, automatics have a narrower cone in semi-automatic mode, and guns made for single shots a wider one in automatic.
		if ( Modes.Contains( FireModes.Auto ) ) ModeSpreadScales[FireModes.Semi] = 0.8f;
		if ( Modes is [FireModes.Semi, ..] ) ModeSpreadScales[FireModes.Auto] = 1.2f;
	}

	void ReadRevolverModes( VmtParameters script, VmtNode root )
	{
		// A revolver starts in single action, where each shot leaves the hammer cocked for the next. In double action the trigger cocks it,
		// and in fanning the other hand.
		Modes = [FireModes.SingleAction];
		if ( script.Integer( "fanning" ) != 0 ) Modes.Add( FireModes.Fanning );
		if ( script.Integer( "doubleaction" ) != 0 ) Modes.Add( FireModes.DoubleAction );
		ModeIntervals = new()
		{
			[FireModes.DoubleAction] = AlternateDelay,
			[FireModes.Fanning] = ReadInterval( script, "TertiaryFireRate" )
		};
		var scales = ReadBlock( root, "FiremodeSpreadMultiplier" );
		ModeSpreadScales = new()
		{
			[FireModes.DoubleAction] = scales.Float( "0", 1 ),
			[FireModes.SingleAction] = scales.Float( "1", 1 ),
			[FireModes.Fanning] = scales.Float( "2", 1 )
		};
	}

	/// <summary>The values in a block of the script. Empty if the script doesn't have it.</summary>
	static VmtParameters ReadBlock( VmtNode root, string name ) =>
		new( root.GetBlock( name )?.Values ?? new Dictionary<string, string>(), name );

	/// <summary>The name of an effect, sound or model, or null. Scripts write "null" to turn one off.</summary>
	static string ReadName( VmtParameters script, string key ) =>
		script.String( key )?.Trim() is { Length: > 0 } name && !name.Equals( "null", StringComparison.OrdinalIgnoreCase ) ? name : null;

	/// <summary>A factor. 1 if the script doesn't have it.</summary>
	static float ReadScale( VmtParameters script, string key ) => script.Float( key ) is > 0 and var scale ? scale : 1;

	/// <summary>Seconds between two shots, from a rate in rounds per minute. 0 if the script doesn't have it.</summary>
	static float ReadInterval( VmtParameters script, string key ) => script.Float( key ) is > 0 and var rate ? 60 / rate : 0;

	static Vector3 ReadOffset( VmtParameters from, string prefix ) =>
		new( from.Float( prefix + "forward" ), -from.Float( prefix + "right" ), from.Float( prefix + "up" ) );

	static Angles ReadAngles( VmtParameters from, string prefix ) =>
		new( from.Float( prefix + "pitch" ), from.Float( prefix + "yaw" ), from.Float( prefix + "roll" ) );

	/// <summary>A color from three numbers up to 255, or null if the text doesn't have three.</summary>
	static Color? ParseColor( string text )
	{
		var parts = text?.Split( ' ', StringSplitOptions.RemoveEmptyEntries )
			.Select( part => int.TryParse( part, out var value ) ? value : 0 ).ToArray();
		if ( parts is not [var r, var g, var b] ) return null;
		return new Color( r / 255f, g / 255f, b / 255f );
	}
}
