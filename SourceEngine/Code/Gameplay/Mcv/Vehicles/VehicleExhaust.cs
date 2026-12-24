using System;

namespace Source1.Mcv;

/// <summary>
/// The smoke that comes out of a vehicle's exhaust while its engine runs, and the rare bang. Gasoline makes a pale haze that thickens when
/// the driver steps on it, diesel goes black when it has to pull, and both cough when they start. Every player's machine makes it, from
/// what the host says that the engine does.
/// </summary>
[Title( "Vehicle Exhaust" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleExhaust : Component
{
	/// <summary>The component of the Sandbox game that drives the vehicle.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>The component of the Sandbox game that makes the bangs.</summary>
	[Property] public Component Sounds { get; set; }
	/// <summary>What drives the vehicle instead, for a boat.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>The end of the pipe, which points out of it.</summary>
	[Property] public GameObject Pipe { get; set; }
	/// <summary>Name of the mount that has the game's particles.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>Whether the engine is a diesel, which makes darker smoke and never bangs.</summary>
	[Property] public bool IsDiesel { get; set; }
	/// <summary>The highest engine speed, in turns per minute.</summary>
	[Property] public float MaxRpm { get; set; } = 4000;
	/// <summary>How big the puffs of smoke are. A jeep's are 1.</summary>
	[Property] public float Size { get; set; } = 1;

	/// <summary>Material of the game for a puff.</summary>
	const string Smoke = "effects/vietnam/vietnam_se_smokesprite";
	/// <summary>How many puffs there can be at a time.</summary>
	const int MostPuffs = 300;
	/// <summary>About how long a puff lasts, and how long the engine coughs when it starts, in seconds.</summary>
	const float Lifetime = 1.8f, Cough = 1.5f;
	/// <summary>The furthest that one puff is from the next when the vehicle drives, in inches, and the most of them in a second.</summary>
	const float Spacing = 8, MostPerSecond = 120;

	/// <summary>
	/// An engine only bangs when a driver has held it flat out for this many seconds, and then lets go: the fuel that is left catches fire
	/// in the glowing pipe. A diesel has no spark and never does.
	/// </summary>
	const float Strain = 10;
	/// <summary>The share of its highest speed from which an engine is flat out.</summary>
	const float FlatOut = 0.95f;
	/// <summary>How long the bangs go on, in seconds, and how many there are per second.</summary>
	const float BangTime = 0.7f, BangsPerSecond = 3;

	ParticleEffect _smoke;
	/// <summary>Where the pipe was in the last frame.</summary>
	Vector3 _last;
	/// <summary>The part of a puff that is left over for the next frame.</summary>
	float _owed;
	/// <summary>How hard the engine pulls, and how much it coughs, from 0 to 1.</summary>
	float _load, _cough;
	/// <summary>How long the engine has been flat out, in seconds.</summary>
	float _strain;
	/// <summary>Whether the engine ran in the last frame, and whether it bangs now.</summary>
	bool _wasOn, _bangs;
	TimeSince _sinceStrain;

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless || !Pipe.IsValid() ) return;
		var isOn = Vehicle.Read<bool>( "IsEngineOn" );
		var isPulling = isOn && Vehicle.Read<bool>( "ThrottleDown" );
		// The Sandbox game says that the engine stands still when the wheels do.
		var rpm = Hull.IsValid() && !Hull.IsAmphibious ? Hull.Rpm : Vehicle.Read<float>( "SoundRpm" );
		var revs = (rpm / MathF.Max( MaxRpm, 1 )).Clamp( 0.15f, 1.1f );
		UpdateBangs( isPulling, revs );

		var position = Pipe.WorldPosition;
		if ( isOn && !_wasOn )
		{
			_cough = 1;
			_last = position;
		}
		_wasOn = isOn;
		_load = _load.LerpTo( isPulling ? 1 : 0, Time.Delta * 4 );
		_cough = MathF.Max( 0, _cough - Time.Delta / Cough );
		if ( isOn ) Emit( position, revs );
		_last = position;
	}

	/// <summary>Adds the puffs of one frame along the way that the pipe has gone.</summary>
	/// <param name="position">Where the end of the pipe is.</param>
	/// <param name="revs">Engine speed as a share of the highest one.</param>
	void Emit( Vector3 position, float revs )
	{
		var travel = position - _last;
		// If the pipe has gone this far at once, something has put the vehicle somewhere else.
		if ( travel.Length > 400 ) travel = Vector3.Zero;
		var speed = Time.Delta > 0 ? travel.Length / Time.Delta : 0;
		var rate = 10 + 20 * revs;
		var dense = Math.Clamp( speed / Spacing, rate, MostPerSecond );
		_owed = MathF.Min( _owed + dense * Time.Delta, 20 );
		var count = (int)_owed;
		_owed -= count;
		if ( count == 0 || !Prepare() ) return;

		var strength = MathF.Max( _load, _cough );
		var alpha = (IsDiesel ? 0.3f + 0.4f * strength : 0.16f + 0.16f * strength) * MathF.Sqrt( rate / dense );
		// The light of the sky is added to the smoke, so what looks black has to be all but that.
		var shade = IsDiesel ? MathX.Lerp( 0.12f, 0.006f, strength ) : MathX.Lerp( 0.62f, 0.5f, strength );
		// Puffs that are further apart start bigger, so that they still make one trail.
		var start = MathF.Max( 5.5f * Size, speed / dense * 1.5f );
		for ( var i = 1; i <= count && !_smoke.IsFull; i++ )
		{
			if ( _smoke.Emit( position - travel * (1 - (float)i / count), 0 ) is not { } puff ) continue;
			var gray = shade * Game.Random.Float( 0.85f, 1.15f );
			// Burnt oil makes the smoke of a gasoline engine a little blue.
			puff.Color = new Color( gray, gray, IsDiesel ? gray : gray * 1.06f, alpha * Game.Random.Float( 0.7f, 1.2f ) );
			puff.StartScale = start * Game.Random.Float( 0.8f, 1.2f );
			puff.Velocity = Pipe.WorldRotation.Forward * (30 + 130 * revs) * Game.Random.Float( 0.7f, 1.2f )
				+ travel / MathF.Max( Time.Delta, 0.001f ) * 0.2f
				+ Game.Random.VectorInSphere( 8 );
		}
	}

	/// <summary>
	/// Adds the emitter of the smoke if there is none. It is gone again once the last puff is, when the engine has stopped.
	/// </summary>
	/// <returns>Whether there is an emitter.</returns>
	bool Prepare()
	{
		if ( _smoke.IsValid() ) return true;
		_smoke = Particles.Emitter( GameObject, Smoke, MountName, additive: false, lit: true, MostPuffs );
		if ( !_smoke.IsValid() ) return false;
		_smoke.GameObject.Flags |= GameObjectFlags.NotSaved;
		_smoke.Lifetime = new ParticleFloat( Lifetime * 0.7f, Lifetime * 1.3f );
		_smoke.Damping = 2.2f;
		// The smoke is hot, so it goes up.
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
		// What is in the air stays there when the vehicle is gone.
		var owner = _smoke.AddComponent<TemporaryEffect>();
		owner.BecomeOrphan = true;
		owner.DestroyAfterSeconds = 0;
		return true;
	}

	/// <summary>Makes an engine that was flat out bang when the driver lets go.</summary>
	void UpdateBangs( bool isPulling, float revs )
	{
		if ( IsDiesel || !Sounds.IsValid() ) return;
		if ( isPulling )
			_strain = revs >= FlatOut ? _strain + Time.Delta : MathF.Max( 0, _strain - Time.Delta * 3 );
		else if ( _strain > 0 )
		{
			if ( _strain >= Strain )
			{
				_sinceStrain = 0;
				SetBangs( true );
			}
			_strain = 0;
		}
		if ( _bangs && (isPulling || _sinceStrain > BangTime) ) SetBangs( false );
	}

	/// <summary>Switches the bangs of the Sandbox game's sounds on or off.</summary>
	void SetBangs( bool on )
	{
		_bangs = on;
		Game.TypeLibrary.SetProperty( Sounds, "CrackleRate", on ? BangsPerSecond : 0f );
	}
}
