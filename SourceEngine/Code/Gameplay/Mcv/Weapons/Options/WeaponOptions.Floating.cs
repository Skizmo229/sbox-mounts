using System;

namespace Source1.Mcv;

/// <summary>
/// The pickup that floats, turns and bobs while nobody has the weapon. It is this mount's own, and so are its numbers. The game has no such
/// thing. The host moves the weapon, and every machine animates the model and shows the glow.
/// </summary>
public sealed partial class WeaponOptions
{
	/// <summary>Height of the weapon's lowest point above the ground.</summary>
	const float FloatHeight = 18;
	const float BobHeight = 3;
	/// <summary>In cycles per second.</summary>
	const float BobFrequency = 0.5f;
	/// <summary>In degrees per second.</summary>
	const float TurnSpeed = 90;
	/// <summary>Seconds that the weapon takes to rise from where it lay.</summary>
	const float RiseTime = 0.6f;
	/// <summary>A dropped weapon starts to float once it is slower than this.</summary>
	const float LandedSpeed = 40;
	/// <summary>Seconds after which it starts to float in any case.</summary>
	const float MaxLandingTime = 1.5f;

	/// <summary>The ground below the floating weapon.</summary>
	[Sync( SyncFlags.FromHost )] Vector3 GroundPoint { get; set; }
	[Sync( SyncFlags.FromHost )] bool IsFloating { get; set; }

	// Host only.
	/// <summary>Whether this component has stopped the weapon's body.</summary>
	bool _isBodyFrozen;
	/// <summary>Whether nobody had the weapon in the previous step.</summary>
	bool _wasFree;
	TimeSince _sinceFree;
	Vector3 _riseStart;
	Vector3 _riseEnd;
	TimeSince _sinceRiseStart;

	readonly PickupGlow _glow = new();
	/// <summary>Whether this machine has turned the model, which has to be undone afterward.</summary>
	bool _isModelTurned;

	/// <summary>Host only. Lifts the weapon off the ground while nobody has it, and holds it there.</summary>
	void UpdateFloating()
	{
		var weapon = Weapon;
		var body = GetComponent<Rigidbody>( true );
		var isFree = weapon.IsValid() && !weapon.IsHeld && weapon.Inventory is null && !GameObject.IsDestroyed;
		if ( isFree && !_wasFree ) _sinceFree = 0;
		_wasFree = isFree;

		if ( !Spins || !isFree || !body.IsValid() )
		{
			if ( IsFloating ) IsFloating = false;
			if ( _isBodyFrozen && body.IsValid() ) body.MotionEnabled = true;
			_isBodyFrozen = false;
			return;
		}

		if ( !IsFloating )
		{
			StartFloating( body );
			return;
		}

		if ( !_isBodyFrozen )
		{
			// Something else has moved the weapon, such as a physics gun.
			IsFloating = false;
			return;
		}
		if ( body.MotionEnabled )
		{
			// A tool has picked the weapon up and let go of it. It floats again from where it lands.
			_isBodyFrozen = false;
			IsFloating = false;
			return;
		}
		if ( _sinceRiseStart <= RiseTime )
			WorldPosition = Vector3.Lerp( _riseStart, _riseEnd, Sandbox.Utility.Easing.EaseOut( _sinceRiseStart / RiseTime ) );
	}

	void StartFloating( Rigidbody body )
	{
		if ( body.MotionEnabled && body.Velocity.Length > LandedSpeed && _sinceFree < MaxLandingTime ) return;
		if ( WorldBounds() is not { } bounds ) return;
		var ground = FindGroundUnder( bounds.Center );
		body.Velocity = body.AngularVelocity = Vector3.Zero;
		body.MotionEnabled = false;
		_isBodyFrozen = true;
		GroundPoint = ground;
		IsFloating = true;
		// The weapon floats level, but keeps the direction in which it lay.
		_riseStart = WorldPosition;
		_riseEnd = WorldPosition.WithZ( ground.z + FloatHeight - LocalBounds().Mins.z );
		WorldRotation = Rotation.FromYaw( WorldRotation.Yaw() );
		_sinceRiseStart = 0;
	}

	Vector3 FindGroundUnder( Vector3 point )
	{
		var trace = Scene.Trace.Ray( point + Vector3.Up * 8, point + Vector3.Down * 2048 ).IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "player", "npc", "trigger", "weapon", "projectile", "debris", "playerclip" ).Run();
		return trace.Hit ? trace.EndPosition : point + Vector3.Down * FloatHeight;
	}

	/// <summary>Bounds of the model in its own space.</summary>
	BBox LocalBounds()
	{
		var renderer = Weapon?.DroppedGameObject?.GetComponent<SkinnedModelRenderer>( true );
		return renderer?.Model is { IsError: false } model ? model.Bounds : BBox.FromPositionAndSize( 0, 8 );
	}

	/// <summary>Null while the model hasn't loaded.</summary>
	BBox? WorldBounds()
	{
		var renderer = Weapon?.DroppedGameObject?.GetComponent<SkinnedModelRenderer>( true );
		return renderer is { Model: { IsError: false } } ? renderer.Bounds : null;
	}

	/// <summary>Runs on every machine, as the host only sends the state.</summary>
	void AnimateFloating()
	{
		var model = Weapon?.DroppedGameObject;
		var isFloating = IsFloating && model.IsValid() && Weapon is { IsHeld: false };
		if ( !isFloating )
		{
			if ( _isModelTurned && model.IsValid() ) model.LocalTransform = global::Transform.Zero;
			_isModelTurned = false;
			_glow.Remove();
			return;
		}

		// Around the middle of the model, so that it stays in place.
		_isModelTurned = true;
		var pivot = LocalBounds().Center;
		var turn = Rotation.FromYaw( Time.Now * TurnSpeed % 360 );
		var bob = MathF.Sin( Time.Now * BobFrequency * MathF.Tau ) * BobHeight;
		model.LocalTransform = new global::Transform( pivot - turn * pivot + Vector3.Up * bob, turn );

		// The glow pulses with the bobbing.
		if ( !Application.IsDedicatedServer ) _glow.Show( GroundPoint, 0.75f + 0.25f * MathF.Sin( Time.Now * BobFrequency * MathF.Tau ) );
	}
}
