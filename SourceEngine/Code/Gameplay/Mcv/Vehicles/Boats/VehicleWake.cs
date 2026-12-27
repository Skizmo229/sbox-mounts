using System;

namespace Source1.Mcv;

/// <summary>The foam, bow spray and jet mist of a boat, and the splashes of its oars. Every machine makes its own.</summary>
[Title( "Vehicle Wake" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleWake : Component
{
	// Materials and a sound of the game.
	const string FoamMaterial = "effects/splashwake1";
	const string SprayMaterial = "effects/splash4";
	const string MistMaterial = "effects/splash1";
	const string RushSound = "Vietnam_Ambience_WaterStream_Loop";
	const int MaxFoam = 420;
	const int MaxSpray = 420;
	const int MaxMist = 260;
	/// <summary>Speed from which the boat throws up water, in inches per second.</summary>
	const float MinWakeSpeed = 70;
	/// <summary>Speed from which there is no more of it, in inches per second.</summary>
	const float FullWakeSpeed = 540;
	/// <summary>Distance between patches of foam, in inches.</summary>
	const float FoamSpacing = 34;
	const float FoamLifetime = 5;
	/// <summary>In inches per second squared.</summary>
	const float Gravity = 386;

	/// <summary>The hull that the wake is for.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>Name of the mount that has the game's particles and sounds.</summary>
	[Property] public string MountName { get; set; }

	ParticleEffect _foam, _spray, _mist;
	SoundHandle _rush;
	/// <summary>Position in the last frame.</summary>
	Vector3 _lastPosition;
	// Particles that are due. The fraction of one is left for the next frame.
	float _pendingFoam, _pendingSpray, _pendingMist;
	float? _waterLevel;
	TimeUntil _nextWaterCheck;

	protected override void OnDisabled() => _rush?.Stop( 0.5f );

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless || !Hull.IsValid() || Hull.Sections.Count < 2 || Time.Delta <= 0 ) return;
		if ( _nextWaterCheck )
		{
			_nextWaterCheck = 0.1f;
			_waterLevel = Hull.WaterLevel;
		}
		var travel = WorldPosition - _lastPosition;
		_lastPosition = WorldPosition;
		// Something has moved the boat to another place.
		if ( travel.Length > 400 ) return;
		var velocity = travel / Time.Delta;
		var speed = velocity.WithZ( 0 ).Length;
		var intensity = ((speed - MinWakeSpeed) / (FullWakeSpeed - MinWakeSpeed)).Clamp( 0, 1 );
		var front = _waterLevel is { } level ? FindWettedBow( level ) : null;
		UpdateRushSound( front is null ? 0 : intensity );
		if ( front is not { } bow ) return;
		if ( intensity > 0 || Hull.Thrust > 0.1f ) EmitFoam( _waterLevel.Value, speed, intensity );
		if ( intensity > 0 ) EmitSpray( bow, velocity, intensity );
		if ( Hull.Thrust > 0.15f ) EmitMist( _waterLevel.Value, velocity );
	}

	/// <summary>Height of the water around the boat when it was last looked for, or null while the boat is out of it.</summary>
	internal float? WaterLevel => _waterLevel;

	/// <summary>Makes a ring of foam and a few drops where a blade enters or leaves the water.</summary>
	/// <param name="velocity">Velocity of the blade in inches per second.</param>
	/// <param name="size">From 0 to 1.</param>
	internal void Splash( Vector3 position, Vector3 velocity, float size )
	{
		if ( Application.IsHeadless ) return;
		if ( EnsureEmitter( ref _foam, FoamMaterial, MaxFoam, FoamLifetime * 0.6f ) && !_foam.IsFull
			&& _foam.Emit( position + Vector3.Up * Game.Random.Float( 0.4f, 1.2f ), 0 ) is { } ring )
		{
			ring.Angles = new Angles( -90, Game.Random.Float( 0, 360 ), 0 );
			ring.StartScale = 22 + 18 * size;
			ring.Color = Color.White.WithAlpha( 0.12f + 0.2f * size );
			ring.Velocity = velocity.WithZ( 0 ) * 0.2f;
		}
		if ( !EnsureEmitter( ref _spray, SprayMaterial, MaxSpray, 0.9f ) ) return;
		for ( var i = 0; i < 2 + (int)(4 * size) && !_spray.IsFull; i++ )
		{
			if ( _spray.Emit( position + Game.Random.VectorInSphere( 6 ).WithZ( 0 ), 0 ) is not { } drop ) continue;
			drop.StartScale = Game.Random.Float( 4, 9 ) * (0.6f + 0.6f * size);
			drop.Color = Color.White.WithAlpha( Game.Random.Float( 0.25f, 0.5f ) );
			drop.Velocity = velocity * 0.5f + Game.Random.VectorInSphere( 25 ).WithZ( 0 )
				+ Vector3.Up * Game.Random.Float( 20, 55 ) * (0.4f + size);
		}
	}

	/// <summary>Where the keel first meets the water.</summary>
	/// <param name="HalfWidth">Of the bottom at the surface there, in inches.</param>
	readonly record struct WettedBow( Vector3 Position, float HalfWidth );

	/// <summary>Finds where the keel first meets the water. Null for a boat in the air.</summary>
	WettedBow? FindWettedBow( float level )
	{
		for ( var i = Hull.Sections.Count - 1; i >= 0; i-- )
		{
			HullSection section = Hull.Sections[i];
			var keel = WorldTransform.PointToWorld( new Vector3( section.X, 0, section.KeelHeight ) );
			if ( keel.z >= level ) continue;
			var wettedFraction = ((level - keel.z) / MathF.Max( section.ChineHeight - section.KeelHeight, 1 )).Clamp( 0.15f, 1 );
			return new( keel.WithZ( level ), section.HalfWidth * wettedFraction );
		}
		return null;
	}

	/// <summary>Lays foam on the water behind the boat.</summary>
	/// <param name="speed">In inches per second.</param>
	/// <param name="intensity">How much water the boat throws up, from 0 to 1.</param>
	void EmitFoam( float level, float speed, float intensity )
	{
		_pendingFoam = MathF.Min( _pendingFoam + MathF.Max( speed / FoamSpacing, 7 * Hull.Thrust ) * Time.Delta, 8 );
		if ( _pendingFoam < 1 || !EnsureEmitter( ref _foam, FoamMaterial, MaxFoam, FoamLifetime ) ) return;
		HullSection stern = Hull.Sections[0];
		for ( ; _pendingFoam >= 1; _pendingFoam-- )
			foreach ( var side in new[] { 1, -1 } )
			{
				// One patch at each corner of the stern, which drifts outwards, and one from the jets between them.
				var toSide = WorldRotation.Left * side;
				var corner = new Vector3( stern.X, stern.HalfWidth * 0.85f * side, 0 );
				Lay( corner, toSide * (14 + 26 * intensity), 52, 0.08f + 0.24f * intensity );
				var behind = new Vector3( stern.X - 30 - 50 * Hull.Thrust, stern.HalfWidth * 0.4f * side, 0 );
				Lay( behind, Vector3.Zero, 66, 0.1f + 0.24f * Hull.Thrust );
			}

		void Lay( Vector3 place, Vector3 drift, float size, float alpha )
		{
			if ( _foam.IsFull ) return;
			var height = level + Game.Random.Float( 0.4f, 1.4f );
			var at = WorldTransform.PointToWorld( place ).WithZ( height ) + Game.Random.VectorInSphere( 26 ).WithZ( 0 );
			if ( _foam.Emit( at, 0 ) is not { } puff ) return;
			// Flat on the water.
			puff.Angles = new Angles( -90, Game.Random.Float( 0, 360 ), 0 );
			puff.StartScale = size * Game.Random.Float( 0.6f, 1.5f );
			puff.Color = Color.White.WithAlpha( alpha * Game.Random.Float( 0.4f, 1.3f ) );
			puff.Velocity = drift.WithZ( 0 ) * Game.Random.Float( 0.5f, 1.5f );
		}
	}

	/// <summary>Throws up the sheets of water that the bottom pushes to both sides.</summary>
	/// <param name="velocity">Velocity of the boat in inches per second.</param>
	/// <param name="intensity">How much water the boat throws up, from 0 to 1.</param>
	void EmitSpray( WettedBow bow, Vector3 velocity, float intensity )
	{
		_pendingSpray = MathF.Min( _pendingSpray + (10 + 80 * intensity) * Time.Delta, 10 );
		if ( _pendingSpray < 1 || !EnsureEmitter( ref _spray, SprayMaterial, MaxSpray, 0.9f ) ) return;
		for ( ; _pendingSpray >= 1; _pendingSpray-- )
			foreach ( var side in new[] { 1, -1 } )
			{
				if ( _spray.IsFull ) return;
				var outwards = (WorldRotation.Left * side).WithZ( 0 ).Normal;
				var at = bow.Position + outwards * bow.HalfWidth * Game.Random.Float( 0.8f, 1.1f )
					- WorldRotation.Forward.WithZ( 0 ) * Game.Random.Float( 0, 70 );
				if ( _spray.Emit( at, 0 ) is not { } drop ) continue;
				drop.StartScale = Game.Random.Float( 12, 22 ) * (0.7f + 0.8f * intensity);
				drop.Color = Color.White.WithAlpha( Game.Random.Float( 0.25f, 0.5f ) * (0.5f + 0.5f * intensity) );
				drop.Velocity = velocity.WithZ( 0 ) * 0.45f
					+ outwards * (40 + 170 * intensity) * Game.Random.Float( 0.6f, 1.2f )
					+ Vector3.Up * (35 + 85 * intensity) * Game.Random.Float( 0.5f, 1.2f );
			}
	}

	/// <summary>Throws up the water that comes out of the jets.</summary>
	void EmitMist( float level, Vector3 velocity )
	{
		_pendingMist = MathF.Min( _pendingMist + 34 * Hull.Thrust * Time.Delta, 6 );
		if ( _pendingMist < 1 || !EnsureEmitter( ref _mist, MistMaterial, MaxMist, 0.8f ) ) return;
		var behind = WorldRotation.Backward.WithZ( 0 ).Normal * (Hull.IsAstern ? -0.5f : 1);
		for ( ; _pendingMist >= 1; _pendingMist-- )
			foreach ( var nozzle in Hull.Nozzles )
			{
				if ( _mist.IsFull ) return;
				var at = WorldTransform.PointToWorld( nozzle );
				var place = (at + behind * 20).WithZ( MathF.Max( at.z, level ) ) + Game.Random.VectorInSphere( 5 );
				if ( _mist.Emit( place, 0 ) is not { } drop ) continue;
				drop.StartScale = Game.Random.Float( 16, 30 );
				drop.Color = Color.White.WithAlpha( Game.Random.Float( 0.3f, 0.55f ) * Hull.Thrust );
				drop.Velocity = velocity.WithZ( 0 ) * 0.3f
					+ behind * Game.Random.Float( 120, 240 ) * Hull.Thrust
					+ Vector3.Up * Game.Random.Float( 40, 120 ) * Hull.Thrust
					+ Game.Random.VectorInSphere( 30 );
			}
	}

	/// <summary>Adds the emitter of one kind of particle if there is none. An emitter goes away with its last particle.</summary>
	/// <param name="lifetime">Mean lifetime of a particle in seconds.</param>
	/// <returns>Whether there is an emitter.</returns>
	bool EnsureEmitter( ref ParticleEffect effect, string material, int maxParticles, float lifetime )
	{
		if ( effect.IsValid() ) return true;
		effect = Particles.Emitter( GameObject, material, MountName, additive: false, lit: true, maxParticles );
		if ( !effect.IsValid() ) return false;
		effect.GameObject.Flags |= GameObjectFlags.NotSaved;
		effect.Lifetime = new ParticleFloat( lifetime * 0.7f, lifetime * 1.2f );
		effect.ApplyShape = true;
		effect.Scale = WeaponEffects.LinearOverLife( 1, 4 );
		effect.ApplyAlpha = true;
		effect.Alpha = WeaponEffects.LinearOverLife( 1, 0 );
		var renderer = effect.GetComponent<ParticleSpriteRenderer>();
		// Foam lies on the water. Drops face the camera and fall.
		if ( material == FoamMaterial ) renderer.Alignment = ParticleSpriteRenderer.BillboardAlignment.Particle;
		else
		{
			effect.Force = true;
			effect.ForceDirection = Vector3.Down * Gravity * 0.6f;
			effect.ApplyRotation = true;
			effect.InitialRoll = new ParticleFloat( 0, 360 );
			renderer.DepthFeather = 6;
			renderer.CameraFadeNear = 10;
			renderer.CameraFadeFar = 40;
		}
		// Foam and drops stay when the boat is removed.
		var owner = effect.AddComponent<TemporaryEffect>();
		owner.BecomeOrphan = true;
		owner.DestroyAfterSeconds = 0;
		return true;
	}

	/// <summary>Plays the sound of water along the hull while the boat moves.</summary>
	/// <param name="intensity">How much water the boat throws up, from 0 to 1.</param>
	void UpdateRushSound( float intensity )
	{
		if ( intensity <= 0.02f )
		{
			if ( _rush.IsValid() ) _rush.Stop( 0.5f );
			_rush = null;
			return;
		}
		if ( !_rush.IsValid() || _rush.IsStopped )
		{
			if ( Sounds.Sound( RushSound, MountName ) is not { } sound ) return;
			_rush = GameObject.PlaySound( sound );
		}
		if ( _rush is null ) return;
		_rush.Volume = 0.15f + 0.5f * intensity;
		_rush.Pitch = 0.9f + 0.35f * intensity;
	}
}
