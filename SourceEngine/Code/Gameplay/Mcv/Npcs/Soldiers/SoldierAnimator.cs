using System;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// Animates a soldier by the weapon in their hands. The upper body has clips for each kind of weapon ("hold"), named after the anim_prefix
/// in the weapon's script, such as m60_aim_idle. All long guns share the clips for the legs, and some other weapons have their own.
/// </summary>
[Title( "MCV Soldier Animator" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class SoldierAnimator : NpcAnimator
{
	/// <summary>For a weapon without clips of its own.</summary>
	const string FallbackHold = "rifle";
	/// <summary>Share of the remaining angle that the aim turns per second.</summary>
	const float AimFollowRate = 10;

	// As in CS:GO, the model's move_yaw grid has forward at its ends and backward at zero.
	protected override float MoveYawOffset => 180;

	/// <summary>Relative to the body.</summary>
	Angles _aimAngles;
	/// <summary>When standing, walking, running, crouching and walking crouched.</summary>
	string[] _upperBodyPoses;
	string _loweredPose;
	string _raisedPose;
	string _meleeSwing;
	readonly SoldierReveal _reveal = new();

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Npc.IsValid() ) _reveal.Update( Npc.GameObject, Npc.Renderer );
		// The body has become the corpse and has taken this component along. If the soldier died before they were revealed, the corpse
		// would stay hidden.
		else OnDisabled();
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_reveal.ShowAll();
	}

	protected override IReadOnlyList<string> WeaponActions => _meleeSwing is null ? [] : [_meleeSwing];

	protected override NpcWeaponLayers ResolveWeaponLayers( Model model, ModelSequences sequences,
		BaseCombatWeapon weapon, Model worldModel, NpcWeaponLayers legs )
	{
		string Clip( string name ) => sequences.Get( name )?.Name;
		var hold = WeaponSetup.Of( weapon )?.Data?.PlayerAnimationExtension?.ToLowerInvariant();
		if ( hold is null || Clip( $"{hold}_aim_idle" ) is null ) hold = FallbackHold;
		var move = Clip( $"move_{hold}_w" ) is null ? "move" : $"move_{hold}";

		// In the game, the raised pose lies on top of the lowered one and a parameter fades it in. Here each is played by itself.
		_loweredPose = Clip( $"{hold}_aim_idle" );
		_raisedPose = Clip( $"{hold}_aim_idle_aiming" ) ?? _loweredPose;
		var crouch = Clip( $"{hold}_aim_crouch_idle_aiming" ) ?? Clip( $"{hold}_aim_crouch_idle" ) ?? _raisedPose;
		_upperBodyPoses = [_raisedPose, _raisedPose, _raisedPose, crouch, crouch];
		var walk = Clip( $"{move}_w" );
		var run = Clip( $"{move}_r" );
		var wholeReload = Clip( $"{hold}_reload" );
		// Guns that are loaded one round at a time have a clip per round, some in addition to one of the whole reload.
		var roundReload = Clip( $"{hold}_reload_loop" );
		var reload = wholeReload ?? roundReload;
		_meleeSwing = Clip( $"{hold}_melee_a" );
		string[] shots = Clip( $"{hold}_fire" ) is { } fire ? [fire] : [];
		return new( new( _loweredPose, _raisedPose, null, null, walk, walk, run, run ) )
		{
			MaskedGait = true,
			Hop = Clip( "jump" ),
			CrouchIdle = crouch,
			CrouchWalk = Clip( $"{move}_c" ),
			Upper = _upperBodyPoses,
			Reloads = [reload, reload, reload, reload, reload],
			ReloadLoops = wholeReload is null && roundReload is not null,
			Shots = [shots, shots, shots, shots, shots]
		};
	}

	/// <summary>Turns the upper body to the target, and plays melee swings.</summary>
	protected override void UpdateWeaponAction( AnimationPlayer player )
	{
		var npc = Npc;
		var isReady = npc.Animation.WeaponStance == AnimationLayer.WeaponStances.Ready;
		var target = Angles.Zero;
		// IsLooking is also true while someone speaks to the soldier. In a vehicle, the gun points where the seat has room for it.
		var seatOutlook = npc.Seat is IFixedViewSeat { LookTarget: { IsValid: true } outlook } ? outlook : null;
		if ( seatOutlook is not null || npc.Animation.IsLooking )
		{
			var lookAt = seatOutlook?.WorldPosition ?? npc.Animation.CalculateLookPosition();
			var look = Rotation.LookAt( lookAt - npc.EyePosition ).Angles();
			var pitch = isReady || seatOutlook is not null ? look.pitch : 0;
			target = new Angles( pitch, Angles.NormalizeAngle( look.yaw - npc.WorldRotation.Yaw() ), 0 );
		}

		var step = Math.Min( Time.Delta * AimFollowRate, 1 );
		_aimAngles = new Angles( MathX.Lerp( _aimAngles.pitch, target.pitch, step ), MathX.Lerp( _aimAngles.yaw, target.yaw, step ), 0 );

		player.SetPoseParameter( "body_yaw", _aimAngles.yaw );
		player.SetPoseParameter( "body_pitch", _aimAngles.pitch );

		if ( _meleeSwing is not null && npc is Soldier soldier
			&& npc.Renderer.Model.AnimationClips().TryGetValue( _meleeSwing, out var swing ) )
		{
			if ( soldier.SinceMeleeSwing < swing.Duration )
				player.SampleOverlay( WeaponActionLayer, _meleeSwing, soldier.SinceMeleeSwing / swing.Duration );
			else player.StopOverlay( WeaponActionLayer );
		}

		// The gun stays low while walking and running, until there is something to shoot at.
		if ( _upperBodyPoses is not null ) _upperBodyPoses[1] = _upperBodyPoses[2] = isReady ? _raisedPose : _loweredPose;
	}
}
