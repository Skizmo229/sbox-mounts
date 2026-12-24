using System;

namespace Source1.Mcv;

/// <summary>
/// The script of a Military Conflict: Vietnam weapon. The shared weapon data has the values that every game's weapons have, and this class
/// adds the ones that only this game's scripts have. Distances are in units, which are inches.
/// </summary>
public sealed partial class ScriptWeapon : SourceModelWeaponData
{
	/// <summary>The full angle of the cone that shots go somewhere in from the hip, in degrees.</summary>
	public float Spread { get; set; }
	/// <summary>The full angle of the cone with the sights up, in degrees.</summary>
	public float AimedSpread { get; set; }
	/// <summary>The same two cones for a gun on its bipod. 0 for a gun that has none of its own.</summary>
	public float BipodSpread { get; set; }
	public float BipodAimedSpread { get; set; }
	/// <summary>What the cone is multiplied by while the holder walks, sneaks, crouches, walks crouched and is in the air.</summary>
	public float MoveSpread { get; set; } = 1;
	public float SneakSpread { get; set; } = 1;
	public float CrouchSpread { get; set; } = 1;
	public float CrouchMoveSpread { get; set; } = 1;
	public float JumpSpread { get; set; } = 1;

	/// <summary>The ways a gun can fire. It starts in the first one.</summary>
	public List<FireModes> Modes { get; set; } = [];
	/// <summary>Seconds between two shots in the modes that don't fire at the gun's main rate.</summary>
	public Dictionary<FireModes, float> ModeDelays { get; set; } = [];
	/// <summary>What the cone is multiplied by in each mode. 1 for a mode that isn't in here.</summary>
	public Dictionary<FireModes, float> ModeSpreads { get; set; } = [];

	/// <summary>The full angle of the cone that shots go somewhere in while the holder stands still, in degrees.</summary>
	/// <param name="mode">How the gun is set to fire.</param>
	/// <param name="aim">How far the sights are up, from 0 at the hip to 1 at the eye.</param>
	/// <param name="isRested">Whether the gun stands on its bipod.</param>
	internal float Cone( FireModes mode, float aim, bool isRested )
	{
		var (hip, aimed) = isRested && BipodSpread > 0 ? (BipodSpread, BipodAimedSpread) : (Spread, AimedSpread);
		return MathX.Lerp( hip, aimed, aim ) * ModeSpreads.GetValueOrDefault( mode, 1 );
	}

	/// <summary>
	/// Degrees that each shot slides the view: up, and to a random side. The first is for shots from the hip and the second for aimed
	/// shots.
	/// </summary>
	public Vector2 Slide { get; set; }
	public Vector2 AimedSlide { get; set; }
	/// <summary>
	/// What <see cref="AimedSlide"/> becomes while an automatic is fired without a break, after <see cref="SlideTime"/> seconds. The slide
	/// from the hip stays the same.
	/// </summary>
	public Vector2 HeldSlide { get; set; }
	public float SlideTime { get; set; }
	/// <summary>
	/// The lowest and the highest jolt that a shot can give the view, in degrees, before <see cref="Firearm.Jolt"/> lowers its sideways
	/// part and its tilt. Each shot picks one in between at random.
	/// </summary>
	public Angles KickMin { get; set; }
	public Angles KickMax { get; set; }
	/// <summary>How each shot shakes the view: the strength, the shakes a second and the seconds it lasts.</summary>
	public (float Scale, float Frequency, float Duration) Shake { get; set; }
	/// <summary>The most that firing on pushes the gun back in the view, in units.</summary>
	public float PushBack { get; set; }

	/// <summary>The names of the game's texts that say what the gun fires and which country it is from.</summary>
	public string Caliber { get; set; }
	public string Origin { get; set; }
	/// <summary>The weight of the weapon, in kilograms.</summary>
	public float Mass { get; set; }
	/// <summary>The weight of a bullet, as the script has it.</summary>
	public float BulletMass { get; set; }
	/// <summary>The speed of a bullet as it leaves the muzzle, in meters a second.</summary>
	public float MuzzleSpeed { get; set; }

	/// <summary>The share of the weapon's damage that a hit does to each part of the body.</summary>
	public Dictionary<string, float> BodyDamage { get; set; } = [];
	/// <summary>
	/// For each material, the thickness in units that a bullet gets through, and what its damage is divided by on the way.
	/// </summary>
	public Dictionary<Materials, (float Depth, float Divisor)> Penetration { get; set; } = [];
	/// <summary>The materials that scripts tell apart for bullets that go through walls.</summary>
	public enum Materials { Metal, Glass, Concrete, Wood, Other }

	/// <summary>
	/// How many rounds stay in the chamber while the magazine is changed, on top of what the magazine holds. A pair of guns has two.
	/// </summary>
	public int ChamberedRounds { get; set; }
	/// <summary>Whether the gun takes a bayonet.</summary>
	public bool HasBayonet { get; set; }
	/// <summary>Whether the gun has a bipod that its holder can set up.</summary>
	public bool HasBipod { get; set; }
	/// <summary>
	/// How many barrels the special attack fires at once. It is 1 for a gun without that attack. Guns with it fire several pellets, hold
	/// more than one shell and have a sound for it.
	/// </summary>
	internal int Barrels => Bullets > 1 && ClipSize > 1 && Sounds.ContainsKey( "double_shot" ) ? ClipSize : 1;
	/// <summary>Whether the gun has a special attack. The game has a key for it, and here it is use together with attack2.</summary>
	internal bool HasSpecial => HasBayonet || HasBipod || Barrels > 1;
	/// <summary>How close a wall has to be for the holder to draw the gun in, in units. 0 for a gun that is never drawn in.</summary>
	public float WallDistance { get; set; }
	/// <summary>
	/// How a gun overheats: the heat that each shot adds, the seconds for which the gun can't fire once the heat has reached 1, and the
	/// heat it loses a second.
	/// </summary>
	public (float Rate, float Duration, float Cooling) Heat { get; set; }

	/// <summary>The gap in the crosshair at rest, and how much each shot widens it, in pixels of a screen with 480 lines.</summary>
	public float CrosshairGap { get; set; }
	public float CrosshairGrowth { get; set; }
	/// <summary>How strongly the gun swings while its holder walks with the sights up.</summary>
	public float AimedBob { get; set; }
	/// <summary>Whether the world around a scope goes out of focus while the player looks through it.</summary>
	public bool BlursScope { get; set; }

	/// <summary>Whether the weapon has sights to look through.</summary>
	public bool CanAim { get; set; }
	/// <summary>How fast the sights go up and down, as a share of the usual speed.</summary>
	public float AimSpeed { get; set; } = 1;
	/// <summary>Degrees that aiming adds to the view's field of view of 90. A negative number narrows the view.</summary>
	public float AimedFov { get; set; }
	/// <summary>The field of view through the scope at each of its zoom levels, in degrees. Empty for a gun without a scope.</summary>
	public List<float> ScopeLevels { get; set; } = [];
	/// <summary>The size of the scope's lens, as a share of the aimed view.</summary>
	public float ScopeSize { get; set; }

	/// <summary>How far the script moves and turns the viewmodel from where its animation has it, from the hip and aimed.</summary>
	public Vector3 HipOffset { get; set; }
	public Angles HipAngles { get; set; }
	public Vector3 AimedOffset { get; set; }
	public Angles AimedAngles { get; set; }

	/// <summary>The particle effects of a shot at the muzzle, from the hip and aimed. Null for none.</summary>
	public string Flash { get; set; }
	public string FlashSmoke { get; set; }
	public string AimedFlash { get; set; }
	public string AimedFlashSmoke { get; set; }
	/// <summary>The model of the casing that a shot throws out, with its smoke, its trail and the sound of its bounce.</summary>
	public string Shell { get; set; }
	public string ShellSmoke { get; set; }
	public string ShellTrail { get; set; }
	public string ShellBounce { get; set; }
	/// <summary>The model that a reload throws out, such as an empty clip.</summary>
	public string EjectedClip { get; set; }
	/// <summary>The smoke that drifts off the muzzle after a number of shots in quick succession, and that number.</summary>
	public string AfterSmoke { get; set; }
	public int AfterSmokeShots { get; set; }
	/// <summary>
	/// The bright and the faint tracer. Only one shot in every <see cref="TracerFrequency"/> has a tracer, and of those one in
	/// <see cref="TracerVariety"/> + 1 has the bright one.
	/// </summary>
	public string Tracer { get; set; }
	public string FaintTracer { get; set; }
	public int TracerVariety { get; set; }
	public int TracerFrequency { get; set; }
	/// <summary>The light that the muzzle flash throws, or null for a gun that throws none.</summary>
	internal MuzzleLight.Settings Light { get; set; }

	internal override string HandsFor( Model wearer ) => SoldierHands.ArmsOf( wearer ) ?? SeparateHandsModel;

	/// <summary>The number of the skin that the weapon's models have.</summary>
	public int Skin { get; set; }
	/// <summary>
	/// What each skin of the weapon's model is called, for a weapon whose player can change the skin. Null where there is no choice.
	/// </summary>
	internal string[] SkinNames { get; set; }
	/// <summary>
	/// The choice for each part of the weapon's models, such as a scope taken off. Several weapons share one model and differ only in this.
	/// </summary>
	public Dictionary<string, int> Parts { get; set; } = [];

	/// <summary>The damage at the middle of the explosion, and how far the explosion reaches, in units.</summary>
	public float ExplosionDamage { get; set; }
	public float ExplosionRadius { get; set; }
	/// <summary>How much farther than the explosion it sets things on fire, in units. 0 if it doesn't.</summary>
	public float IgniteRadius { get; set; }
	/// <summary>How far from the middle of the explosion things catch fire, in units. 0 if they don't.</summary>
	internal float IgniteReach => IgniteRadius > 0 ? ExplosionRadius + IgniteRadius : 0;
	/// <summary>The shortest and the longest time until a grenade goes off, in seconds.</summary>
	public Vector2 Fuse { get; set; }
	/// <summary>The speed at which a launcher's round leaves the muzzle, in meters a second.</summary>
	public float LaunchSpeed { get; set; }
	/// <summary>Seconds between two shots or blows of the second way to use the weapon, and the damage of a blade's hard swing.</summary>
	public float AlternateDelay { get; set; }
	public float AlternateDamage { get; set; }
	/// <summary>How far a blade reaches with a quick and with a hard swing, in units.</summary>
	public float MeleeRange { get; set; }
	public float AlternateRange { get; set; }
	/// <summary>The colors of a smoke grenade's smoke. If there are several, they are in the order of the model's skins.</summary>
	public List<Color> SmokeColors { get; set; } = [];

	/// <summary>The share of the weapon's damage that a hit does, by the tags of the part of the body it hit.</summary>
	internal float HitScale( ITagSet part )
	{
		if ( part is null ) return 1;
		// The hands of a player's body have a tag of their own, and count as part of the arm.
		if ( part.Has( "hand" ) ) return BodyDamage.GetValueOrDefault( "arm", 1 );
		foreach ( var (name, scale) in BodyDamage )
			if ( part.Has( name ) || part.Has( $"left_{name}" ) || part.Has( $"right_{name}" ) ) return scale;
		return 1;
	}

	/// <summary>Sets the parts and the skin of a model to those of this weapon.</summary>
	/// <param name="renderer">The renderer with one of the weapon's models.</param>
	/// <param name="skin">The skin that the player chose. Null for the weapon's own.</param>
	internal void Dress( SkinnedModelRenderer renderer, int? skin = null )
	{
		if ( renderer?.Model is not { } model ) return;
		foreach ( var (part, choice) in Parts )
			if ( model.Parts.Get( part ) is not null ) renderer.SetBodyGroup( part, choice );
		DressSkin( renderer, skin ?? Skin );
	}

	/// <summary>Sets the skin of a model by its number.</summary>
	internal static void DressSkin( SkinnedModelRenderer renderer, int skin )
	{
		var name = $"Skin {skin}";
		// The first skin is the model's own. It only has to be asked for if another skin has been set before.
		for ( var i = 0; (skin > 0 || renderer.MaterialGroup is not null) && i < renderer.Model.MaterialGroupCount; i++ )
			if ( renderer.Model.GetMaterialGroupName( i ) == name ) renderer.MaterialGroup = name;
	}
}

/// <summary>A weapon whose player can change the skin of its model. The smoke grenades and a few guns can.</summary>
interface ISkinChoice
{
	/// <summary>The number of the skin that the weapon has now.</summary>
	int ChosenSkin { get; }
}

/// <summary>The ways a gun can fire while the trigger is held.</summary>
public enum FireModes { Auto, Semi, Burst, Slow, Fast, SingleAction, DoubleAction, Fanning }
