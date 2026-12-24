using System;
using Sandbox.ModelEditor.Nodes;

namespace Source1.Mcv;

/// <summary>
/// What becomes of a vehicle that is shot at or driven into things. The engine's prop has the health: it takes what bullets and blasts do,
/// shows everybody how much the host has left, and goes to pieces when that is nothing. This adds what crashes do, and the blast and the
/// fire at the end.
/// </summary>
[Title( "Vehicle Health" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleHealth : Component, Component.ICollisionListener, IArmored
{
	/// <summary>Who is aboard and gets hurt when the vehicle blows up.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>Degrees to the left that the pieces of the wreck are turned, as the models that the vehicle is made of are.</summary>
	[Property] public float WreckYaw { get; set; }
	/// <summary>Paths of the wreck's models that aren't burnt yet, and have to be blackened.</summary>
	[Property] public List<string> Charred { get; set; } = [];

	/// <summary>
	/// The game has no driving, so these numbers are this mount's own. A crash costs more with the square of the speed that it takes off,
	/// as the energy in it does: half of the health for a wall at 60 miles per hour, and nothing below 10. In inches per second.
	/// </summary>
	const float HalvingSpeed = 60 * 17.6f, HarmlessSpeed = 10 * 17.6f;
	/// <summary>
	/// How fast the speed has to change for a crash, in inches per second squared. This is five times gravity, and nothing but a crash does
	/// it.
	/// </summary>
	const float Sharp = 1930;
	/// <summary>
	/// How long after a blast or a touch a change of speed still counts as caused by it, and how long the wreck burns, in seconds.
	/// </summary>
	const float Aftermath = 0.2f, BurnTime = 45;
	/// <summary>
	/// The fastest that a blast throws the wreck and its smaller pieces, in inches per second, and turns them, in radians per second.
	/// </summary>
	const float WreckSpeed = 260, PieceSpeed = 600, WreckSpin = 1.5f;
	/// <summary>Color of a piece that has been blackened.</summary>
	static readonly Color Soot = new( 0.13f, 0.12f, 0.11f );

	Prop _prop;
	/// <summary>Velocity in the last tick, and how much the crash that is going on has changed it so far.</summary>
	Vector3 _velocity, _jolt;
	/// <summary>Speed before that crash.</summary>
	float _speedBefore;
	/// <summary>How long ago the vehicle last touched something, and how long ago a blast last hurt it.</summary>
	TimeSince _sinceTouch = 10, _sinceBlast = 10;

	/// <summary>The blast of the vehicle when it blows up.</summary>
	ModelPropData Blast => _prop.Model.GetData<ModelPropData>();

	/// <summary>How much more damage the vehicle takes.</summary>
	internal float Health => _prop.IsValid() ? MathF.Max( _prop.Health, 0 ) : 0;
	/// <summary>How much damage a new vehicle takes.</summary>
	internal float MaxHealth => _prop.IsValid() ? _prop.Model?.Data?.Health ?? 0 : 0;

	protected override void OnStart()
	{
		_prop = GetComponent<Prop>();
		if ( !_prop.IsValid() ) return;
		_prop.OnPropTakeDamage += hit =>
		{
			if ( hit.Tags.Has( DamageTags.Explosion ) ) _sinceBlast = 0;
			// The engine's own idea of what bumps do would come on top of the one here.
			if ( hit.Tags.Has( "impact" ) ) hit.Damage = 0;
		};
		_prop.OnPropBreak += () =>
		{
			Crew?.BlowUp( Blast.ExplosionDamage, _prop.LastAttacker );
			// A vehicle with pieces blows up once they are there.
			if ( _prop.Model.GetData<ModelBreakPiece[]>() is null ) Explode();
		};
		_prop.OnGibsCreated += pieces =>
		{
			if ( Networking.IsHost ) BlowApart( pieces );
		};
	}

	/// <summary>Turns, blackens and burns the pieces of the wreck, and has the blast throw them about.</summary>
	void BlowApart( List<Gib> pieces )
	{
		foreach ( var piece in pieces )
		{
			piece.WorldRotation = WorldRotation * Rotation.FromYaw( WreckYaw );
			if ( Charred.Contains( piece.Model?.ResourcePath, StringComparer.OrdinalIgnoreCase ) ) piece.Tint = Soot;
		}
		if ( pieces.FirstOrDefault() is { } wreck ) PropFire.Ignite( wreck, BurnTime );
		Explode();
		// A blast pushes once for every part of a collision, and a bus has 140 of them. That would throw it over a house.
		foreach ( var body in pieces.Select( piece => piece.GetComponent<Rigidbody>() ).Where( body => body.IsValid() ) )
		{
			body.Velocity = body.Velocity.ClampLength( body.GameObject == pieces[0].GameObject ? WreckSpeed : PieceSpeed );
			body.AngularVelocity = body.AngularVelocity.ClampLength( WreckSpin );
		}
	}

	/// <summary>The blast of the vehicle.</summary>
	void Explode() => new Explosion
	{
		Source = GameObject,
		Attacker = _prop.LastAttacker,
		Position = WorldPosition,
		ForceScale = 1,
		Damage = Blast.ExplosionDamage,
		Radius = Blast.ExplosionRadius
	}.Spawn();

	void ICollisionListener.OnCollisionStart( Collision collision ) => _sinceTouch = 0;

	/// <summary>Has a cannon's shell do its damage where it hits, which armor doesn't make any less.</summary>
	void IArmored.Pierce( float damage, GameObject attacker, Vector3 position )
	{
		if ( !_prop.IsValid() ) return;
		var hit = new DamageInfo( damage, attacker, GameObject ) { Position = position };
		hit.Tags.Add( DamageTags.Crush );
		_prop.OnDamage( hit );
	}

	/// <summary>Hurts the vehicle when it crashes.</summary>
	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_prop.IsValid() || GetComponent<Rigidbody>() is not { } body ) return;
		var before = _velocity;
		_velocity = body.Velocity;
		var change = _velocity - before;
		// A crash can take a few ticks, one for every part of the vehicle that hits.
		if ( change.Length > Sharp * Time.Delta )
		{
			if ( _jolt == Vector3.Zero ) _speedBefore = before.Length;
			_jolt += change;
			return;
		}
		var speed = _jolt.Length;
		_jolt = Vector3.Zero;
		if ( speed < HarmlessSpeed || _sinceBlast < Aftermath ) return;
		// The tires stop the vehicle at a wall without touching it, as far as the physics know. Anything else that moves the vehicle is no
		// crash, such as a tool or a push.
		if ( _sinceTouch > Aftermath && (Crew?.IsAnybodyAboard != true || _velocity.Length > _speedBefore) ) return;

		var driver = Crew?.Driver?.GetOccupant();
		var damage = MaxHealth / 2 * MathF.Pow( speed / HalvingSpeed, 2 );
		var hit = new DamageInfo( damage, driver.IsValid() ? driver.GameObject : null, GameObject ) { Position = WorldPosition };
		hit.Tags.Add( DamageTags.Crush );
		_prop.OnDamage( hit );
	}
}
