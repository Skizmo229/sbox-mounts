using System;

namespace Source1.Mcv;

/// <summary>
/// What a gun's holder does with it besides shooting: changing how it fires, bashing with it, and the special attack, which fixes a
/// bayonet, stands the gun on its bipod, fires all barrels at once or changes the skin. The original game has a key for each. Here the
/// player holds use and presses reload, attack1 or attack2. A rifle grenade is put on with use and reload too, after the last fire mode,
/// because use and attack2 is for the bayonet on the rifles that take one.
/// </summary>
public partial class Firearm
{
	/// <summary>The place of the chosen fire mode in the script's list of modes.</summary>
	[Sync] public int ModeIndex { get; set; }
	[Sync] public bool BayonetFixed { get; set; }
	[Sync] public bool BipodDown { get; set; }

	// The hands are busy with something else than shooting until then.
	TimeUntil _occupied;
	private protected bool Occupied => _occupied > 0;
	// Whether attack1, attack2 or reload, pressed together with use, is still held. Until the player lets go, it doesn't also shoot, aim or
	// reload.
	bool _bashHeld, _specialHeld, _reloadHeld;
	// Whether use has been pressed without looking at something usable or pressing another key, and whether it was let go that way.
	bool _useAlone, _zoomTapped;

	internal FireModes Mode => Script is { Modes: { Count: > 0 } modes } ? modes[ModeIndex % modes.Count] : FireModes.Semi;

	bool? _underbarrel;
	/// <summary>
	/// Whether the viewmodel plays the clips of the launcher under the barrel, either because the gun is set to it or because the weapon is
	/// that launcher.
	/// </summary>
	bool Underbarrel => GrenadeMode && GrenadeClips == WeaponViewModel.ClipSets.Underbarrel
		|| (_underbarrel ??= ViewModelPrefab?.GetComponentInChildren<WeaponViewModel>( true ) is
			{ ClipSet: WeaponViewModel.ClipSets.Underbarrel });

	/// <summary>
	/// The viewmodel's clip for an activity as the gun is set, or null if it has none. It works in third person too, when the viewmodel
	/// isn't shown.
	/// </summary>
	internal string Clip( string activity ) => WeaponViewModel.Clip( this, Underbarrel ? activity + "_GL" : activity );

	/// <summary>
	/// Plays a clip and keeps the hands busy for a share of its length, or for half a second if there is no clip. Returns the length in
	/// seconds.
	/// </summary>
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

	/// <summary>Looks for the keys that do something together with use: attack1, attack2 and reload.</summary>
	void Handle( ScriptWeapon script )
	{
		_bashHeld &= Input.Down( "attack1" );
		_specialHeld &= Input.Down( "attack2" );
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
			_specialHeld = true;
			_useAlone = false;
			if ( Occupied || IsReloading ) return;
			if ( script.Barrels > 1 ) FireBarrels( script );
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

	/// <summary>Whether use and attack2 do something with this gun.</summary>
	bool HasSpecialKey( ScriptWeapon script ) => script.HasSpecial || HasSkins;
	/// <summary>Whether use and reload change something on this weapon.</summary>
	protected virtual bool HasChoices => Script is { Modes.Count: > 1 } || GrenadeScript is not null;
	/// <summary>
	/// What use and reload do: go to the next fire mode, after the last mode put on the rifle grenade, and after that start again with the
	/// first mode.
	/// </summary>
	protected virtual void Choose()
	{
		var script = Script;
		if ( GrenadeMode )
		{
			ModeIndex = 0;
			SwitchGrenade();
		}
		else if ( GrenadeScript is not null && (script.Modes.Count < 2 || ModeIndex % script.Modes.Count == script.Modes.Count - 1)
			// The rifle grenade goes on the muzzle, where the bayonet is.
			&& !BayonetFixed )
			SwitchGrenade();
		else if ( script.Modes.Count > 1 ) NextMode( script );
		else Hint.Show( Scene, "Take the bayonet off first" );
	}

	/// <summary>
	/// Whether the player has pressed use and let it go without doing anything else with it, which changes the zoom of a scope. Asking
	/// resets it.
	/// </summary>
	internal bool TakeZoomTap()
	{
		var tapped = _zoomTapped;
		_zoomTapped = false;
		return tapped;
	}

	static readonly HashSet<string> _explained = [];

	/// <summary>
	/// What the player's hint calls the thing that use and reload change, on a weapon that has no fire modes. Null for none.
	/// </summary>
	protected virtual string OwnChoice => null;

	/// <summary>Tells the player which keys this gun adds, once for each set of keys.</summary>
	void Explain( ScriptWeapon script )
	{
		var actions = new List<string>();
		if ( ReloadKeyHint( script ) is { } reloadHint ) actions.Add( $"{WeaponKeys.KeyName( "reload" )} {reloadHint}" );
		if ( OwnChoice is { } choice ) actions.Add( $"{WeaponKeys.KeyName( "reload" )} {choice}" );
		if ( Clip( "ACT_VM_BASH" ) is not null ) actions.Add( $"{WeaponKeys.KeyName( "attack1" )} bash" );
		if ( SpecialKeyHint( script ) is { } specialHint ) actions.Add( $"{WeaponKeys.KeyName( "attack2" )} {specialHint}" );
		if ( actions.Count > 0 && _explained.Add( string.Join( ",", actions ) ) )
			WeaponCards.Explain( this, $"Hold {WeaponKeys.KeyName( "use" )} and press: {string.Join( ", ", actions )}" );
	}

	/// <summary>What use and reload change on a gun, in the words of the player's hint, or null for nothing.</summary>
	string ReloadKeyHint( ScriptWeapon script )
	{
		var hasModes = script.Modes.Count > 1;
		if ( GrenadeScript is null ) return hasModes ? "fire mode" : null;
		return hasModes ? "fire mode and rifle grenade" : "rifle grenade";
	}

	/// <summary>What use and attack2 do with a gun, in the words of the player's hint, or null for nothing.</summary>
	string SpecialKeyHint( ScriptWeapon script )
	{
		if ( script.HasBipod ) return "bipod";
		if ( script.HasBayonet ) return "bayonet";
		if ( script.Barrels > 1 ) return script.Barrels > 2 ? "all barrels" : "both barrels";
		return HasSkins ? "skin" : null;
	}

	/// <summary>
	/// Seconds between two shots in the chosen fire mode. The time between the rounds of a burst is set with the burst itself.
	/// </summary>
	internal override float ScriptCycleTime( float cycle ) =>
		Script?.ModeDelays.GetValueOrDefault( Mode ) is > 0 and var delay && Mode != FireModes.Burst ? delay : cycle;

	/// <summary>A burst is three rounds, with a pause of this many seconds after the last one.</summary>
	const int BurstRounds = 3;
	const float BurstPause = 0.25f;

	/// <summary>
	/// Sets the gun's rate of fire and trigger for the chosen fire mode. Runs each frame, because the weapon's setup writes the script's
	/// own values back.
	/// </summary>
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

	// The damage and the reach in units of a bash and of a bayonet's thrust. They are the game's own numbers, which no script has.
	const float BashDamage = 35, BashReach = 58, StabDamage = 175, StabReach = 54;
	TimeUntil _nextBash;
	/// <summary>When the bash that is under way hits what is in front of the gun. Null while there is none.</summary>
	TimeUntil? _bashLands;

	/// <summary>Starts a blow with the gun, or a thrust if its bayonet is on.</summary>
	void Bash( string clip )
	{
		if ( IsReloading ) CancelReload();
		if ( BayonetFixed && Clip( "ACT_VM_BASH_BAYONET" ) is { } stab ) clip = stab;
		// The gun can shoot again before the clip has brought it all the way back.
		_nextBash = Act( clip, 0.6f );
		_bashLands = 0.1f;
		BashEffects();
	}

	/// <summary>Hurts what is in front of the gun when a bash lands.</summary>
	void UpdateBash()
	{
		if ( _bashLands is not { } lands || lands > 0 ) return;
		_bashLands = null;
		var stab = BayonetFixed;
		var aim = Owner.EyeTransform.ForwardRay;
		var trace = Scene.Trace.Ray( aim, stab ? StabReach : BashReach ).IgnoreGameObjectHierarchy( AimIgnoreRoot )
			.WithoutTags( "trigger", "projectile", "playerclip" );
		var hit = trace.Run();
		if ( !hit.Hit ) hit = trace.Radius( stab ? 4 : 2 ).Run();
		if ( !stab && !Owner.ThirdPerson )
			ViewPunch.Apply( Owner, new( Game.Random.Float( -12, -8 ), Game.Random.Float( -2, 2 ), Game.Random.Float( -8, 8 ) ), false );
		if ( !hit.Hit ) return;
		var damage = stab ? StabDamage : BashDamage;
		var sound = Npcs.IsCharacter( hit.GameObject ) ? "melee_hit" : "melee_hit_world";
		MeleeHit( hit, damage, damage * DamageForce.ImpulsePerDamage, sound, stab ? ["slash"] : null );
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void BashEffects()
	{
		Foley.Heard( this, "player_bash" );
		PostWeaponEvent( WeaponEvents.Attack );
	}

	/// <summary>Stands the gun on its bipod or picks it up again, or puts its bayonet on or takes it off.</summary>
	void UseAttachment( ScriptWeapon script )
	{
		if ( BipodDown ) FoldBipod();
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

	/// <summary>Whether the holder was crouched when they set up the bipod. Standing up or crouching folds it.</summary>
	bool _restDucked;

	void FoldBipod()
	{
		if ( !BipodDown ) return;
		BipodDown = false;
		Act( Clip( "ACT_VM_DEPLOYTOIDLE" ) );
		AttachmentSound( false );
	}

	/// <summary>
	/// Whether there is something to stand a bipod on: a ledge just under the gun, or the ground while the holder is crouched.
	/// </summary>
	bool CanRest()
	{
		if ( !Owner.IsOnGround ) return false;
		var eye = Owner.EyeTransform.Position;
		var ahead = eye + Rotation.FromYaw( Owner.EyeAngles.yaw ).Forward * 30;
		SceneTrace Solid( Vector3 from, Vector3 to ) => Scene.Trace.Ray( from, to ).IgnoreGameObjectHierarchy( AimIgnoreRoot )
			.WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" );
		if ( Solid( eye, ahead ).Run().Hit ) return false;
		var drop = Owner.IsDucking ? eye.z - Owner.WorldPosition.z + 8 : 24;
		var rest = Solid( ahead, ahead + Vector3.Down * drop ).Run();
		return rest.Hit && rest.Normal.z > 0.7f;
	}

	/// <summary>Whether the holder has drawn the gun in, so that it doesn't poke through a wall in front of them.</summary>
	bool _walled;
	TimeUntil _nextWallCheck;

	/// <summary>Draws the gun in when a wall is close in front of it, and brings it back out afterward.</summary>
	void UpdateWall( ScriptWeapon script )
	{
		if ( _nextWallCheck > 0 ) return;
		_nextWallCheck = 0.1f;
		var walled = false;
		if ( script.WallDistance > 0 && Aim <= 0 && !BipodDown && !IsReloading && !IsDeploying && !Occupied
			&& Owner.Mode is Sandbox.Movement.MoveModeWalk && Clip( "ACT_VM_NEARWALL" ) is not null )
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

	/// <summary>
	/// What the cone's scale has on top because the holder jumped or fell. On the ground a tenth of it is left after each 0.1 s.
	/// </summary>
	float _unsteady;

	bool Sprinting => Input.Down( Owner.AltMoveButton ) != Owner.RunByDefault;
	bool SprintsNow => Sprinting && Owner.IsOnGround && !Owner.IsDucking && Owner.Velocity.WithZ( 0 ).Length > 20;

	/// <summary>How many times as wide as its script says the cone of the gun is, for how the holder stands and moves.</summary>
	float Steadiness( ScriptWeapon script )
	{
		var moving = Owner.Velocity.WithZ( 0 ).Length > 20;
		if ( !Owner.IsOnGround )
		{
			// Rising or falling fast makes the cone wider, by the square root of that speed: from a quarter of the root of the jump speed
			// up, and by at most twice what the jump speed itself does.
			const float jump = 17.4f; // the square root of the game's jump speed, 302
			var rush = MathF.Sqrt( MathF.Abs( Owner.Velocity.z ) ).Remap( jump * 0.25f, jump, 0, 1, false );
			return 1 + _unsteady + Math.Clamp( rush, 0, 2 ) * script.JumpSpread;
		}
		if ( SprintsNow ) return (script.MoveSpread + _unsteady) * 2;
		float stance;
		if ( Owner.IsDucking ) stance = moving ? script.CrouchMoveSpread : script.CrouchSpread;
		else if ( !moving ) stance = 1;
		else stance = Input.Down( "walk" ) ? script.SneakSpread : script.MoveSpread;
		return _unsteady + stance;
	}

	/// <summary>
	/// The share of the cone that soldiers fire with. They fire from the hip, but as steadily as with the sights half up. With this share
	/// as many shots hit a soldier as if the box they walk in stopped bullets too. Their body alone catches half as many.
	/// </summary>
	const float SoldierSpread = 0.65f;

	/// <summary>The full angle of the cone that the next shot goes somewhere in, in degrees.</summary>
	public override Vector2 CurrentSpread
	{
		get
		{
			if ( NpcControlled ) return base.CurrentSpread * SoldierSpread;
			if ( !HasOwner || Firing is not { } script ) return base.CurrentSpread;
			// A rifle grenade is aimed as the weapon that is only that grenade, whatever fire mode the rifle is in.
			var mode = !GrenadeMode ? Mode : script.Modes is [var first, ..] ? first : FireModes.Semi;
			return Vector2.One * (script.Cone( mode, Aim, BipodDown ) * Steadiness( script ) * SpreadScale);
		}
	}

	readonly Pace _pace = new();

	/// <summary>
	/// Slows the holder by the gun's weight, and more while they aim or sneak. On its bipod, the gun keeps them in place.
	/// </summary>
	void UpdatePace( ScriptWeapon script )
	{
		var (walk, run) = Pace.Carrying( script.Mass );
		var hold = BipodDown ? 0 : MathX.Lerp( 1, AimedMoveScale, Aim ) * (Input.Down( "walk" ) ? Pace.Sneak : 1);
		_pace.Set( Owner, walk * hold, run * hold );
	}

	/// <summary>Runs each frame for the player who has the gun in their hands.</summary>
	void UpdateHandling( ScriptWeapon script )
	{
		ApplyMode( script );
		if ( !IsDeploying ) Explain( script );
		_unsteady = Owner.IsOnGround ? _unsteady * MathF.Pow( 0.1f, Time.Delta / 0.1f ) : 1 + script.JumpSpread;
		if ( BipodDown && (!Owner.IsOnGround || Owner.IsDucking != _restDucked) ) FoldBipod();
		UpdateBash();
		UpdateWall( script );
		UpdatePace( script );
	}

	/// <summary>Forgets what the holder was doing with the gun, for when it is put away or let go of.</summary>
	void StopHandling()
	{
		_occupied = 0;
		_bashLands = null;
		_walled = false;
		_bashHeld = _specialHeld = _useAlone = _zoomTapped = false;
		_unsteady = 0;
		if ( !IsProxy ) BipodDown = false;
		_pace.Restore();
	}

	public override bool CanPrimaryAttack() => !Occupied && !_walled && _overheated <= 0 && base.CanPrimaryAttack();
	public override bool CanReload() => !Occupied && base.CanReload();
	protected override bool WantsPrimaryAttack() => !_bashHeld && base.WantsPrimaryAttack();
	// With use held, reload changes something instead. And while the player still holds the reload key from that or from the last reload, a
	// full magazine isn't changed just for the round in the chamber.
	protected override bool WantsReload() =>
		!(Input.Down( "use" ) && HasChoices) && !(_reloadHeld && Clip1 >= PrimaryClipSize) && base.WantsReload();

	/// <summary>
	/// How many rounds the gun has after a reload. The round in the chamber stays there while the magazine is changed, so it comes on top
	/// of what a magazine holds. A gun that was empty has nothing in its chamber, and gets only the magazine until it's reloaded again. A
	/// pair of guns has two chambers.
	/// </summary>
	protected override int ReloadFillTarget =>
		base.ReloadFillTarget + Math.Clamp( Clip1, 0, GrenadeMode ? 0 : Script?.ChamberedRounds ?? 0 );

	/// <summary>
	/// The shared code takes away what doesn't fit in the magazine. So the round in the chamber of a gun that was dropped is put aside, and
	/// is back when the gun has been picked up.
	/// </summary>
	protected override void OnAdded( BaseInventoryComponent inventory )
	{
		var isLoaded = Networking.IsHost && WasDropped && UsesPrimaryClip;
		var chambered = isLoaded ? Math.Clamp( Clip1 - PrimaryClipSize, 0, Script?.ChamberedRounds ?? 0 ) : 0;
		if ( chambered > 0 ) Clip1 -= chambered;
		base.OnAdded( inventory );
		if ( chambered > 0 ) Clip1 += chambered;
		GiveGrenades( inventory );
		LinkLauncher( inventory );
	}

	internal override string SelectIdleClip( WeaponClips clips )
	{
		if ( BipodDown ) return Clip( "ACT_VM_DEPLOY" );
		return _walled ? Clip( "ACT_VM_NEARWALL" ) : null;
	}

	internal override string SelectReloadClip()
	{
		if ( IsPair ) return PairReload();
		if ( !BipodDown ) return null;
		return (Clip1 == 0 ? Clip( "ACT_VM_RELOADEMPTY_DEPLOYED" ) : null) ?? Clip( "ACT_VM_RELOAD_DEPLOYED" );
	}
}
