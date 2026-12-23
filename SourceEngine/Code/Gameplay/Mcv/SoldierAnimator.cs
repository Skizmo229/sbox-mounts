using System;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// Soldiers hold each weapon in a pose named after its script's anim_prefix, such as m60_aim_idle, over legs that all the long
/// guns share and that some others have their own of.
/// </summary>
[Title( "MCV Soldier Animator" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class SoldierAnimator : NpcAnimator
{
	const string Fallback = "rifle";
	const float AimRate = 10;

	// As in CS:GO, forward is at the ends of the move_yaw grid and backward at zero.
	protected override float MoveYawOffset => 180;

	Angles _aim;
	string[] _poses;
	string _lowered, _raised, _swing;
	readonly SoldierEntrance _entrance = new();

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Npc.IsValid() ) _entrance.Update( Npc.GameObject, Npc.Renderer );
		// Their body becomes the corpse and takes this along. One who dies while still hidden, as their clips load, would stay hidden.
		else OnDisabled();
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_entrance.Reveal();
	}

	// The swing is a pose for the upper body, laid over the one the blade is held in.
	protected override IReadOnlyList<string> WeaponActions => _swing is null ? [] : [_swing];

	protected override NpcWeaponLayers ResolveWeaponLayers( Model model, ModelSequences sequences, BaseCombatWeapon weapon, Model worldModel, NpcWeaponLayers legs )
	{
		string Clip( string name ) => sequences.Get( name )?.Name;
		var hold = WeaponSetup.Of( weapon )?.Data?.PlayerAnimationExtension?.ToLowerInvariant();
		if ( hold is null || Clip( $"{hold}_aim_idle" ) is null ) hold = Fallback;
		var move = Clip( $"move_{hold}_w" ) is null ? "move" : $"move_{hold}";

		// The lowered pose has the raised one on top of it, for a parameter to fade in. Each on its own is all it takes here.
		_lowered = Clip( $"{hold}_aim_idle" );
		_raised = Clip( $"{hold}_aim_idle_aiming" ) ?? _lowered;
		var crouch = Clip( $"{hold}_aim_crouch_idle_aiming" ) ?? Clip( $"{hold}_aim_crouch_idle" ) ?? _raised;
		_poses = [_raised, _raised, _raised, crouch, crouch];
		var walk = Clip( $"{move}_w" );
		var run = Clip( $"{move}_r" );
		var whole = Clip( $"{hold}_reload" );
		// Guns loaded a round at a time have a clip for each round instead, some next to one for a whole clip.
		var round = Clip( $"{hold}_reload_loop" );
		var reload = whole ?? round;
		_swing = Clip( $"{hold}_melee_a" );
		string[] shots = Clip( $"{hold}_fire" ) is { } fire ? [fire] : [];
		return new( new( _lowered, _raised, null, null, walk, walk, run, run ) )
		{
			MaskedGait = true, Hop = Clip( "jump" ), CrouchIdle = crouch, CrouchWalk = Clip( $"{move}_c" ),
			Upper = _poses,
			Reloads = [reload, reload, reload, reload, reload],
			ReloadLoops = whole is null && round is not null,
			Shots = [shots, shots, shots, shots, shots]
		};
	}

	protected override void UpdateWeaponAction( AnimationPlayer player )
	{
		var npc = Npc;
		var ready = npc.Animation.WeaponStance == AnimationLayer.WeaponStances.Ready;
		var target = Angles.Zero;
		// They turn to whoever speaks. In a vehicle the gun stays where the seat has room for it.
		var rest = npc.Seat is VehicleSeat { Outlook: { IsValid: true } outlook } ? outlook : null;
		if ( rest is not null || npc.Animation.IsLooking )
		{
			var look = Rotation.LookAt( (rest?.WorldPosition ?? npc.Animation.CalculateLookPosition()) - npc.EyePosition ).Angles();
			target = new Angles( ready || rest is not null ? look.pitch : 0, Angles.NormalizeAngle( look.yaw - npc.WorldRotation.Yaw() ), 0 );
		}

		var step = Math.Min( Time.Delta * AimRate, 1 );
		_aim = new Angles( MathX.Lerp( _aim.pitch, target.pitch, step ), MathX.Lerp( _aim.yaw, target.yaw, step ), 0 );

		// The pose turns by one grid and tilts by another on top of it.
		player.SetPoseParameter( "body_yaw", _aim.yaw );
		player.SetPoseParameter( "body_pitch", _aim.pitch );

		if ( _swing is not null && npc is Soldier soldier && npc.Renderer.Model.AnimationClips().TryGetValue( _swing, out var swing ) )
		{
			if ( soldier.Swung < swing.Duration ) player.SampleOverlay( WeaponActionLayer, _swing, soldier.Swung / swing.Duration );
			else player.StopOverlay( WeaponActionLayer );
		}

		// The gun stays down on the move too, until there is something to shoot at.
		if ( _poses is not null ) _poses[1] = _poses[2] = ready ? _raised : _lowered;
	}
}
