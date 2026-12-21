using System;

namespace Source1.Mcv;

/// <summary>
/// What a gun's holder does with it besides shooting: changing how it fires, bashing, and the special attack, which fixes a
/// bayonet, stands it on its bipod, fires both barrels or takes up the launcher under the barrel. The game has a key for each.
/// Here they're use held with reload, attack1 and attack2. A rifle grenade is mounted with reload, after the fire modes,
/// because attack2 is the bayonet's on the rifles that take one.
/// </summary>
public partial class Firearm
{
	/// <summary>Which of the script's fire modes is set.</summary>
	[Sync] public int ModeIndex { get; set; }
	[Sync] public bool BayonetFixed { get; set; }
	[Sync] public bool BipodDown { get; set; }

	// The hands are busy until then.
	TimeUntil _occupied;
	bool Occupied => _occupied > 0;
	bool _bashHeld, _contextHeld, _reloadHeld, _useAlone, _zoomTapped;

	internal FireModes Mode => Script is { Modes: { Count: > 0 } modes } ? modes[ModeIndex % modes.Count] : FireModes.Semi;

	bool? _underbarrel;
	bool Underbarrel => GrenadeMode && GrenadeClips == WeaponViewModel.ClipSets.Underbarrel
		|| (_underbarrel ??= ViewModelPrefab?.GetComponentInChildren<WeaponViewModel>( true ) is { ClipSet: WeaponViewModel.ClipSets.Underbarrel });

	/// <summary>The viewmodel's clip for an action, whether or not it's the view that's shown.</summary>
	internal string Clip( string activity ) => Setup.ViewModel is { } model ? WeaponViewModel.Clip( ModelSequences.Of( model ), Underbarrel ? activity + "_GL" : activity ) : null;

	/// <summary>Plays an action that keeps the hands busy for as long as its clip, or for a moment without one.</summary>
	private protected float Act( string clip, float share = 1 )
	{
		var duration = clip is null ? 0 : WeaponClips.Duration( Setup.ViewModel, clip );
		if ( duration > 0 ) (WeaponModel as ViewModel)?.OnThrow( clip );
		else duration = 0.5f;
		_occupied = duration * share;
		return duration;
	}

	protected override void OnControl()
	{
		if ( LocalPlayer && Script is { } script ) Handle( script );
		base.OnControl();
	}

	void Handle( ScriptWeapon script )
	{
		_bashHeld &= Input.Down( "attack1" );
		_contextHeld &= Input.Down( "attack2" );
		_reloadHeld = Input.Down( "reload" ) && (_reloadHeld || IsReloading);
		if ( Input.Pressed( "use" ) ) _useAlone = !Owner.Hovered.IsValid();
		if ( Input.Released( "use" ) ) _zoomTapped = _useAlone;
		if ( !Input.Down( "use" ) || IsDeploying ) return;

		if ( Input.Pressed( "attack1" ) && Clip( "ACT_VM_BASH" ) is { } bash )
		{
			_bashHeld = true;
			_useAlone = false;
			if ( _nextBash <= 0 && !(Occupied && !IsReloading) ) Bash( bash );
		}
		else if ( Input.Pressed( "attack2" ) && HasSpecialKey( script ) )
		{
			_contextHeld = true;
			_useAlone = false;
			if ( Occupied || IsReloading ) return;
			if ( HasLauncher ) SwitchGrenade();
			else if ( script.Barrels > 1 ) FireBarrels( script );
			else if ( GrenadeMode ) Hint.Show( Scene, "Take the rifle grenade off first" );
			else if ( script.HasSpecial ) UseAttachment( script );
			else NextSkin( script );
		}
		else if ( Input.Pressed( "reload" ) && HasChoices )
		{
			_useAlone = false;
			_reloadHeld = true;
			if ( !Occupied && !IsReloading && NextPrimaryFire <= 0 ) Choose();
		}
	}

	bool HasLauncher => GrenadeScript is not null && GrenadeClips == WeaponViewModel.ClipSets.Underbarrel;
	/// <summary>Whether it does something with use and attack2.</summary>
	bool HasSpecialKey( ScriptWeapon script ) => script.HasSpecial || HasLauncher || HasSkins;
	/// <summary>Whether use and reload changes something.</summary>
	protected virtual bool HasChoices => Script is { Modes.Count: > 1 } || GrenadeScript is not null;
	/// <summary>What use and reload does: the next fire mode, then the grenade, then round again.</summary>
	protected virtual void Choose()
	{
		var script = Script;
		if ( GrenadeMode )
		{
			ModeIndex = 0;
			SwitchGrenade();
		}
		else if ( GrenadeScript is not null && (script.Modes.Count < 2 || ModeIndex % script.Modes.Count == script.Modes.Count - 1)
			// A rifle grenade goes on where the bayonet does.
			&& (HasLauncher || !BayonetFixed) )
			SwitchGrenade();
		else if ( script.Modes.Count > 1 ) NextMode( script );
		else Hint.Show( Scene, "Take the bayonet off first" );
	}

	/// <summary>Whether use was pressed and let go by itself, which changes a scope's zoom.</summary>
	internal bool TakeZoomTap()
	{
		var tapped = _zoomTapped;
		_zoomTapped = false;
		return tapped;
	}

	static string Key( string action ) => Input.GetButtonOrigin( action )?.ToUpperInvariant();
	static readonly HashSet<string> _explained = [];

	/// <summary>What use and reload changes on a weapon that isn't a gun.</summary>
	protected virtual string OwnChoice => null;

	/// <summary>Tells the player which keys this gun adds, once for each set of them.</summary>
	void Explain( ScriptWeapon script )
	{
		var actions = new List<string>();
		var rifleGrenade = GrenadeScript is not null && !HasLauncher;
		if ( script.Modes.Count > 1 || rifleGrenade ) actions.Add( $"{Key( "reload" )} {(!rifleGrenade ? "fire mode" : script.Modes.Count > 1 ? "fire mode and rifle grenade" : "rifle grenade")}" );
		if ( HasLauncher ) actions.Add( $"{Key( "attack2" )} grenade launcher" );
		if ( OwnChoice is { } choice ) actions.Add( $"{Key( "reload" )} {choice}" );
		if ( Clip( "ACT_VM_BASH" ) is not null ) actions.Add( $"{Key( "attack1" )} bash" );
		if ( script.HasBipod ) actions.Add( $"{Key( "attack2" )} bipod" );
		else if ( script.HasBayonet ) actions.Add( $"{Key( "attack2" )} bayonet" );
		else if ( script.Barrels > 1 ) actions.Add( $"{Key( "attack2" )} {(script.Barrels > 2 ? "all" : "both")} barrels" );
		else if ( HasSkins ) actions.Add( $"{Key( "attack2" )} skin" );
		if ( actions.Count > 0 && _explained.Add( string.Join( ",", actions ) ) ) Hint.Show( Scene, $"Hold {Key( "use" )} and press: {string.Join( ", ", actions )}" );
	}

	internal override float ScriptCycleTime( float cycle ) => Script?.ModeDelays.GetValueOrDefault( Mode ) is > 0 and var delay && Mode != FireModes.Burst ? delay : cycle;

	// A burst is three rounds and a breath.
	const int BurstRounds = 3;
	const float BurstPause = 0.25f;

	/// <summary>The weapon's setup writes the script's own rate and trigger back, so this runs each frame.</summary>
	void ApplyMode( ScriptWeapon script )
	{
		if ( script.Modes.Count == 0 || GrenadeMode ) return;
		if ( script.CycleTime is { } cycle ) PrimaryDelay = ScriptCycleTime( cycle );
		PrimaryAutomatic = Mode is FireModes.Auto or FireModes.Slow or FireModes.Fast or FireModes.Fanning;
		BurstMode = Mode == FireModes.Burst;
		if ( !BurstMode || Burst is not null ) return;
		var interval = script.ModeDelays.GetValueOrDefault( FireModes.Burst ) is > 0 and var delay ? delay : PrimaryDelay;
		Burst = new( BurstRounds, interval, interval * BurstRounds + BurstPause );
	}

	void NextMode( ScriptWeapon script )
	{
		ModeIndex = (ModeIndex + 1) % script.Modes.Count;
		ApplyMode( script );
		Act( Mode switch
		{
			FireModes.DoubleAction => Clip( "ACT_VM_FIREMODE1" ),
			FireModes.SingleAction => Clip( "ACT_VM_FIREMODE2" ),
			_ => BipodDown && Clip( "ACT_VM_FIREMODE_DEPLOY" ) is { } rested ? rested : Clip( "ACT_VM_FIREMODE" )
		} );
		Hint.Show( Scene, Mode switch
		{
			FireModes.Auto => "Automatic",
			FireModes.Semi => "Semi-automatic",
			FireModes.Burst => "Burst",
			FireModes.Slow => "Automatic, slow",
			FireModes.Fast => "Automatic, fast",
			FireModes.SingleAction => "Single action",
			FireModes.DoubleAction => "Double action",
			_ => "Fanning"
		} );
	}

	// The game's own numbers for a bash, which no script has. A bayonet does the gun's damage, a little short of as far.
	const float BashDamage = 35, BashReach = 58, StabReach = 54;
	TimeUntil _nextBash;
	TimeUntil? _bashLands;

	void Bash( string clip )
	{
		if ( IsReloading ) CancelReload();
		var stab = BayonetFixed && Clip( "ACT_VM_BASH_BAYONET" ) is not null;
		if ( stab ) clip = Clip( "ACT_VM_BASH_BAYONET" );
		// It can shoot again before the gun is all the way back.
		_nextBash = Act( clip, 0.6f );
		_bashLands = 0.1f;
		BashEffects();
	}

	void UpdateBash( ScriptWeapon script )
	{
		if ( _bashLands is not { } lands || lands > 0 ) return;
		_bashLands = null;
		var stab = BayonetFixed;
		var aim = Owner.EyeTransform.ForwardRay;
		var trace = Scene.Trace.Ray( aim, stab ? StabReach : BashReach ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( "trigger", "projectile" );
		var hit = trace.Run();
		if ( !hit.Hit ) hit = trace.Radius( stab ? 4 : 2 ).Run();
		if ( !stab && !Owner.ThirdPerson )
			ViewPunch.Apply( Owner, new( Game.Random.Float( -12, -8 ), Game.Random.Float( -2, 2 ), Game.Random.Float( -8, 8 ) ), false );
		if ( !hit.Hit ) return;
		var damage = stab ? script.PlayerDamage ?? BashDamage : BashDamage;
		MeleeHit( hit, damage, damage * DamageForce.ImpulsePerDamage, Npcs.IsCharacter( hit.GameObject ) ? "melee_hit" : "melee_hit_world", stab ? ["slash"] : null );
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void BashEffects()
	{
		Foley.Heard( this, "player_bash" );
		PostWeaponEvent( WeaponEvents.Attack );
	}

	void UseAttachment( ScriptWeapon script )
	{
		if ( BipodDown ) FoldBipod( true );
		else if ( script.HasBipod )
		{
			if ( !CanRest() )
			{
				Hint.Show( Scene, "The bipod needs something to stand on: a ledge in front of you, or the ground when you crouch" );
				return;
			}
			BipodDown = true;
			_restDucked = Owner.IsDucking;
			Act( Clip( "ACT_VM_IDLETODEPLOY" ) );
			AttachmentSound( true );
		}
		else
		{
			BayonetFixed = !BayonetFixed;
			Act( Clip( BayonetFixed ? "ACT_VM_BAYONET_EQUIP" : "ACT_VM_BAYONET_UNEQUIP" ) );
			AttachmentSound( BayonetFixed );
		}
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void AttachmentSound( bool on ) => Foley.Heard( this, on ? "player_equipment_on" : "player_equipment_off" );

	bool _restDucked;

	void FoldBipod( bool play )
	{
		if ( !BipodDown ) return;
		BipodDown = false;
		if ( !play ) return;
		Act( Clip( "ACT_VM_DEPLOYTOIDLE" ) );
		AttachmentSound( false );
	}

	/// <summary>Whether there's a ledge just under the gun, or ground while crouched, to stand a bipod on.</summary>
	bool CanRest()
	{
		if ( !Owner.IsOnGround ) return false;
		var eye = Owner.EyeTransform.Position;
		var ahead = eye + Rotation.FromYaw( Owner.EyeAngles.yaw ).Forward * 30;
		SceneTrace Solid( Vector3 from, Vector3 to ) => Scene.Trace.Ray( from, to ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( "trigger", "projectile", "player", "npc" );
		if ( Solid( eye, ahead ).Run().Hit ) return false;
		var drop = Owner.IsDucking ? eye.z - Owner.WorldPosition.z + 8 : 24;
		var rest = Solid( ahead, ahead + Vector3.Down * drop ).Run();
		return rest.Hit && rest.Normal.z > 0.7f;
	}

	// Drawn in, so as not to poke through a wall.
	bool _walled;
	TimeUntil _nextWallCheck;

	void UpdateWall( ScriptWeapon script )
	{
		if ( _nextWallCheck > 0 ) return;
		_nextWallCheck = 0.1f;
		var walled = false;
		if ( script.WallDistance > 0 && Aim <= 0 && !BipodDown && !IsReloading && !IsDeploying && !Occupied && Owner.Mode is Sandbox.Movement.MoveModeWalk && Clip( "ACT_VM_NEARWALL" ) is not null )
		{
			var ahead = Scene.Trace.Ray( Owner.EyeTransform.ForwardRay, script.WallDistance ).IgnoreGameObjectHierarchy( AimIgnoreRoot )
				.WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" ).Run();
			walled = ahead.Hit && !Npcs.IsCharacter( ahead.GameObject );
		}
		if ( walled == _walled ) return;
		_walled = walled;
		_nextWallCheck = 0.2f;
		if ( IsReloading || Occupied ) return;
		if ( Clip( walled ? "ACT_VM_IDLETONEARWALL" : "ACT_VM_NEARWALLTOIDLE" ) is { } clip ) (WeaponModel as ViewModel)?.OnThrow( clip );
	}

	// What jumping or falling leaves of the aim, which comes back quickly on the ground.
	float _unsteady;

	bool Sprinting => Input.Down( Owner.AltMoveButton ) != Owner.RunByDefault;

	/// <summary>The cone's scale for how the holder stands and moves.</summary>
	float Steadiness( ScriptWeapon script )
	{
		var moving = Owner.Velocity.WithZ( 0 ).Length > 20;
		if ( !Owner.IsOnGround )
		{
			// Falling or rising fast makes it worse, from a quarter of a jump's speed up to all of it.
			const float jump = 17.4f; // the square root of the game's jump speed, 302
			var rush = MathF.Sqrt( MathF.Abs( Owner.Velocity.z ) ).Remap( jump * 0.25f, jump, 0, script.JumpSpread, true );
			return 1 + _unsteady + rush;
		}
		if ( moving && !Owner.IsDucking && Sprinting ) return (script.MoveSpread + _unsteady) * 2;
		return _unsteady + (moving ? Owner.IsDucking ? script.CrouchMoveSpread : Input.Down( "walk" ) ? script.SneakSpread : script.MoveSpread
			: Owner.IsDucking ? script.CrouchSpread : 1);
	}

	// Soldiers fire from the hip, but with the sights half up. Their shots are worth what they were when the box a soldier
	// walks in stopped bullets too, which the body alone catches half as many of.
	const float SoldierSpread = 0.65f;

	public override Vector2 CurrentSpread
	{
		get
		{
			if ( NpcControlled ) return base.CurrentSpread * SoldierSpread;
			if ( !HasOwner || Firing is not { } script ) return base.CurrentSpread;
			// A rifle's grenade is aimed as the launcher's own weapon is, whatever the rifle's selector says.
			var mode = !GrenadeMode ? Mode : script.Modes is [var first, ..] ? first : FireModes.Semi;
			return Vector2.One * (script.Cone( mode, Aim, BipodDown ) * Steadiness( script ) * SpreadScale);
		}
	}

	readonly Pace _pace = new();

	void UpdatePace( ScriptWeapon script )
	{
		var (walk, run) = Pace.Carrying( script.Mass );
		var hold = BipodDown ? 0 : MathX.Lerp( 1, AimedMoveScale, Aim ) * (Input.Down( "walk" ) ? Pace.Sneak : 1);
		_pace.Set( Owner, walk * hold, run * hold );
	}

	/// <summary>Each frame for the one who holds it.</summary>
	void UpdateHandling( ScriptWeapon script )
	{
		ApplyMode( script );
		if ( !IsDeploying ) Explain( script );
		_unsteady = Owner.IsOnGround ? _unsteady * MathF.Pow( 0.1f, Time.Delta / 0.1f ) : 1 + script.JumpSpread;
		if ( BipodDown && (!Owner.IsOnGround || Owner.IsDucking != _restDucked) ) FoldBipod( true );
		UpdateBash( script );
		UpdateWall( script );
		UpdatePace( script );
	}

	/// <summary>Put away or let go of.</summary>
	void StopHandling()
	{
		_occupied = 0;
		_bashLands = null;
		_walled = false;
		_bashHeld = _contextHeld = _useAlone = _zoomTapped = false;
		_unsteady = 0;
		if ( !IsProxy ) BipodDown = false;
		_pace.Restore();
	}

	public override bool CanPrimaryAttack() => !Occupied && !_walled && _overheated <= 0 && base.CanPrimaryAttack();
	public override bool CanReload() => !Occupied && base.CanReload();
	protected override bool WantsPrimaryAttack() => !_bashHeld && base.WantsPrimaryAttack();
	// A full gun is only reloaded for the round in its chamber if the key was let go of since it was last used for something.
	protected override bool WantsReload() => !(Input.Down( "use" ) && HasChoices) && !(_reloadHeld && Clip1 >= PrimaryClipSize) && base.WantsReload();

	/// <summary>
	/// The round in the chamber stays there while the gun is reloaded, on top of what it holds. An empty gun has none, so it gets no
	/// more than it holds until it's reloaded again. A pair of guns has a chamber each.
	/// </summary>
	protected override int ReloadFillTarget => base.ReloadFillTarget + Math.Clamp( Clip1, 0, GrenadeMode ? 0 : Script?.ChamberedRounds ?? 0 );

	/// <summary>A gun that was dropped still has the round in its chamber when it's picked up.</summary>
	protected override void OnAdded( BaseInventoryComponent inventory )
	{
		var chambered = Networking.IsHost && WasDropped && UsesPrimaryClip ? Math.Clamp( Clip1 - PrimaryClipSize, 0, Script?.ChamberedRounds ?? 0 ) : 0;
		if ( chambered > 0 ) Clip1 -= chambered;
		base.OnAdded( inventory );
		if ( chambered > 0 ) Clip1 += chambered;
		GiveGrenades( inventory );
	}

	internal override string SelectIdleClip( WeaponClips clips ) => BipodDown ? Clip( "ACT_VM_DEPLOY" ) : _walled ? Clip( "ACT_VM_NEARWALL" ) : null;

	internal override string SelectReloadClip() => IsPair ? PairReload() : !BipodDown ? null
		: Clip1 == 0 && Clip( "ACT_VM_RELOADEMPTY_DEPLOYED" ) is { } empty ? empty : Clip( "ACT_VM_RELOAD_DEPLOYED" );
}
