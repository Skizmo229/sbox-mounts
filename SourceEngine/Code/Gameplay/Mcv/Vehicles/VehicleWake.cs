using System;

namespace Source1.Mcv;

/// <summary>
/// The foam that a boat leaves behind, the spray at its bow, and what its jets and oars throw up. Everybody's own machine makes it, from where the boat is and
/// what the host says that the jets do.
/// </summary>
[Title( "Vehicle Wake" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleWake : Component
{
	[Property] public VehicleHull Hull { get; set; }
	[Property] public string MountName { get; set; }

	const string Foam = "effects/splashwake1", Spray = "effects/splash4", Mist = "effects/splash1", Rush = "Vietnam_Ambience_WaterStream_Loop";
	const int MostFoam = 420, MostSpray = 420, MostMist = 260;
	/// <summary>In inches a second: the speed at which it starts to throw up water, and the one from which there isn't any more of it.</summary>
	const float Gentle = 70, Full = 540;
	/// <summary>How far one patch of foam is from the next, in inches, and how many seconds they last.</summary>
	const float Spacing = 34, FoamTime = 5;
	/// <summary>In inches per second squared.</summary>
	const float Gravity = 386;

	ParticleEffect _foam, _spray, _mist;
	SoundHandle _rush;
	Vector3 _last;
	float _owedFoam, _owedSpray, _owedMist;
	float? _level;
	TimeUntil _nextLook;

	protected override void OnDisabled() => _rush?.Stop( 0.5f );

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless || !Hull.IsValid() || Hull.Sections.Count < 2 || Time.Delta <= 0 ) return;
		if ( _nextLook )
		{
			_nextLook = 0.1f;
			_level = Hull.Level;
		}
		var travel = WorldPosition - _last;
		_last = WorldPosition;
		// Something put it somewhere else.
		if ( travel.Length > 400 ) return;
		var velocity = travel / Time.Delta;
		var speed = velocity.WithZ( 0 ).Length;
		var share = ((speed - Gentle) / (Full - Gentle)).Clamp( 0, 1 );
		var front = _level is { } level ? FindFront( level ) : null;
		UpdateRush( front is null ? 0 : share );
		if ( front is not { } bow ) return;
		if ( share > 0 || Hull.Thrust > 0.1f ) LeaveFoam( _level.Value, speed, share );
		if ( share > 0 ) ThrowSpray( bow, velocity, share );
		if ( Hull.Thrust > 0.15f ) ThrowMist( _level.Value, velocity );
	}

	/// <summary>How high the water is around it, as last looked for. Nothing when it is out of it.</summary>
	internal float? Surface => _level;

	/// <summary>Where a blade goes in or comes out of the water: a ring of foam, and a few drops that the size of it throws up.</summary>
	internal void Dip( Vector3 at, Vector3 velocity, float size )
	{
		if ( Application.IsHeadless ) return;
		if ( Prepare( ref _foam, Foam, MostFoam, FoamTime * 0.6f, 0.5f ) && !_foam.IsFull && _foam.Emit( at + Vector3.Up * Game.Random.Float( 0.4f, 1.2f ), 0 ) is { } ring )
		{
			ring.Angles = new Angles( -90, Game.Random.Float( 0, 360 ), 0 );
			ring.StartScale = 22 + 18 * size;
			ring.Color = Color.White.WithAlpha( 0.12f + 0.2f * size );
			ring.Velocity = velocity.WithZ( 0 ) * 0.2f;
		}
		if ( !Prepare( ref _spray, Spray, MostSpray, 0.9f, 1 ) ) return;
		for ( var i = 0; i < 2 + (int)(4 * size) && !_spray.IsFull; i++ )
		{
			if ( _spray.Emit( at + Game.Random.VectorInSphere( 6 ).WithZ( 0 ), 0 ) is not { } drop ) continue;
			drop.StartScale = Game.Random.Float( 4, 9 ) * (0.6f + 0.6f * size);
			drop.Color = Color.White.WithAlpha( Game.Random.Float( 0.25f, 0.5f ) );
			drop.Velocity = velocity * 0.5f + Game.Random.VectorInSphere( 25 ).WithZ( 0 ) + Vector3.Up * Game.Random.Float( 20, 55 ) * (0.4f + size);
		}
	}

	/// <summary>Where its bottom first meets the water, and how wide it is there. Nothing for one that is in the air.</summary>
	(Vector3 Middle, float Width)? FindFront( float level )
	{
		for ( var i = Hull.Sections.Count - 1; i >= 0; i-- )
		{
			var section = Hull.Sections[i];
			var keel = WorldTransform.PointToWorld( new Vector3( section.x, 0, section.y ) );
			if ( keel.z < level ) return (keel.WithZ( level ), section.z * ((level - keel.z) / MathF.Max( section.w - section.y, 1 )).Clamp( 0.15f, 1 ));
		}
		return null;
	}

	void LeaveFoam( float level, float speed, float share )
	{
		_owedFoam = MathF.Min( _owedFoam + MathF.Max( speed / Spacing, 7 * Hull.Thrust ) * Time.Delta, 8 );
		if ( _owedFoam < 1 || !Prepare( ref _foam, Foam, MostFoam, FoamTime, 0.5f ) ) return;
		var stern = Hull.Sections[0];
		for ( ; _owedFoam >= 1; _owedFoam-- )
			foreach ( var side in new[] { 1, -1 } )
			{
				// One at each corner, which drifts outwards, and the water of the jets between them.
				Lay( new Vector3( stern.x, stern.z * 0.85f * side, 0 ), WorldRotation.Left * side * (14 + 26 * share), 52, 0.08f + 0.24f * share );
				Lay( new Vector3( stern.x - 30 - 50 * Hull.Thrust, stern.z * 0.4f * side, 0 ), Vector3.Zero, 66, 0.1f + 0.24f * Hull.Thrust );
			}

		void Lay( Vector3 place, Vector3 drift, float size, float alpha )
		{
			if ( _foam.IsFull ) return;
			var at = WorldTransform.PointToWorld( place ).WithZ( level + Game.Random.Float( 0.4f, 1.4f ) ) + Game.Random.VectorInSphere( 26 ).WithZ( 0 );
			if ( _foam.Emit( at, 0 ) is not { } puff ) return;
			// They lie flat on the water.
			puff.Angles = new Angles( -90, Game.Random.Float( 0, 360 ), 0 );
			puff.StartScale = size * Game.Random.Float( 0.6f, 1.5f );
			puff.Color = Color.White.WithAlpha( alpha * Game.Random.Float( 0.4f, 1.3f ) );
			puff.Velocity = drift.WithZ( 0 ) * Game.Random.Float( 0.5f, 1.5f );
		}
	}

	/// <summary>Sheets of water that its bottom throws to both sides.</summary>
	void ThrowSpray( (Vector3 Middle, float Width) bow, Vector3 velocity, float share )
	{
		_owedSpray = MathF.Min( _owedSpray + (10 + 80 * share) * Time.Delta, 10 );
		if ( _owedSpray < 1 || !Prepare( ref _spray, Spray, MostSpray, 0.9f, 1 ) ) return;
		for ( ; _owedSpray >= 1; _owedSpray-- )
			foreach ( var side in new[] { 1, -1 } )
			{
				if ( _spray.IsFull ) return;
				var outwards = (WorldRotation.Left * side).WithZ( 0 ).Normal;
				var at = bow.Middle + outwards * bow.Width * Game.Random.Float( 0.8f, 1.1f ) - WorldRotation.Forward.WithZ( 0 ) * Game.Random.Float( 0, 70 );
				if ( _spray.Emit( at, 0 ) is not { } drop ) continue;
				drop.StartScale = Game.Random.Float( 12, 22 ) * (0.7f + 0.8f * share);
				drop.Color = Color.White.WithAlpha( Game.Random.Float( 0.25f, 0.5f ) * (0.5f + 0.5f * share) );
				drop.Velocity = velocity.WithZ( 0 ) * 0.45f + outwards * (40 + 170 * share) * Game.Random.Float( 0.6f, 1.2f ) + Vector3.Up * (35 + 85 * share) * Game.Random.Float( 0.5f, 1.2f );
			}
	}

	void ThrowMist( float level, Vector3 velocity )
	{
		_owedMist = MathF.Min( _owedMist + 34 * Hull.Thrust * Time.Delta, 6 );
		if ( _owedMist < 1 || !Prepare( ref _mist, Mist, MostMist, 0.8f, 1 ) ) return;
		var behind = WorldRotation.Backward.WithZ( 0 ).Normal * (Hull.IsAstern ? -0.5f : 1);
		for ( ; _owedMist >= 1; _owedMist-- )
			foreach ( var nozzle in Hull.Nozzles )
			{
				if ( _mist.IsFull ) return;
				var at = WorldTransform.PointToWorld( nozzle );
				if ( _mist.Emit( (at + behind * 20).WithZ( MathF.Max( at.z, level ) ) + Game.Random.VectorInSphere( 5 ), 0 ) is not { } drop ) continue;
				drop.StartScale = Game.Random.Float( 16, 30 );
				drop.Color = Color.White.WithAlpha( Game.Random.Float( 0.3f, 0.55f ) * Hull.Thrust );
				drop.Velocity = velocity.WithZ( 0 ) * 0.3f + behind * Game.Random.Float( 120, 240 ) * Hull.Thrust + Vector3.Up * Game.Random.Float( 40, 120 ) * Hull.Thrust + Game.Random.VectorInSphere( 30 );
			}
	}

	/// <summary>It is gone again once the last of it is, when nothing more comes.</summary>
	bool Prepare( ref ParticleEffect effect, string material, int most, float lifetime, float fade )
	{
		if ( effect.IsValid() ) return true;
		effect = Particles.Emitter( GameObject, material, MountName, additive: false, lit: true, most );
		if ( !effect.IsValid() ) return false;
		effect.GameObject.Flags |= GameObjectFlags.NotSaved;
		effect.Lifetime = new ParticleFloat( lifetime * 0.7f, lifetime * 1.2f );
		effect.ApplyShape = true;
		effect.Scale = WeaponEffects.LinearOverLife( 1, 4 );
		effect.ApplyAlpha = true;
		effect.Alpha = WeaponEffects.LinearOverLife( 1, 0 );
		var renderer = effect.GetComponent<ParticleSpriteRenderer>();
		if ( material == Foam ) renderer.Alignment = ParticleSpriteRenderer.BillboardAlignment.Particle;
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
		// What is on the water stays there when the boat goes.
		var owner = effect.AddComponent<TemporaryEffect>();
		owner.BecomeOrphan = true;
		owner.DestroyAfterSeconds = 0;
		return true;
	}

	/// <summary>The sound of water along the hull, over and over for as long as it moves.</summary>
	void UpdateRush( float share )
	{
		if ( share <= 0.02f )
		{
			if ( _rush.IsValid() ) _rush.Stop( 0.5f );
			_rush = null;
			return;
		}
		if ( !_rush.IsValid() || _rush.IsStopped )
		{
			if ( Sounds.Sound( Rush, MountName ) is not { } sound ) return;
			_rush = GameObject.PlaySound( sound );
		}
		if ( _rush is null ) return;
		_rush.Volume = 0.15f + 0.5f * share;
		_rush.Pitch = 0.9f + 0.35f * share;
	}
}
