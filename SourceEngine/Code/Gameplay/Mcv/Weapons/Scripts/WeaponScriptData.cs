using System;

namespace Source1.Mcv;

/// <summary>
/// The values of a weapon's script (scripts/weapon_*.txt) that only this game has. The base class has those that all games share. Distances
/// are in inches.
/// </summary>
public sealed partial class WeaponScriptData : SourceModelWeaponData
{
	// Spread: the full angle of the cone that shots go in, in degrees, and what it's multiplied by

	public float HipSpread { get; set; }
	public float AimedSpread { get; set; }
	/// <summary>In place of <see cref="HipSpread"/> on a bipod. 0 for a gun without spreads of its own for that.</summary>
	public float BipodSpread { get; set; }
	public float BipodAimedSpread { get; set; }
	public float MoveSpreadScale { get; set; } = 1;
	public float SneakSpreadScale { get; set; } = 1;
	public float CrouchSpreadScale { get; set; } = 1;
	public float CrouchMoveSpreadScale { get; set; } = 1;
	/// <summary>In the air, added to a scale of 1 in proportion to the root of the vertical speed.</summary>
	public float JumpSpreadScale { get; set; } = 1;

	/// <summary>A gun starts in the first of its modes.</summary>
	public List<FireModes> Modes { get; set; } = [];
	/// <summary>Seconds between two shots, for the modes that don't fire at the gun's main rate.</summary>
	public Dictionary<FireModes, float> ModeIntervals { get; set; } = [];
	/// <summary>1 for a mode that isn't in here.</summary>
	public Dictionary<FireModes, float> ModeSpreadScales { get; set; } = [];

	/// <summary>The spread while the holder stands still, in degrees.</summary>
	/// <param name="aimFraction">How far the sights are up, from 0 at the hip to 1 at the eye.</param>
	internal float GetSpread( FireModes mode, float aimFraction, bool isBipodDown )
	{
		var (hip, aimed) = isBipodDown && BipodSpread > 0 ? (BipodSpread, BipodAimedSpread) : (HipSpread, AimedSpread);
		return MathX.Lerp( hip, aimed, aimFraction ) * ModeSpreadScales.GetValueOrDefault( mode, 1 );
	}

	// Recoil

	/// <summary>Degrees that a shot from the hip moves the view: x up, and y to a random side.</summary>
	public Vector2 HipRecoil { get; set; }
	public Vector2 AimedRecoil { get; set; }
	/// <summary>What <see cref="AimedRecoil"/> becomes over <see cref="RecoilRampTime"/> seconds of sustained fire.</summary>
	public Vector2 SustainedRecoil { get; set; }
	public float RecoilRampTime { get; set; }
	/// <summary>Range of random kicks to the view, in degrees, before <see cref="Firearm.RandomKick"/> lowers their yaw and roll.</summary>
	public Angles MinKick { get; set; }
	public Angles MaxKick { get; set; }
	public ViewShake Shake { get; set; }
	/// <summary>The farthest that sustained fire pushes the gun back in the view.</summary>
	public float MaxPushBack { get; set; }

	// Facts for the weapon's card, and its weight

	/// <summary>Name of the game's text for what the gun fires.</summary>
	public string Caliber { get; set; }
	/// <summary>Name of the game's text for the country that the weapon is from.</summary>
	public string Origin { get; set; }
	/// <summary>In kilograms.</summary>
	public float Mass { get; set; }
	/// <summary>As the script has it.</summary>
	public float BulletMass { get; set; }
	/// <summary>In meters per second.</summary>
	public float MuzzleVelocity { get; set; }

	// Damage

	/// <summary>Share of the weapon's damage that a hit does, by the name of the body part.</summary>
	public Dictionary<string, float> BodyDamageScales { get; set; } = [];
	public Dictionary<Materials, MaterialPenetration> Penetration { get; set; } = [];

	// Handling

	/// <summary>Rounds that stay in the chamber while the magazine is changed. A pair of guns has two.</summary>
	public int ChamberedRounds { get; set; }
	public bool HasBayonet { get; set; }
	public bool HasBipod { get; set; }
	/// <summary>Barrels of the special attack, or 1. Needs several pellets, more than one shell and a sound for it in the script.</summary>
	internal int Barrels => Bullets > 1 && ClipSize > 1 && Sounds.ContainsKey( "double_shot" ) ? ClipSize : 1;
	/// <summary>The game has a key for the special attack. Here it is use + attack2.</summary>
	internal bool HasSpecialAttack => HasBayonet || HasBipod || Barrels > 1;
	/// <summary>Distance to a wall at which the gun is drawn in. 0 for a gun that never is.</summary>
	public float NearWallDistance { get; set; }
	public OverheatSettings Overheating { get; set; }

	// Crosshair and sights

	/// <summary>In pixels of a screen with 480 lines.</summary>
	public float CrosshairGap { get; set; }
	/// <summary>What each shot adds to <see cref="CrosshairGap"/>.</summary>
	public float CrosshairGrowth { get; set; }
	/// <summary>How strongly the gun swings while its holder walks with the sights up.</summary>
	public float AimedBob { get; set; }
	/// <summary>Whether the world around a scope goes out of focus while the player looks through it.</summary>
	public bool BlursScope { get; set; }
	public bool CanAim { get; set; }
	/// <summary>Speed of the sights as a share of the usual one.</summary>
	public float AimSpeed { get; set; } = 1;
	/// <summary>Degrees that aiming adds to a field of view of 90. Negative values narrow it.</summary>
	public float AimedFovOffset { get; set; }
	/// <summary>Field of view through the scope at each zoom level, in degrees. Empty for a gun without a scope.</summary>
	public List<float> ScopeFovs { get; set; } = [];
	/// <summary>Size of the scope's lens as a share of the aimed view.</summary>
	public float ScopeSize { get; set; }

	// Offsets of the view model from where its animation has it

	public Vector3 HipOffset { get; set; }
	public Angles HipAngles { get; set; }
	public Vector3 AimedOffset { get; set; }
	public Angles AimedAngles { get; set; }

	// Particle effects, models and sounds of a shot. Null for none.

	public string Flash { get; set; }
	public string FlashSmoke { get; set; }
	public string AimedFlash { get; set; }
	public string AimedFlashSmoke { get; set; }
	/// <summary>Model of the casing that a shot ejects.</summary>
	public string Shell { get; set; }
	public string ShellSmoke { get; set; }
	public string ShellTrail { get; set; }
	public string ShellBounce { get; set; }
	/// <summary>Model that a reload ejects, such as an empty clip.</summary>
	public string EjectedClip { get; set; }
	/// <summary>Smoke that drifts off the muzzle after <see cref="BarrelSmokeShots"/> shots in quick succession.</summary>
	public string BarrelSmoke { get; set; }
	public int BarrelSmokeShots { get; set; }
	/// <summary>The bright tracer.</summary>
	public string Tracer { get; set; }
	public string FaintTracer { get; set; }
	public int FaintTracersPerBright { get; set; }
	/// <summary>One shot in this many has a tracer.</summary>
	public int TracerFrequency { get; set; }
	/// <summary>The light of the muzzle flash, or null for a gun without one.</summary>
	internal MuzzleLight.Settings MuzzleLightSettings { get; set; }

	// Appearance

	internal override string HandsFor( Model wearer ) => SoldierHands.FindArmsModel( wearer ) ?? SeparateHandsModel;

	/// <summary>Number of the skin of the weapon's models.</summary>
	public int Skin { get; set; }
	/// <summary>What the skins are called, for a weapon whose player can change the skin, or null.</summary>
	internal string[] SkinNames { get; set; }
	/// <summary>
	/// The choice for each bodygroup of the weapon's models, such as a scope taken off. Several weapons share one model and differ only in
	/// this. It isn't in the base's BodyGroups, because the shared code puts those of the first such weapon on every copy of the model.
	/// </summary>
	public Dictionary<string, int> Parts { get; set; } = [];

	// Grenades, launchers and blades

	/// <summary>At the center of the explosion.</summary>
	public float ExplosionDamage { get; set; }
	public float ExplosionRadius { get; set; }
	/// <summary>How much farther than <see cref="ExplosionRadius"/> the explosion ignites things. 0 if it doesn't.</summary>
	public float ExtraIgniteRadius { get; set; }
	/// <summary>Distance from the explosion's center at which things catch fire. 0 if they don't.</summary>
	internal float TotalIgniteRadius => ExtraIgniteRadius > 0 ? ExplosionRadius + ExtraIgniteRadius : 0;
	/// <summary>Shortest and longest time until a grenade goes off, in seconds.</summary>
	public Vector2 FuseTimeRange { get; set; }
	/// <summary>Muzzle velocity of a launcher's round, in meters per second.</summary>
	public float LaunchSpeed { get; set; }
	/// <summary>Seconds between two uses of the weapon's second attack or fire mode.</summary>
	public float AlternateDelay { get; set; }
	/// <summary>Of a blade's heavy swing.</summary>
	public float AlternateDamage { get; set; }
	public float MeleeRange { get; set; }
	/// <summary>Of a blade's heavy swing.</summary>
	public float AlternateRange { get; set; }
	/// <summary>Colors of a smoke grenade. If there are several, they are in the order of the model's skins.</summary>
	public List<Color> SmokeColors { get; set; } = [];

	/// <summary>The share of the weapon's damage that a hit does, by the tags of the hitbox.</summary>
	internal float GetBodyDamageScale( ITagSet part )
	{
		if ( part is null ) return 1;
		// Players' bodies have a tag for hands, which count as part of the arm.
		if ( part.Has( "hand" ) ) return BodyDamageScales.GetValueOrDefault( "arm", 1 );
		foreach ( var (name, scale) in BodyDamageScales )
			if ( part.Has( name ) || part.Has( $"left_{name}" ) || part.Has( $"right_{name}" ) ) return scale;
		return 1;
	}

	/// <summary>Sets the parts and the skin of a renderer with one of the weapon's models.</summary>
	/// <param name="skin">Null for the script's own.</param>
	internal void ApplyAppearance( SkinnedModelRenderer renderer, int? skin = null )
	{
		if ( renderer?.Model is null ) return;
		foreach ( var (part, choice) in Parts ) SetPart( renderer, part, choice );
		ApplySkin( renderer, skin ?? Skin );
	}

	/// <summary>Sets a bodygroup, if the model has it.</summary>
	internal static void SetPart( SkinnedModelRenderer renderer, string part, int choice )
	{
		if ( renderer.Model?.Parts.Get( part ) is not null ) renderer.SetBodyGroup( part, choice );
	}

	internal static void ApplySkin( SkinnedModelRenderer renderer, int skin )
	{
		var name = ModelSkins.NameOf( skin );
		// The first skin is the model's own, and only has to be set if another one was set before.
		for ( var i = 0; (skin > 0 || renderer.MaterialGroup is not null) && i < renderer.Model.MaterialGroupCount; i++ )
			if ( renderer.Model.GetMaterialGroupName( i ) == name ) renderer.MaterialGroup = name;
	}
}
