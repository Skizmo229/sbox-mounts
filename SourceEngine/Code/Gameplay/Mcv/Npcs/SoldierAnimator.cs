using System;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// Animates a soldier by the weapon in their hands. The upper body has a pose for each kind of weapon, named after the anim_prefix in the
/// weapon's script, such as m60_aim_idle. The legs under it are the same for all long guns; some other weapons have legs of their own.
/// </summary>
[Title( "MCV Soldier Animator" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class SoldierAnimator : NpcAnimator
{
	/// <summary>The poses to use for a weapon that has none of its own.</summary>
	const string Fallback = "rifle";
	/// <summary>
	/// How fast the aim follows its target. In every frame it closes this share of the gap, times the seconds that the frame took.
	/// </summary>
	const float AimRate = 10;

	// As in CS:GO, the model's move_yaw grid has forward at its ends and backward at zero.
	protected override float MoveYawOffset => 180;

	// Where the soldier aims, relative to the body.
	Angles _aim;
	// The upper body's pose when standing, walking, running, crouching and walking crouched.
	string[] _poses;
	// The clips with the gun held low, with the gun at the shoulder, and of a swing with a blade.
	string _lowered, _raised, _swing;
	readonly SoldierEntrance _entrance = new();

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Npc.IsValid() ) _entrance.Update( Npc.GameObject, Npc.Renderer );
		// The soldier's component is gone: the body has become the corpse and has taken this component along. If the soldier died while
		// hidden, because their clips were still loading, the corpse would stay hidden.
		else OnDisabled();
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_entrance.Reveal();
	}

	// The swing only moves the upper body, over the pose that the blade is held in.
	protected override IReadOnlyList<string> WeaponActions => _swing is null ? [] : [_swing];

	/// <summary>Finds the model's clips for the weapon in hand.</summary>
	protected override NpcWeaponLayers ResolveWeaponLayers( Model model, ModelSequences sequences,
		BaseCombatWeapon weapon, Model worldModel, NpcWeaponLayers legs )
	{
		string Clip( string name ) => sequences.Get( name )?.Name;
		var hold = WeaponSetup.Of( weapon )?.Data?.PlayerAnimationExtension?.ToLowerInvariant();
		if ( hold is null || Clip( $"{hold}_aim_idle" ) is null ) hold = Fallback;
		var move = Clip( $"move_{hold}_w" ) is null ? "move" : $"move_{hold}";

		// In the model, the raised pose lies on top of the lowered one and a parameter fades it in. Here
		// each of the two is played by itself.
		_lowered = Clip( $"{hold}_aim_idle" );
		_raised = Clip( $"{hold}_aim_idle_aiming" ) ?? _lowered;
		var crouch = Clip( $"{hold}_aim_crouch_idle_aiming" ) ?? Clip( $"{hold}_aim_crouch_idle" ) ?? _raised;
		_poses = [_raised, _raised, _raised, crouch, crouch];
		var walk = Clip( $"{move}_w" );
		var run = Clip( $"{move}_r" );
		var wholeReload = Clip( $"{hold}_reload" );
		// Guns that are loaded one round at a time have a clip for each round instead. Some have both that and a clip of the whole reload.
		var roundReload = Clip( $"{hold}_reload_loop" );
		var reload = wholeReload ?? roundReload;
		_swing = Clip( $"{hold}_melee_a" );
		string[] shots = Clip( $"{hold}_fire" ) is { } fire ? [fire] : [];
		return new( new( _lowered, _raised, null, null, walk, walk, run, run ) )
		{
			MaskedGait = true,
			Hop = Clip( "jump" ),
			CrouchIdle = crouch,
			CrouchWalk = Clip( $"{move}_c" ),
			Upper = _poses,
			Reloads = [reload, reload, reload, reload, reload],
			ReloadLoops = wholeReload is null && roundReload is not null,
			Shots = [shots, shots, shots, shots, shots]
		};
	}

	/// <summary>Turns the upper body to the target and plays the swing of a blade.</summary>
	protected override void UpdateWeaponAction( AnimationPlayer player )
	{
		var npc = Npc;
		var ready = npc.Animation.WeaponStance == AnimationLayer.WeaponStances.Ready;
		var target = Angles.Zero;
		// A soldier also turns to someone who is speaking. In a vehicle, the gun points where the seat has room for it.
		var outlookOfSeat = npc.Seat is IOutlook { Outlook: { IsValid: true } outlook } ? outlook : null;
		if ( outlookOfSeat is not null || npc.Animation.IsLooking )
		{
			var lookAt = outlookOfSeat?.WorldPosition ?? npc.Animation.CalculateLookPosition();
			var look = Rotation.LookAt( lookAt - npc.EyePosition ).Angles();
			var pitch = ready || outlookOfSeat is not null ? look.pitch : 0;
			target = new Angles( pitch, Angles.NormalizeAngle( look.yaw - npc.WorldRotation.Yaw() ), 0 );
		}

		var step = Math.Min( Time.Delta * AimRate, 1 );
		_aim = new Angles( MathX.Lerp( _aim.pitch, target.pitch, step ), MathX.Lerp( _aim.yaw, target.yaw, step ), 0 );

		// The model has one grid of poses that turn the upper body, and another on top of it that tilts it.
		player.SetPoseParameter( "body_yaw", _aim.yaw );
		player.SetPoseParameter( "body_pitch", _aim.pitch );

		if ( _swing is not null && npc is Soldier soldier && npc.Renderer.Model.AnimationClips().TryGetValue( _swing, out var swing ) )
		{
			if ( soldier.Swung < swing.Duration ) player.SampleOverlay( WeaponActionLayer, _swing, soldier.Swung / swing.Duration );
			else player.StopOverlay( WeaponActionLayer );
		}

		// The gun also stays low while walking and running, until there is something to shoot at.
		if ( _poses is not null ) _poses[1] = _poses[2] = ready ? _raised : _lowered;
	}
}
