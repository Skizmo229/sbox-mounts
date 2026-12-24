using System;

namespace Source1.Mcv;

/// <summary>
/// One of the burning pieces that a phosphorus strike throws. Twenty of them fly out of the explosion in random directions, bounce about
/// for 5 seconds with the game's tendril trail behind them, and burn whoever they touch.
/// </summary>
[Hide]
public sealed class PhosphorusBit : Projectile
{
	/// <summary>How many pieces a strike throws.</summary>
	const int Count = 20;
	/// <summary>How far out of the ground the pieces start, in inches.</summary>
	const float Out = 14;
	/// <summary>The highest speed of a piece sideways and up, in inches a second.</summary>
	const float Across = 525, Up = 770;
	/// <summary>How long a piece burns, in seconds.</summary>
	const float Burns = 5;
	/// <summary>
	/// How long the explosion's own white cloud hides people, in seconds, and how large the cloud is, as a share of the explosion's radius.
	/// </summary>
	const float ScreenLasts = 8, ScreenShare = 2 / 3f;
	/// <summary>For how many seconds after the explosion a piece hurts nobody and loses no speed when it bounces.</summary>
	const float Harmless = 0.5f;
	/// <summary>The damage of a touch, the seconds between two touches, and for how many seconds a touch sets someone on fire.</summary>
	const float Touch = 2, TouchWait = 0.1f, Alight = 4;
	/// <summary>
	/// How far a piece touches, in inches: about from the middle to a corner of the game's box, which goes 6 inches each way.
	/// </summary>
	const float Reach = 10;
	/// <summary>
	/// The share of its speed that a piece keeps when it bounces, and the speed in inches a second below which it comes to rest.
	/// </summary>
	const float Bounce = 0.4f, RestSpeed = 16;
	bool _resting;
	TimeUntil _nextTouch;

	protected override float Gravity => 500;
	protected override float Lifetime => Burns;
	protected override bool DrawModel => false;
	protected override float TraceRadius => 1;

	/// <summary>Throws the pieces of a phosphorus strike out of a surface, and leaves a cloud that hides people.</summary>
	/// <param name="attacker">Who called the strike.</param>
	/// <param name="mount">The mount that has the effects.</param>
	/// <param name="position">Where the strike hit.</param>
	/// <param name="normal">The normal of the surface that it hit.</param>
	/// <param name="radius">Radius of the explosion, in inches.</param>
	internal static void Throw( GameObject attacker, string mount, Vector3 position, Vector3 normal, float radius )
	{
		SmokeScreen.Leave( position, radius * ScreenShare, ScreenLasts );
		var from = position + normal * Out;
		for ( var i = 0; i < Count; i++ )
		{
			var way = Vector3.Random.Normal;
			if ( way.Dot( normal ) < 0 ) way = -way;
			Spawn<PhosphorusBit>( attacker, mount, from, new Vector3( way.x * Across, way.y * Across, way.z * Up ), 0, 0, null,
				"vietnam_explosion_phosphorusstrike_tendrils" );
		}
	}

	protected override void Hit( SceneTraceResult tr )
	{
		if ( tr.HasTag( "source1_sky" ) )
		{
			GameObject.Destroy();
			return;
		}
		var early = Age < Harmless;
		Reflect( tr, early ? 1 : Bounce );
		if ( early ) return;
		if ( Velocity.Length < RestSpeed )
		{
			_resting = true;
			Velocity = Vector3.Zero;
		}
		else Landed( WorldPosition, MountName );
	}

	protected override bool Simulate()
	{
		if ( Age >= Harmless && _nextTouch <= 0 ) Burn();
		if ( !_resting ) return true;
		if ( Age > Burns ) GameObject.Destroy();
		return false;
	}

	/// <summary>Hurts everybody that the piece touches, and sets them on fire.</summary>
	void Burn()
	{
		_nextTouch = TouchWait;
		var touched = new HashSet<GameObject>();
		foreach ( var found in Scene.FindInPhysics( new Sphere( WorldPosition, Reach ) ) )
		{
			if ( found.GetComponentInParent<IDamageable>() is not Component victim || !touched.Add( victim.GameObject ) ) continue;
			var attacker = Attacker.IsValid() ? Attacker : null;
			var strike = KillIcon.Named( Scene, KillIcon.Phosphorus );
			Burning.Ignite( victim.GameObject, attacker, strike, Alight );
			if ( !Npcs.IsCharacter( victim.GameObject ) ) continue;
			var hit = new DamageInfo( Touch, attacker, strike ) { Position = WorldPosition };
			hit.Tags.Add( "burn" );
			((IDamageable)victim).OnDamage( hit );
		}
	}

	/// <summary>Plays the effect and the sound of a piece that bounced.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Landed( Vector3 position, string mount )
	{
		if ( Application.IsDedicatedServer ) return;
		MountedEffects.Spawn( "vietnam_explosion_phosphorusstrike_tendrilshit", new Transform( position ), mount );
		if ( Sounds.Sound( "PhosphorusStrike.CollideSizzleTouch", mount ) is { } sizzle ) Sound.Play( sizzle, position );
	}
}
