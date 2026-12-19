using System;
using Sandbox.ModelEditor.Nodes;

namespace Source1.Mcv;

/// <summary>
/// What becomes of a vehicle that is shot at or driven into things. The engine's prop has the health: it takes what bullets and blasts do, shows
/// everybody how much the host has left, and goes to pieces when that is nothing. This adds what crashes do, and the blast and the fire at the end.
/// </summary>
[Title( "Vehicle Health" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleHealth : Component, Component.ICollisionListener
{
	[Property] public VehicleCrew Crew { get; set; }

	/// <summary>
	/// The game has no driving, so these are ours. A crash costs more with the square of the speed that it takes off, as the energy in it does: half
	/// of the health for a wall at 60 miles per hour, and nothing below 10. In inches per second.
	/// </summary>
	const float HalvingSpeed = 60 * 17.6f, HarmlessSpeed = 10 * 17.6f;
	/// <summary>In inches per second squared, five times gravity. Nothing but a crash changes the speed faster than this.</summary>
	const float Sharp = 1930;
	/// <summary>In seconds.</summary>
	const float Aftermath = 0.2f, BurnTime = 45;

	Prop _prop;
	Vector3 _velocity, _jolt;
	float _speedBefore;
	TimeSince _sinceTouch = 10, _sinceBlast = 10;

	ModelPropData Blast => _prop.Model.GetData<ModelPropData>();

	internal float Health => _prop.IsValid() ? MathF.Max( _prop.Health, 0 ) : 0;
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
			if ( _prop.Model.GetData<ModelBreakPiece[]>() is null ) Explode();
		};
		// The blast throws the pieces about, so they have to be there first.
		_prop.OnGibsCreated += pieces =>
		{
			if ( !Networking.IsHost ) return;
			if ( pieces.FirstOrDefault() is { } wreck ) PropFire.Ignite( wreck, BurnTime );
			Explode();
		};
	}

	void Explode() => new Explosion
	{
		Source = GameObject, Attacker = _prop.LastAttacker, Position = WorldPosition, ForceScale = 1,
		Damage = Blast.ExplosionDamage, Radius = Blast.ExplosionRadius
	}.Spawn();

	void ICollisionListener.OnCollisionStart( Collision collision ) => _sinceTouch = 0;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_prop.IsValid() || GetComponent<Rigidbody>() is not { } body ) return;
		var before = _velocity;
		_velocity = body.Velocity;
		var change = _velocity - before;
		// A crash can take a few ticks, one for every part that hits.
		if ( change.Length > Sharp * Time.Delta )
		{
			if ( _jolt == Vector3.Zero ) _speedBefore = before.Length;
			_jolt += change;
			return;
		}
		var speed = _jolt.Length;
		_jolt = Vector3.Zero;
		if ( speed < HarmlessSpeed || _sinceBlast < Aftermath ) return;
		// The tyres stop it at a wall without touching, as far as the physics know. Anything else that moves it is no crash: a tool, or a push.
		if ( _sinceTouch > Aftermath && (Crew?.IsAnybodyAboard != true || _velocity.Length > _speedBefore) ) return;

		var driver = Crew?.Driver.GetOccupant();
		var hit = new DamageInfo( MaxHealth / 2 * MathF.Pow( speed / HalvingSpeed, 2 ), driver.IsValid() ? driver.GameObject : null, GameObject ) { Position = WorldPosition };
		hit.Tags.Add( DamageTags.Crush );
		_prop.OnDamage( hit );
	}
}
