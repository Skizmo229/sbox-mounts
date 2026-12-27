using System;

namespace Source1.Mcv;

/// <summary>The smoke of a vehicle's exhaust and its rare backfires. Every machine makes its own.</summary>
/// <remarks>Gasoline makes a pale haze that thickens under load, and diesel smoke goes black. Both puff when the engine starts.</remarks>
[Title( "Vehicle Exhaust" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleExhaust : Component
{
	/// <summary>A material of the game.</summary>
	const string SmokeMaterial = "effects/vietnam/vietnam_se_smokesprite";
	const int MaxPuffs = 300;
	/// <summary>Mean lifetime of a puff in seconds.</summary>
	const float PuffLifetime = 1.8f;
	/// <summary>Time that an engine smokes more after it starts, in seconds.</summary>
	const float CoughTime = 1.5f;
	/// <summary>Distance between puffs behind a moving vehicle, in inches, as far as <see cref="MaxPuffsPerSecond"/> allows.</summary>
	const float MaxPuffSpacing = 8;
	const float MaxPuffsPerSecond = 120;

	/// <summary>
	/// Seconds flat out after which an engine backfires when the throttle closes, as leftover fuel burns in the hot pipe.
	/// </summary>
	const float BackfireLoadTime = 10;
	/// <summary>Engine speed that counts as flat out, as a fraction of the highest one.</summary>
	const float FullLoadRevs = 0.95f;
	/// <summary>In seconds.</summary>
	const float BackfireDuration = 0.7f;
	const float BackfiresPerSecond = 3;

	/// <summary>The Sandbox game's component that drives the vehicle.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>The Sandbox game's component that plays the bangs.</summary>
	[Property] public Component Sounds { get; set; }
	/// <summary>For a boat: the hull, which has the engine's speed.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>The end of the pipe, which points out of it.</summary>
	[Property] public GameObject Pipe { get; set; }
	/// <summary>Name of the mount that has the game's particles.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>Whether the engine is a diesel, which smokes darker and has no spark to backfire.</summary>
	[Property] public bool IsDiesel { get; set; }
	/// <summary>Highest engine speed in rpm.</summary>
	[Property] public float MaxRpm { get; set; } = 4000;
	/// <summary>Size of the puffs. A jeep's are 1.</summary>
	[Property] public float Size { get; set; } = 1;

	ParticleEffect _smoke;
	/// <summary>Position of the pipe in the last frame.</summary>
	Vector3 _lastPosition;
	/// <summary>Puffs that are due. The fraction of one is left for the next frame.</summary>
	float _pendingPuffs;
	/// <summary>From 0 to 1.</summary>
	float _load;
	/// <summary>Extra smoke of an engine that has just started, from 0 to 1.</summary>
	float _cough;
	/// <summary>Time that the engine has been flat out, in seconds.</summary>
	float _fullLoadTime;
	bool _wasOn;
	bool _isBackfiring;
	TimeSince _sinceFullLoad;

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless || !Pipe.IsValid() ) return;
		var isOn = Vehicle.Read<bool>( "IsEngineOn" );
		var isPulling = isOn && Vehicle.Read<bool>( "ThrottleDown" );
		var revs = (SandboxVehicle.ReadRpm( Vehicle, Hull ) / MathF.Max( MaxRpm, 1 )).Clamp( 0.15f, 1.1f );
		UpdateBackfire( isPulling, revs );

		var position = Pipe.WorldPosition;
		if ( isOn && !_wasOn )
		{
			_cough = 1;
			_lastPosition = position;
		}
		_wasOn = isOn;
		_load = _load.LerpTo( isPulling ? 1 : 0, Time.Delta * 4 );
		_cough = MathF.Max( 0, _cough - Time.Delta / CoughTime );
		if ( isOn ) EmitPuffs( position, revs );
		_lastPosition = position;
	}

	/// <summary>Emits the puffs of one frame along the way that the pipe has moved.</summary>
	/// <param name="revs">Engine speed as a fraction of the highest one.</param>
	void EmitPuffs( Vector3 position, float revs )
	{
		var travel = position - _lastPosition;
		// Something has moved the vehicle to another place.
		if ( travel.Length > 400 ) travel = Vector3.Zero;
		var speed = Time.Delta > 0 ? travel.Length / Time.Delta : 0;
		var idlePuffRate = 10 + 20 * revs;
		var puffRate = Math.Clamp( speed / MaxPuffSpacing, idlePuffRate, MaxPuffsPerSecond );
		_pendingPuffs = MathF.Min( _pendingPuffs + puffRate * Time.Delta, 20 );
		var count = (int)_pendingPuffs;
		_pendingPuffs -= count;
		if ( count == 0 || !EnsureEmitter() ) return;

		var strength = MathF.Max( _load, _cough );
		var alpha = (IsDiesel ? 0.3f + 0.4f * strength : 0.16f + 0.16f * strength) * MathF.Sqrt( idlePuffRate / puffRate );
		// Sky light is added to the smoke, so to look black it has to be even darker.
		var shade = IsDiesel ? MathX.Lerp( 0.12f, 0.006f, strength ) : MathX.Lerp( 0.62f, 0.5f, strength );
		// Puffs that are further apart start bigger, to keep the trail closed.
		var start = MathF.Max( 5.5f * Size, speed / puffRate * 1.5f );
		for ( var i = 1; i <= count && !_smoke.IsFull; i++ )
		{
			if ( _smoke.Emit( position - travel * (1 - (float)i / count), 0 ) is not { } puff ) continue;
			var gray = shade * Game.Random.Float( 0.85f, 1.15f );
			// Burnt oil makes gasoline smoke a little blue.
			puff.Color = new Color( gray, gray, IsDiesel ? gray : gray * 1.06f, alpha * Game.Random.Float( 0.7f, 1.2f ) );
			puff.StartScale = start * Game.Random.Float( 0.8f, 1.2f );
			puff.Velocity = Pipe.WorldRotation.Forward * (30 + 130 * revs) * Game.Random.Float( 0.7f, 1.2f )
				+ travel / MathF.Max( Time.Delta, 0.001f ) * 0.2f
				+ Game.Random.VectorInSphere( 8 );
		}
	}

	/// <summary>Adds the emitter if there is none. It goes away with its last puff after the engine has stopped.</summary>
	/// <returns>Whether there is an emitter.</returns>
	bool EnsureEmitter()
	{
		if ( _smoke.IsValid() ) return true;
		_smoke = Particles.Emitter( GameObject, SmokeMaterial, MountName, additive: false, lit: true, MaxPuffs );
		if ( !_smoke.IsValid() ) return false;
		_smoke.GameObject.Flags |= GameObjectFlags.NotSaved;
		_smoke.Lifetime = new ParticleFloat( PuffLifetime * 0.7f, PuffLifetime * 1.3f );
		_smoke.Damping = 2.2f;
		// Hot smoke rises.
		_smoke.Force = true;
		_smoke.ForceDirection = Vector3.Up * 32;
		_smoke.ApplyShape = true;
		_smoke.Scale = WeaponEffects.LinearOverLife( 1, 6 );
		_smoke.ApplyAlpha = true;
		_smoke.Alpha = WeaponEffects.LinearOverLife( 1, 0 );
		_smoke.ApplyRotation = true;
		_smoke.InitialRoll = new ParticleFloat( 0, 360 );
		var renderer = _smoke.GetComponent<ParticleSpriteRenderer>();
		renderer.DepthFeather = 8;
		renderer.CameraFadeNear = 12;
		renderer.CameraFadeFar = 48;
		// Smoke stays when the vehicle is removed.
		var owner = _smoke.AddComponent<TemporaryEffect>();
		owner.BecomeOrphan = true;
		owner.DestroyAfterSeconds = 0;
		return true;
	}

	void UpdateBackfire( bool isPulling, float revs )
	{
		if ( IsDiesel || !Sounds.IsValid() ) return;
		if ( isPulling )
			_fullLoadTime = revs >= FullLoadRevs ? _fullLoadTime + Time.Delta : MathF.Max( 0, _fullLoadTime - Time.Delta * 3 );
		else if ( _fullLoadTime > 0 )
		{
			if ( _fullLoadTime >= BackfireLoadTime )
			{
				_sinceFullLoad = 0;
				SetBackfiring( true );
			}
			_fullLoadTime = 0;
		}
		if ( _isBackfiring && (isPulling || _sinceFullLoad > BackfireDuration) ) SetBackfiring( false );
	}

	/// <summary>Turns the bangs of the Sandbox game's sounds on or off.</summary>
	void SetBackfiring( bool on )
	{
		_isBackfiring = on;
		Game.TypeLibrary.SetProperty( Sounds, "CrackleRate", on ? BackfiresPerSecond : 0f );
	}
}
