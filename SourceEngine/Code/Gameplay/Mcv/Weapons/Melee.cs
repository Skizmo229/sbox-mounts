using System;

namespace Source1.Mcv;

/// <summary>
/// Blades, tools and fists. Attack1 is a quick swing, and attack2 a slower, harder one that reaches further. With a bayonet or a katana the
/// hard one is a stab, which is deadly in the back. With a shovel or a machete the player winds up while they hold attack2, and strikes
/// when they let go. The katana's quick swings come in threes, each in its own direction. The two knives that are made for it can be
/// thrown, with the reload key.
/// </summary>
public sealed partial class Melee : MeleeWeapon
{
	readonly WorldDress _dress = new();
	readonly Pace _pace = new();
	ScriptWeapon Script => Setup.Data as ScriptWeapon;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_dress.Update( this );
		_pace.Update( this );
		UpdateWindUp();
		UpdateThrow();
		UpdatePunch();
		_firstDraw.Update( this );
		if ( LocalPlayer && IsActive && Script is { } script ) _lean.Update( Owner, script.Mass, false );
	}

	public override bool CanPrimaryAttack() => !IsDeploying && base.CanPrimaryAttack();

	protected override void OnControl()
	{
		if ( Kind == Kinds.Fists && LocalPlayer ) UpdateFists();
		base.OnControl();
	}

	// With a fist drawn back, the other hand doesn't punch.
	protected override bool WantsPrimaryAttack() => _fistHeld is null && base.WantsPrimaryAttack();

	readonly FirstDraw _firstDraw = new();
	internal bool DrawsFirst => _firstDraw.Plays;
	internal override string SelectDrawClip() => _firstDraw.Clip( this );

	protected override void OnEquipped()
	{
		_firstDraw.Begin( this );
		base.OnEquipped();
		Foley.Heard( this, "player_deploy" );
		if ( LocalPlayer && CanThrow && !_explained )
		{
			_explained = true;
			WeaponCards.Explain( this, $"Press {WeaponKeys.KeyName( "reload" )} to throw knife" );
		}
	}

	protected override void OnHolstered()
	{
		_pace.Restore();
		_sinceWindUp = null;
		_combo = 0;
		(_sinceReload, _leaves) = (null, null);
		ReleaseFists();
		_lean.Stop();
		HumanWeaponPose.Choose( this, Holder?.Renderer, _hard = false );
		Foley.Heard( this, "player_holster" );
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		_pace.Restore();
		base.OnDisabled();
	}

	// Blades have no muzzle to strike from, so an NPC strikes from the eyes.
	public override Transform GetMuzzleTransform() =>
		Holder is Sandbox.Npcs.BaseNpc npc ? new( npc.EyePosition, npc.WorldRotation ) : base.GetMuzzleTransform();

	// If a soldier struck straight ahead, they would miss anyone a little shorter. So they strike at the nearest part of their enemy.
	public override Ray AimRay => Holder is IFighter { Foe: { IsValid: true } foe } soldier
		? new( soldier.EyePosition, (Spot( soldier.EyePosition, foe ) - soldier.EyePosition).Normal ) : base.AimRay;

	/// <summary>The point of someone's body that is nearest to an eye, but not in the top fifth of the body.</summary>
	static Vector3 Spot( Vector3 eye, GameObject target )
	{
		var body = CombatNpc.Body( target );
		return body.ClosestPoint( eye.WithZ( Math.Min( eye.z, body.Maxs.z - body.Size.z * 0.2f ) ) );
	}

	/// <summary>Whether a quick swing from an eye would reach someone.</summary>
	internal bool Reaches( Vector3 eye, GameObject target ) =>
		Spot( eye, target ).Distance( eye ) < Reach( Script?.MeleeRange ?? 0 ) - 2;

	/// <summary>
	/// How much farther a soldier's weapon reaches, in units. Soldiers stop a little short of whoever they run up to, where the shortest
	/// blades wouldn't reach.
	/// </summary>
	const float SoldierReach = 16;

	/// <summary>How far a swing reaches, in units. A script without a reach leaves it to the shared code.</summary>
	/// <param name="range">The reach in the weapon's script.</param>
	float Reach( float range ) => (range > 0 ? range : Range) + (Holder is IFighter ? SoldierReach : 0);

	public override void PrimaryAttack()
	{
		if ( Kind == Kinds.Fists ) Punch( Punches.First );
		else Swing( false );
		(Holder as IFighter)?.Swing();
	}

	public override bool CanSecondaryAttack() =>
		!IsDeploying && NextSecondaryFire <= 0 && NextPrimaryFire <= 0 && Script is { AlternateDamage: > 0 };
	public override bool HasSecondaryAmmo() => true;
	public override void SecondaryAttack()
	{
		if ( Kind == Kinds.Swung && HasOwner ) WindUp();
		else Swing( true );
	}

	/// <summary>
	/// The ways of fighting that the game has. Blades stab with attack2, swung tools are wound up, and fists punch. Anything else has a
	/// hard swing.
	/// </summary>
	enum Kinds { Other, Blade, Swung, Fists }

	/// <summary>The way of fighting with this weapon.</summary>
	Kinds Kind => Script?.ClassName?.ToLowerInvariant() switch
	{
		{ } name when name.Contains( "bayonet" ) || name.Contains( "katana" ) => Kinds.Blade,
		{ } name when name.Contains( "shovel" ) || name.Contains( "crowbar" )
			|| name.Contains( "sickle" ) || name.Contains( "m1942" ) => Kinds.Swung,
		{ } name when name.Contains( "fists" ) => Kinds.Fists,
		_ => Kinds.Other
	};

	internal bool WindsUp => Kind == Kinds.Swung;
	internal bool Stabs => Kind == Kinds.Blade;
	internal bool IsFists => Kind == Kinds.Fists;

	/// <summary>Seconds that it takes to draw the weapon back for a hard swing.</summary>
	const float WindUpTime = 0.3f;
	/// <summary>The time since the player began to wind up, or null while they don't.</summary>
	TimeSince? _sinceWindUp;
	/// <summary>Whether the weapon is all the way back.</summary>
	bool _drawnBack;

	/// <summary>Begins to draw the weapon back for a hard swing.</summary>
	void WindUp()
	{
		if ( _sinceWindUp.HasValue ) return;
		_sinceWindUp = 0;
		_drawnBack = false;
		Pose( "ACT_VM_FISTS_CHARGE_START" );
	}

	/// <summary>Runs each frame: swings once the weapon is all the way back and the player has let go of attack2.</summary>
	void UpdateWindUp()
	{
		if ( _sinceWindUp is not { } held ) return;
		if ( !HasOwner || Owner.IsProxy || !IsActive )
		{
			_sinceWindUp = null;
			return;
		}
		SetNextFire( 0.05f );
		if ( held < WindUpTime ) return;
		if ( !Input.Down( "attack2" ) )
		{
			_sinceWindUp = null;
			Swing( true );
		}
		else if ( !_drawnBack )
		{
			_drawnBack = true;
			Pose( "ACT_VM_FISTS_CHARGE_LOOP" );
		}
	}

	/// <summary>Whether this player has been told that a knife can be thrown.</summary>
	static bool _explained;
	bool LocalPlayer => HasOwner && !Owner.IsProxy;


	/// <summary>Plays the clip for an activity in the holder's view, if the viewmodel has one.</summary>
	void Pose( string activity )
	{
		if ( WeaponViewModel.Clip( this, activity ) is { } clip && WeaponModel is ViewModel view ) view.OnThrow( clip );
	}

	// The viewmodel's own clips show the weapon swinging with each step, so the shared code adds no bob.
	internal override ViewModelMotion.Settings MotionSettings => base.MotionSettings with { BobCycle = 0 };

	readonly StrafeLean _lean = new();
	internal override global::Transform ViewModelOffset( ViewModel model ) => _lean.Offset( Owner );

	/// <summary>Swings or stabs, and hurts what is in the way.</summary>
	/// <param name="hard">Whether it's the hard swing or stab of attack2.</param>
	void Swing( bool hard )
	{
		if ( Script is not { } script ) return;
		var damage = hard ? script.AlternateDamage : Damage;
		var kind = Kind;
		var trace = Sweep( AimRay, Reach( hard ? script.AlternateRange : script.MeleeRange ) );
		var combo = NextInCombo( hard );
		var clip = combo is null ? Clip( hard, trace.Hit ) : WeaponViewModel.Clip( ModelSequences.Of( Setup.ViewModel ), combo );
		SetNextFire( Pause( kind, hard, trace.Hit, combo is not null, clip ) );
		if ( hard != _hard ) ShowHard( hard );
		MeleeSwingEffects( trace.StartPosition, trace.EndPosition, alternate: false, playSound: true, clip: clip );
		if ( HasOwner ) KickView( Firearm.Jolt( script ) );
		if ( !trace.Hit ) return;
		damage = Strength( kind, hard, trace, damage );
		MeleeHit( trace, damage, damage * DamageForce.ImpulsePerDamage, HitSound( hard, trace.GameObject ) );
	}

	/// <summary>Seconds from a swing until the next one can start.</summary>
	float Pause( Kinds kind, bool hard, bool hit, bool isInCombo, string clip )
	{
		if ( isInCombo ) return _combo switch { 1 => 0.5f, 2 => 0.2f, _ => 0.4f };

		// The katana's stab takes as long as its clip, and so do the quick swings of the weapons that are wound up.
		var lastsClip = kind == Kinds.Blade ? hard && IsKatana : kind == Kinds.Swung && !hard;
		if ( lastsClip && Setup.ViewModel is { } model && WeaponClips.Duration( model, clip ) is > 0 and var length ) return length;

		return kind switch
		{
			Kinds.Blade => (hard, hit) switch { (true, true) => 1.1f, (true, false) => 1, (false, true) => 0.5f, _ => 0.4f },
			Kinds.Swung when hard => 1,
			_ => hard ? PrimaryDelay * 2 : PrimaryDelay
		};
	}

	/// <summary>The name in the weapon's script of the sound of a hit, on a person or on anything else.</summary>
	static string HitSound( bool hard, GameObject target ) => (hard, Npcs.IsCharacter( target )) switch
	{
		(true, true) => "special1",
		(true, false) => "special2",
		(false, true) => "melee_hit",
		_ => "melee_hit_world"
	};

	bool IsKatana => Script?.ClassName?.Contains( "katana", StringComparison.OrdinalIgnoreCase ) == true;

	/// <summary>The activities of the katana's three quick swings, in their order.</summary>
	static readonly string[] Combo = ["ACT_VM_PRIMARYATTACK", "ACT_VM_SECONDARYATTACK", "ACT_VM_HITCENTER"];
	/// <summary>How many of the three have been swung.</summary>
	int _combo;
	/// <summary>When it's too late to go on with the three.</summary>
	TimeUntil _comboEnds;

	/// <summary>
	/// The activity of the katana's next quick swing, or null for a stab or another weapon. If the player waits too long or stabs, the
	/// three swings start again.
	/// </summary>
	string NextInCombo( bool hard )
	{
		if ( hard || !HasOwner || Setup.ViewModel is null || !IsKatana )
		{
			_combo = 0;
			return null;
		}
		if ( _combo >= Combo.Length || _comboEnds <= 0 ) _combo = 0;
		_comboEnds = _combo == 0 ? 1 : 0.5f;
		return Combo[_combo++];
	}

	/// <summary>
	/// What a swing hits: first along a line, and if there is nothing, within the width of a body around it. The line meets hitboxes, which
	/// tell a head from a limb.
	/// </summary>
	SceneTraceResult Sweep( Ray aim, float range )
	{
		var trace = Scene.Trace.Ray( aim, range ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).AsBullet();
		var line = trace.Run();
		if ( line.Hit ) return line;
		var wide = trace.Size( new BBox( new Vector3( -16, -16, -18 ), new Vector3( 16, 16, 18 ) ) ).Run();
		// Beside a wall, the wide trace starts inside the wall. That doesn't count as a hit.
		if ( !wide.Hit || !wide.GameObject.IsValid() ) return line;
		if ( wide.StartedSolid && !Npcs.IsCharacter( wide.GameObject ) ) return line;
		return wide;
	}

	/// <summary>
	/// The speeds between which running makes a punch or a swing of a wound-up weapon harder, in units a second, and the share it adds at
	/// the most.
	/// </summary>
	const float RunFrom = 215, RunTo = 268.5f, RunBonus = 0.5f;
	float RunStrength => 1 + RunBonus * MathX.LerpInverse( Owner.Velocity.Length, RunFrom, RunTo );
	/// <summary>
	/// How far from behind a stab has to come to be deadly. It is the least cosine of the angle between the way from the attacker to the
	/// victim and the way the victim looks.
	/// </summary>
	const float Behind = 0.475f;

	/// <summary>The damage of a hit, by the weapon and by the part of the body it lands on.</summary>
	/// <param name="kind">The way of fighting.</param>
	/// <param name="hard">Whether it's a hard swing or a stab.</param>
	/// <param name="hit">Where it lands.</param>
	/// <param name="damage">The damage in the weapon's script.</param>
	float Strength( Kinds kind, bool hard, in SceneTraceResult hit, float damage )
	{
		if ( kind == Kinds.Other || !Npcs.IsCharacter( hit.GameObject ) ) return damage;
		var part = hit.Hitbox?.Tags;
		var head = part?.Has( "head" ) == true;
		var limb = part is not null && IsLimb( part );
		if ( kind == Kinds.Swung && HasOwner )
			damage *= RunStrength;
		else if ( kind == Kinds.Blade && hard )
		{
			if ( head ) return 150;
			var victim = hit.GameObject.GetComponentInParent<IDamageable>() as Component;
			var toward = (victim.WorldPosition - AimRay.Position).WithZ( 0 ).Normal;
			var facing = victim.GetComponent<PlayerController>() is { } player
				? player.EyeAngles.WithPitch( 0 ).Forward : victim.WorldRotation.Forward;
			if ( toward.Dot( facing ) > Behind ) damage = IsKatana ? 190 : 180;
		}
		if ( head ) return hard ? damage + 150 : damage * 1.5f;
		return limb ? damage * 0.75f : damage;
	}

	/// <summary>
	/// Whether a part of a body is an arm or a leg. The bodies of s&amp;box name their hitboxes. Those of Source have numbers: 4 and 5 for the
	/// arms, 6 and 7 for the legs.
	/// </summary>
	internal static bool IsLimb( ITagSet part ) => part.Has( "arm" ) || part.Has( "hand" ) || part.Has( "leg" )
		|| part.Has( "hitgroup_4" ) || part.Has( "hitgroup_5" ) || part.Has( "hitgroup_6" ) || part.Has( "hitgroup_7" );

	/// <summary>Whether the holder's body is set to show a hard swing for the next attack.</summary>
	bool _hard;

	/// <summary>Has everyone see the next attack on the holder's body as a stab, or as a quick swing again.</summary>
	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ShowHard( bool hard )
	{
		_hard = hard;
		HumanWeaponPose.Choose( this, Holder?.Renderer, hard );
	}

	/// <summary>The viewmodel's clip for a swing, or null if it has none. If the first choice is missing, the next one is taken.</summary>
	string Clip( bool hard, bool hit )
	{
		if ( Setup.ViewModel is not { } model ) return null;
		var sequences = ModelSequences.Of( model );
		string[] activities = (hard, hit) switch
		{
			(true, _) when Kind == Kinds.Swung => ["ACT_VM_FISTS_CHARGE_END", "ACT_VM_SLASH"],
			(true, _) => ["ACT_VM_STAB", "ACT_VM_SECONDARYATTACK", "ACT_VM_SLASH"],
			(false, true) => ["ACT_VM_SLASH", "ACT_VM_HITCENTER", "ACT_VM_PRIMARYATTACK"],
			_ => ["ACT_VM_MISSCENTER", "ACT_VM_MISSCENTER1", "ACT_VM_PRIMARYATTACK"]
		};
		return activities.Select( activity => WeaponViewModel.Clip( sequences, activity ) ).FirstOrDefault( clip => clip is not null );
	}
}
