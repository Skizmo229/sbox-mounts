using System;

namespace Source1.Mcv;

/// <summary>
/// Blades, tools and fists: a quick swing on attack1 and a slower, harder one that reaches further on attack2. A knife's or a sword's
/// harder one is a stab, deadly in the back. A shovel's or a machete's is wound up while attack2 is held, and lands when it is let go.
/// The katana's quick swings come in threes, each its own way. The two knives made for it can be thrown, with the reload key.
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

	// The other hand waits for a fist that's drawn back.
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
			Hint.Explain( this, $"Press {Input.GetButtonOrigin( "reload" )?.ToUpperInvariant()} to throw knife" );
		}
	}

	protected override void OnHolstered()
	{
		_pace.Restore();
		_wound = null;
		_combo = 0;
		(_drawn, _leaves) = (null, null);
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

	// A blade has no muzzle, so anyone but a player swings it from the eyes.
	public override Transform GetMuzzleTransform() => Holder is Sandbox.Npcs.BaseNpc npc ? new( npc.EyePosition, npc.WorldRotation ) : base.GetMuzzleTransform();

	// Looking straight ahead, a soldier would swing over the head of anyone a little shorter.
	public override Ray AimRay => Holder is Soldier { Foe: { IsValid: true } foe } soldier
		? new( soldier.EyePosition, (Spot( soldier.EyePosition, foe ) - soldier.EyePosition).Normal ) : base.AimRay;

	/// <summary>The nearest part of someone below the top of their head.</summary>
	static Vector3 Spot( Vector3 eye, GameObject target )
	{
		var body = CombatNpc.Body( target );
		return body.ClosestPoint( eye.WithZ( Math.Min( eye.z, body.Maxs.z - body.Size.z * 0.2f ) ) );
	}

	/// <summary>Whether a quick swing from here would reach someone.</summary>
	internal bool Reaches( Soldier from, GameObject target ) =>
		Spot( from.EyePosition, target ).Distance( from.EyePosition ) < Reach( Script?.MeleeRange ?? 0 ) - 2;

	// Soldiers stop a little short of whoever they run up to, where the shortest blades wouldn't reach.
	const float SoldierReach = 16;
	float Reach( float range ) => (range > 0 ? range : Range) + (Holder is Soldier ? SoldierReach : 0);

	public override void PrimaryAttack()
	{
		if ( Kind == Kinds.Fists ) Punch( Punches.First );
		else Swing( false );
		if ( Holder is Soldier soldier ) soldier.Animation.Trigger( Soldier.SwingTrigger );
	}

	public override bool CanSecondaryAttack() => !IsDeploying && NextSecondaryFire <= 0 && NextPrimaryFire <= 0 && Script is { AlternateDamage: > 0 };
	public override bool HasSecondaryAmmo() => true;
	public override void SecondaryAttack()
	{
		if ( Kind == Kinds.Swung && HasOwner ) WindUp();
		else Swing( true );
	}

	enum Kinds { Other, Blade, Swung, Fists }

	/// <summary>Which of the game's own ways of hitting it has.</summary>
	Kinds Kind => Script?.ClassName?.ToLowerInvariant() switch
	{
		{ } name when name.Contains( "bayonet" ) || name.Contains( "katana" ) => Kinds.Blade,
		{ } name when name.Contains( "shovel" ) || name.Contains( "crowbar" ) || name.Contains( "sickle" ) || name.Contains( "m1942" ) => Kinds.Swung,
		{ } name when name.Contains( "fists" ) => Kinds.Fists,
		_ => Kinds.Other
	};

	internal bool WindsUp => Kind == Kinds.Swung;
	internal bool Stabs => Kind == Kinds.Blade;
	internal bool IsFists => Kind == Kinds.Fists;

	const float WindUpTime = 0.3f;
	TimeSince? _wound;
	bool _drawnBack;

	void WindUp()
	{
		if ( _wound.HasValue ) return;
		_wound = 0;
		_drawnBack = false;
		Pose( "ACT_VM_FISTS_CHARGE_START" );
	}

	void UpdateWindUp()
	{
		if ( _wound is not { } wound ) return;
		if ( !HasOwner || Owner.IsProxy || !IsActive )
		{
			_wound = null;
			return;
		}
		SetNextFire( 0.05f );
		if ( wound < WindUpTime ) return;
		if ( !Input.Down( "attack2" ) )
		{
			_wound = null;
			Swing( true );
		}
		else if ( !_drawnBack )
		{
			_drawnBack = true;
			Pose( "ACT_VM_FISTS_CHARGE_LOOP" );
		}
	}

	static bool _explained;
	bool LocalPlayer => HasOwner && !Owner.IsProxy;
	bool Has( string activity ) => Setup.ViewModel is { } model && WeaponViewModel.Clip( ModelSequences.Of( model ), activity ) is not null;

	/// <summary>Of all the blades with a clip for it, the game lets only these be thrown.</summary>
	internal bool CanThrow => Script?.ClassName?.ToLowerInvariant() is "weapon_ak47_bayonet" or "weapon_m7_bayonet";

	// A tap throws. Held this long it is drawn back first, and leaves when let go.
	const float HoldFor = 0.25f, DrawTime = 0.3f, TapLeaves = 0.16666f, HeldLeaves = 0.06666f;
	const float ThrowSpeed = 1000, ThrowLift = 100;
	TimeSince? _drawn;
	TimeUntil? _leaves;
	int _drawing;

	void UpdateThrow()
	{
		if ( !LocalPlayer || !IsActive || !CanThrow ) return;
		if ( _leaves is { } leaves )
		{
			SetNextFire( 0.4f );
			if ( leaves > 0 ) return;
			_leaves = null;
			Release( Owner.EyeTransform.ForwardRay.Forward );
			return;
		}
		if ( _drawn is not { } drawn )
		{
			if ( !Input.Pressed( "reload" ) || Input.Down( "use" ) || IsDeploying || NextPrimaryFire > 0 ) return;
			_drawn = 0;
			_drawing = 0;
			SetNextFire( 0.1f );
			return;
		}
		SetNextFire( 0.1f );
		if ( _drawing == 0 && Input.Down( "reload" ) )
		{
			if ( drawn < HoldFor ) return;
			_drawing = 1;
			Pose( "ACT_VM_THROW_START" );
			return;
		}
		if ( _drawing == 1 && drawn >= HoldFor + DrawTime )
		{
			_drawing = 2;
			Pose( "ACT_VM_THROW_LOOP" );
		}
		// Let go too soon, it is still drawn all the way back first.
		if ( Input.Down( "reload" ) || _drawing == 1 ) return;
		_drawn = null;
		var held = _drawing == 2;
		_leaves = held ? HeldLeaves : TapLeaves;
		Pose( held ? "ACT_VM_THROW_END" : "ACT_VM_THROW" );
	}

	Vector3? _thrown;

	/// <summary>The knife itself goes, for whoever finds it.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void Release( Vector3 forward )
	{
		if ( !CanThrow || !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		var thrower = Owner.GameObject;
		_thrown = forward.Normal * ThrowSpeed + Vector3.Up * ThrowLift + Owner.Velocity * 0.5f;
		var from = Owner.EyeTransform.Position + forward.Normal * 5;
		var mount = MountContent.OfWeapon( this );
		Inventory.Drop( this );
		if ( _thrown is not { } velocity || HasOwner )
		{
			_thrown = null;
			return;
		}
		_thrown = null;
		WorldPosition = from;
		WorldRotation = Rotation.LookAt( velocity );
		Transform.ClearInterpolation();
		if ( GetComponent<Rigidbody>( true ) is { } body )
		{
			body.EnhancedCcd = true;
			body.Velocity = velocity;
			body.AngularVelocity = WorldRotation.Right * -ThrownKnife.Tumble.DegreeToRadian();
		}
		GetOrAddComponent<ThrownKnife>().Begin( thrower, mount );
	}

	void Pose( string activity )
	{
		if ( Setup.ViewModel is { } model && WeaponViewModel.Clip( ModelSequences.Of( model ), activity ) is { } clip && WeaponModel is ViewModel view ) view.OnThrow( clip );
	}

	// The walk is in the viewmodel's own clips.
	internal override ViewModelMotion.Settings MotionSettings => base.MotionSettings with { BobCycle = 0 };

	readonly StrafeLean _lean = new();
	internal override global::Transform ViewModelOffset( ViewModel model ) => _lean.Offset( Owner );

	void Swing( bool hard )
	{
		if ( Script is not { } script ) return;
		var damage = hard ? script.AlternateDamage : Damage;
		var kind = Kind;
		var trace = Sweep( AimRay, Reach( hard ? script.AlternateRange : script.MeleeRange ) );
		var combo = NextInCombo( hard );
		var clip = combo is null ? Clip( hard, trace.Hit ) : WeaponViewModel.Clip( ModelSequences.Of( Setup.ViewModel ), combo );
		SetNextFire( kind switch
		{
			_ when combo is not null => _combo switch { 1 => 0.5f, 2 => 0.2f, _ => 0.4f },
			// The katana's stab takes as long as its clip.
			Kinds.Blade when hard && IsKatana && Setup.ViewModel is { } model && WeaponClips.Duration( model, clip ) is > 0 and var length => length,
			Kinds.Blade => (hard, trace.Hit) switch { (true, true) => 1.1f, (true, false) => 1, (false, true) => 0.5f, _ => 0.4f },
			Kinds.Swung when hard => 1,
			// A quick swing of these takes as long as its clip.
			Kinds.Swung when Setup.ViewModel is { } model && WeaponClips.Duration( model, clip ) is > 0 and var length => length,
			_ => hard ? PrimaryDelay * 2 : PrimaryDelay
		} );
		if ( hard != _hard ) ShowHard( hard );
		MeleeSwingEffects( trace.StartPosition, trace.EndPosition, alternate: false, playSound: true, clip: clip );
		if ( HasOwner ) KickView( Firearm.Jolt( script ) );
		if ( !trace.Hit ) return;
		damage = Strength( kind, hard, trace, damage );
		MeleeHit( trace, damage, damage * DamageForce.ImpulsePerDamage, (hard, Npcs.IsCharacter( trace.GameObject )) switch
		{
			(true, true) => "special1",
			(true, false) => "special2",
			(false, true) => "melee_hit",
			_ => "melee_hit_world"
		} );
	}

	bool IsKatana => Script?.ClassName?.Contains( "katana", StringComparison.OrdinalIgnoreCase ) == true;

	static readonly string[] Combo = ["ACT_VM_PRIMARYATTACK", "ACT_VM_SECONDARYATTACK", "ACT_VM_HITCENTER"];
	/// <summary>How many of the three have been swung.</summary>
	int _combo;
	TimeUntil _comboEnds;

	/// <summary>The katana's next quick swing. One that comes too late starts the three again, and so does a stab.</summary>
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

	/// <summary>A line first, then a body's width around it. Hitboxes tell a head from a limb.</summary>
	SceneTraceResult Sweep( Ray aim, float range )
	{
		var trace = Scene.Trace.Ray( aim, range ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( "trigger", "playercontroller" ).WithCollisionRules( "bullet" ).UseHitboxes();
		var line = trace.Run();
		if ( line.Hit ) return line;
		var wide = trace.Size( new BBox( new Vector3( -16, -16, -18 ), new Vector3( 16, 16, 18 ) ) ).Run();
		// Beside a wall the sweep begins inside it.
		if ( !wide.Hit || !wide.GameObject.IsValid() || (wide.StartedSolid && !Npcs.IsCharacter( wide.GameObject )) ) return line;
		return wide;
	}

	// How much more a run puts behind a punch or a shovel's or a machete's swing.
	const float RunFrom = 215, RunTo = 268.5f, RunBonus = 0.5f;
	float RunStrength => 1 + RunBonus * MathX.LerpInverse( Owner.Velocity.Length, RunFrom, RunTo );
	// The cosine of how squarely a stab must come from behind.
	const float Behind = 0.475f;

	/// <summary>What a hit does, by where it lands.</summary>
	float Strength( Kinds kind, bool hard, in SceneTraceResult hit, float damage )
	{
		if ( kind == Kinds.Other || !Npcs.IsCharacter( hit.GameObject ) ) return damage;
		var part = hit.Hitbox?.Tags;
		var head = part?.Has( "head" ) == true;
		var limb = part is not null && (part.Has( "arm" ) || part.Has( "leg" ) || part.Has( "hitgroup_4" ) || part.Has( "hitgroup_5" ) || part.Has( "hitgroup_6" ) || part.Has( "hitgroup_7" ));
		if ( kind == Kinds.Swung && HasOwner )
			damage *= RunStrength;
		else if ( kind == Kinds.Blade && hard )
		{
			if ( head ) return 150;
			var victim = hit.GameObject.GetComponentInParent<IDamageable>() as Component;
			var toward = (victim.WorldPosition - AimRay.Position).WithZ( 0 ).Normal;
			var facing = victim.GetComponent<PlayerController>() is { } player ? player.EyeAngles.WithPitch( 0 ).Forward : victim.WorldRotation.Forward;
			if ( toward.Dot( facing ) > Behind ) damage = IsKatana ? 190 : 180;
		}
		if ( head ) return hard ? damage + 150 : damage * 1.5f;
		return limb ? damage * 0.75f : damage;
	}

	bool _hard;

	/// <summary>Everyone sees a stab as one on the holder's body.</summary>
	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ShowHard( bool hard )
	{
		_hard = hard;
		HumanWeaponPose.Choose( this, Holder?.Renderer, hard );
	}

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

/// <summary>
/// A knife in the air. It hurts the first person it meets while it is still fast, more in the head and less in a limb, and falls at their feet.
/// </summary>
[Hide]
public sealed class ThrownKnife : Component
{
	/// <summary>Degrees it turns end over end each second.</summary>
	internal const float Tumble = 330;
	const float Fast = 400, Longest = 5, Past = 16;
	GameObject _thrower;
	string _mount;
	Vector3 _last, _speed;
	TimeSince _age;

	internal void Begin( GameObject thrower, string mount )
	{
		(_thrower, _mount, _last, _age) = (thrower, mount, WorldPosition, 0);
		_speed = GetComponent<Rigidbody>( true )?.Velocity ?? default;
		Enabled = true;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body || GetComponent<Weapon>() is not { HasOwner: false } || _age > Longest )
		{
			Destroy();
			return;
		}
		// By its speed a moment ago, and a little past where that took it: someone's outer shape may have turned the body away already.
		var (from, speed) = (_last, _speed);
		(_last, _speed) = (WorldPosition, body.Velocity);
		if ( speed.Length < Fast )
		{
			if ( _age > 0.2f ) Destroy();
			return;
		}
		var next = from + speed * Time.Delta;
		var trace = Scene.Trace.Ray( from, next ).Radius( 2 ).IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "projectile" );
		if ( _thrower.IsValid() ) trace = trace.IgnoreGameObjectHierarchy( _thrower );
		var hit = trace.FromTo( from, next + speed.Normal * Past ).WithoutTags( "trigger", "projectile", "playercontroller" ).WithCollisionRules( "bullet" ).UseHitboxes().Run();
		// Touching someone's outer shape is enough for the game, which takes that for the body.
		if ( !hit.Hit ) hit = trace.Run();
		if ( !hit.Hit || !Npcs.IsCharacter( hit.GameObject ) ) return;
		var part = hit.Hitbox?.Tags;
		var limb = part is not null && (part.Has( "hitgroup_4" ) || part.Has( "hitgroup_5" ) || part.Has( "hitgroup_6" ) || part.Has( "hitgroup_7" ));
		var damage = part?.Has( "head" ) == true ? 120 : limb ? 40 : 60;
		BaseCombatWeapon.ShootBullet( hit, damage, damage * DamageForce.ImpulsePerDamage, _thrower.IsValid() ? _thrower : null, GameObject, [DamageTags.Melee], false );
		Struck( hit.HitPosition, _mount );
		body.Velocity = Vector3.Zero;
		body.AngularVelocity = Vector3.Zero;
		WorldPosition = hit.HitPosition + hit.Normal * 4;
		Destroy();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Struck( Vector3 position, string mount )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( "Flesh.BulletImpact", mount ) is { } sound ) Sound.Play( sound, position );
	}
}
