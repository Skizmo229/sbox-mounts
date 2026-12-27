using System;
using Sandbox.ModelEditor.Nodes;

namespace Source1.Mcv;

/// <summary>
/// Damages a vehicle in crashes, and makes it explode, burn and throw its crew when it breaks. The engine's Prop holds and syncs the
/// health, and takes the damage of bullets and blasts.
/// </summary>
[Title( "Vehicle Health" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleHealth : Component, Component.ICollisionListener, IArmoredVehicle
{
	// Chosen for this mount, as the game has no driving. The damage of a crash grows with the square of the speed that it takes off, as the
	// energy does.

	/// <summary>Speed at which a crash into a wall costs half of the health.</summary>
	const float HalfHealthCrashSpeed = 60 * Units.InchesPerSecondPerMph;
	/// <summary>Below this speed, a crash does no damage.</summary>
	const float MinCrashSpeed = 10 * Units.InchesPerSecondPerMph;
	/// <summary>Change of velocity that only a crash causes, in inches per second squared (5 g).</summary>
	const float MinCrashDeceleration = 1930;
	/// <summary>Time after a touch or a blast in which a change of velocity counts as caused by it, in seconds.</summary>
	const float CauseWindow = 0.2f;
	/// <summary>In seconds.</summary>
	const float BurnTime = 45;
	/// <summary>Highest speed at which the explosion throws the wreck, in inches per second.</summary>
	const float MaxWreckSpeed = 260;
	/// <summary>The same for the smaller pieces.</summary>
	const float MaxPieceSpeed = 600;
	/// <summary>In radians per second.</summary>
	const float MaxWreckSpin = 1.5f;
	/// <summary>Tint of a piece that has to be blackened.</summary>
	static readonly Color Soot = new( 0.13f, 0.12f, 0.11f );

	/// <summary>Who is aboard and gets hurt when the vehicle explodes.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>Yaw of the wreck's pieces relative to the vehicle, in degrees. The game's models of the vehicle have the same.</summary>
	[Property] public float WreckYaw { get; set; }
	/// <summary>Paths of the wreck's models that aren't burnt in the game and have to be blackened.</summary>
	[Property] public List<string> CharredModels { get; set; } = [];

	Prop _prop;
	/// <summary>Velocity in the last tick.</summary>
	Vector3 _lastVelocity;
	/// <summary>Sum of the velocity changes of the crash that is going on.</summary>
	Vector3 _crashVelocityChange;
	float _speedBeforeCrash;
	TimeSince _sinceTouch = 10, _sinceBlast = 10;

	ModelPropData BlastData => _prop.Model.GetData<ModelPropData>();

	internal float Health => _prop.IsValid() ? MathF.Max( _prop.Health, 0 ) : 0;
	internal float MaxHealth => _prop.IsValid() ? _prop.Model?.Data?.Health ?? 0 : 0;

	protected override void OnStart()
	{
		_prop = GetComponent<Prop>();
		if ( !_prop.IsValid() ) return;
		_prop.OnPropTakeDamage += hit =>
		{
			if ( hit.Tags.Has( DamageTags.Explosion ) ) _sinceBlast = 0;
			// The engine's own impact damage would come on top of that of this component.
			if ( hit.Tags.Has( "impact" ) ) hit.Damage = 0;
		};
		_prop.OnPropBreak += () =>
		{
			Crew?.EjectAndDamage( BlastData.ExplosionDamage, _prop.LastAttacker );
			// With pieces, the vehicle explodes once those exist.
			if ( _prop.Model.GetData<ModelBreakPiece[]>() is null ) Explode();
		};
		_prop.OnGibsCreated += pieces =>
		{
			if ( Networking.IsHost ) BlowApart( pieces );
		};
	}

	/// <summary>
	/// Turns the pieces of the wreck, blackens those of <see cref="CharredModels"/>, ignites the first one, and lets the explosion throw
	/// them.
	/// </summary>
	void BlowApart( List<Gib> pieces )
	{
		foreach ( var piece in pieces )
		{
			piece.WorldRotation = WorldRotation * Rotation.FromYaw( WreckYaw );
			if ( CharredModels.Contains( piece.Model?.ResourcePath, StringComparer.OrdinalIgnoreCase ) ) piece.Tint = Soot;
		}
		if ( pieces.FirstOrDefault() is { } wreck ) PropFire.Ignite( wreck, BurnTime );
		Explode();
		// An explosion pushes once for every convex part of the collision. A bus has 140, which would throw it over a house.
		foreach ( var body in pieces.Select( piece => piece.GetComponent<Rigidbody>() ).Where( body => body.IsValid() ) )
		{
			body.Velocity = body.Velocity.ClampLength( body.GameObject == pieces[0].GameObject ? MaxWreckSpeed : MaxPieceSpeed );
			body.AngularVelocity = body.AngularVelocity.ClampLength( MaxWreckSpin );
		}
	}

	void Explode() => new Explosion
	{
		Source = GameObject,
		Attacker = _prop.LastAttacker,
		Position = WorldPosition,
		ForceScale = 1,
		Damage = BlastData.ExplosionDamage,
		Radius = BlastData.ExplosionRadius
	}.Spawn();

	void ICollisionListener.OnCollisionStart( Collision collision ) => _sinceTouch = 0;

	/// <summary>Applies a shell's damage in full, past the reduction that the armor makes for other hits.</summary>
	void IArmoredVehicle.TakePiercingDamage( float damage, GameObject attacker, Vector3 position )
	{
		if ( !_prop.IsValid() ) return;
		var hit = new DamageInfo( damage, attacker, GameObject ) { Position = position };
		hit.Tags.Add( DamageTags.Crush );
		_prop.OnDamage( hit );
	}

	/// <summary>Finds crashes by sudden changes of velocity.</summary>
	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_prop.IsValid() || GetComponent<Rigidbody>() is not { } body ) return;
		var before = _lastVelocity;
		_lastVelocity = body.Velocity;
		var change = _lastVelocity - before;
		// A crash can take several ticks, as one part of the vehicle hits after another.
		if ( change.Length > MinCrashDeceleration * Time.Delta )
		{
			if ( _crashVelocityChange == Vector3.Zero ) _speedBeforeCrash = before.Length;
			_crashVelocityChange += change;
			return;
		}
		var speed = _crashVelocityChange.Length;
		_crashVelocityChange = Vector3.Zero;
		if ( speed < MinCrashSpeed || _sinceBlast < CauseWindow ) return;
		// The Sandbox game's wheels stop at a wall without a collision, so with somebody aboard, losing speed is enough. Any other change
		// comes from a tool or a push.
		if ( _sinceTouch > CauseWindow && (Crew?.IsAnybodyAboard != true || _lastVelocity.Length > _speedBeforeCrash) ) return;

		var driver = Crew?.Driver?.GetOccupant();
		var damage = MaxHealth / 2 * MathF.Pow( speed / HalfHealthCrashSpeed, 2 );
		var hit = new DamageInfo( damage, driver.IsValid() ? driver.GameObject : null, GameObject ) { Position = WorldPosition };
		hit.Tags.Add( DamageTags.Crush );
		_prop.OnDamage( hit );
	}
}
