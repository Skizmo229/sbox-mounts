using System;

namespace Source1.Mcv;

/// <summary>
/// Blades, tools and fists. Attack1 is a quick swing, attack2 a slow and heavy one with more reach. What the heavy one is depends on the
/// weapon's <see cref="Kinds"/>. The katana's quick swings form a combo of three, and two knives can be thrown.
/// </summary>
public sealed partial class Melee : MeleeWeapon
{
	/// <summary>
	/// How a weapon's heavy attack works. Blades (bayonets, katana) stab, which is deadly in the back. Tools (shovel, crowbar, sickle,
	/// machete) wind up while attack2 is held. Fists have punches of their own. The rest swing harder.
	/// </summary>
	enum Kinds { Other, Blade, Tool, Fists }

	/// <summary>Soldiers stop a little short of whoever they run up to, out of reach of the shortest blades.</summary>
	const float NpcExtraReach = 16;
	/// <summary>Seconds until a tool is all the way back.</summary>
	const float WindUpTime = 0.3f;

	readonly WorldModelAppearance _worldAppearance = new();
	readonly MovementSlowdown _slowdown = new();
	readonly FirstDraw _firstDraw = new();
	readonly StrafeLean _lean = new();
	/// <summary>Null while the player isn't winding up.</summary>
	TimeSince? _sinceWindUp;
	/// <summary>Whether the animation of holding the tool back has started.</summary>
	bool _isWoundUp;
	static bool _throwExplained;

	WeaponScriptData Script => Setup.Data as WeaponScriptData;
	bool IsLocalPlayer => HasOwner && !Owner.IsProxy;

	Kinds Kind => Script?.RulesName?.ToLowerInvariant() switch
	{
		{ } name when name.Contains( "bayonet" ) || name.Contains( "katana" ) => Kinds.Blade,
		{ } name when name.Contains( "shovel" ) || name.Contains( "crowbar" )
			|| name.Contains( "sickle" ) || name.Contains( "m1942" ) => Kinds.Tool,
		{ } name when name.Contains( "fists" ) => Kinds.Fists,
		_ => Kinds.Other
	};

	internal bool WindsUp => Kind == Kinds.Tool;
	internal bool Stabs => Kind == Kinds.Blade;
	internal bool IsFists => Kind == Kinds.Fists;
	internal bool PlaysFirstDraw => _firstDraw.IsPlaying;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_worldAppearance.Update( this );
		_slowdown.Update( this );
		UpdateWindUp();
		UpdateThrow();
		UpdatePunchSound();
		_firstDraw.Update( this );
		if ( IsLocalPlayer && IsActive && Script is { } script ) _lean.Update( Owner, script.Mass, false );
	}

	protected override void OnControl()
	{
		if ( Kind == Kinds.Fists && IsLocalPlayer ) UpdateFists();
		base.OnControl();
	}

	protected override void OnEquipped()
	{
		_firstDraw.Begin( this );
		base.OnEquipped();
		Foley.PlayForOthers( this, "player_deploy" );
		if ( IsLocalPlayer && CanThrow && !_throwExplained )
		{
			_throwExplained = true;
			WeaponCardSystem.ShowKeyHint( this, $"Press {WeaponKeys.KeyName( "reload" )} to throw knife" );
		}
	}

	protected override void OnHolstered()
	{
		_slowdown.Restore();
		_sinceWindUp = null;
		_comboCount = 0;
		(_sinceThrowPressed, _knifeRelease) = (null, null);
		ResetFists();
		_lean.Reset();
		HumanWeaponPose.SelectAttack( this, Holder?.Renderer, _showsHeavySwing = false );
		Foley.PlayForOthers( this, "player_holster" );
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		_slowdown.Restore();
		base.OnDisabled();
	}

	internal override string SelectDrawClip() => _firstDraw.SelectClip( this );

	// The viewmodels' own animations sway with each step, so the shared code's bob is off.
	internal override ViewModelMotion.Settings MotionSettings => base.MotionSettings with { BobCycle = 0 };
	internal override global::Transform ViewModelOffset( ViewModel model ) => _lean.ComputeOffset( Owner );

	public override bool CanPrimaryAttack() => !IsDeploying && base.CanPrimaryAttack();

	// The other hand rests while attack2 is held.
	protected override bool WantsPrimaryAttack() => _sinceFistHeld is null && base.WantsPrimaryAttack();

	public override void PrimaryAttack()
	{
		if ( Kind == Kinds.Fists ) Punch( Punches.Primary );
		else Swing( false );
		(Holder as ISoldier)?.PlaySwing();
	}

	public override bool CanSecondaryAttack() =>
		!IsDeploying && NextSecondaryFire <= 0 && NextPrimaryFire <= 0 && Script is { AlternateDamage: > 0 };
	public override bool HasSecondaryAmmo() => true;

	public override void SecondaryAttack()
	{
		if ( Kind == Kinds.Tool && HasOwner ) BeginWindUp();
		else Swing( true );
	}

	// Blades have no muzzle, so NPCs strike from the eyes.
	public override Transform GetMuzzleTransform() =>
		Holder is Sandbox.Npcs.BaseNpc npc ? new( npc.EyePosition, npc.WorldRotation ) : base.GetMuzzleTransform();

	// A swing straight ahead would miss anyone a little shorter, so soldiers aim at the nearest part of their enemy.
	public override Ray AimRay => Holder is ISoldier { MeleeTarget: { IsValid: true } foe } soldier
		? new( soldier.EyePosition, (NearestBodyPoint( soldier.EyePosition, foe ) - soldier.EyePosition).Normal ) : base.AimRay;

	/// <summary>The point of a body nearest to an eye, leaving out the top fifth of the body.</summary>
	static Vector3 NearestBodyPoint( Vector3 eye, GameObject target )
	{
		var body = CombatNpc.Body( target );
		return body.ClosestPoint( eye.WithZ( Math.Min( eye.z, body.Maxs.z - body.Size.z * 0.2f ) ) );
	}

	/// <summary>Whether a quick swing would hit someone.</summary>
	internal bool CanReach( Vector3 eye, GameObject target ) =>
		NearestBodyPoint( eye, target ).Distance( eye ) < GetReach( Script?.MeleeRange ?? 0 ) - 2;

	/// <param name="scriptRange">The reach in the weapon's script. 0 falls back to that of the shared code.</param>
	float GetReach( float scriptRange ) => (scriptRange > 0 ? scriptRange : Range) + (Holder is ISoldier ? NpcExtraReach : 0);

	void BeginWindUp()
	{
		if ( _sinceWindUp.HasValue ) return;
		_sinceWindUp = 0;
		_isWoundUp = false;
		PlayActivity( "ACT_VM_FISTS_CHARGE_START" );
	}

	/// <summary>Swings once the tool is all the way back and attack2 has been let go.</summary>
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
		else if ( !_isWoundUp )
		{
			_isWoundUp = true;
			PlayActivity( "ACT_VM_FISTS_CHARGE_LOOP" );
		}
	}

	/// <summary>Plays an activity's animation in the holder's view, if the viewmodel has one.</summary>
	void PlayActivity( string activity )
	{
		if ( WeaponViewModel.FindClip( this, activity ) is { } clip && WeaponModel is ViewModel view ) view.OnThrow( clip );
	}
}
