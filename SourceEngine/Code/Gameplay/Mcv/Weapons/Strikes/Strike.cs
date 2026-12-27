using System;

namespace Source1.Mcv;

/// <summary>
/// A called strike: rounds that fall around a point for some seconds, as described by a <see cref="StrikeProfile"/>. Exists only on the
/// host, which spawns the rounds and tells everyone what to play.
/// </summary>
[Hide]
public sealed partial class Strike : Component
{
	public enum Kinds { None, Artillery, Barrage, Napalm, Phosphorus }

	const float RadioCallDelay = 1;
	/// <summary>Rounds are dropped from this high, so they land about a second later.</summary>
	const float DropHeight = 3000;
	const float FallSpeed = 3000;

	Kinds _kind;
	GameObject _attacker;
	string _mount;
	/// <summary>The horizontal direction in which a barrage advances.</summary>
	Vector3 _creepDirection;

	int _roundsLeft;
	int _roundsDropped;
	TimeUntil _nextRound;
	TimeUntil _nextRadioCall;
	bool _radioCallPlayed;
	/// <summary>When the next artillery round is heard coming in.</summary>
	TimeUntil _nextIncomingSound;
	bool _isIncomingSoundPending;

	/// <summary>Where a falling bomb will hit, and how many seconds after it was dropped.</summary>
	readonly record struct Impact( float Delay, Vector3 Position, Vector3 Normal );

	/// <summary>The phosphorus bomb that is falling, or null.</summary>
	Impact? _phosphorusImpact;
	TimeSince _sincePhosphorusDrop;

	/// <summary>Starts a strike. Called on the host.</summary>
	/// <param name="target">The mark around which the rounds fall.</param>
	/// <param name="mount">The mount with the sounds and models.</param>
	internal static void Call( Kinds kind, Vector3 target, GameObject attacker, string mount )
	{
		var profile = StrikeProfile.Get( kind );
		var go = new GameObject( true, "Strike" );
		go.NetworkMode = NetworkMode.Never;
		go.WorldPosition = target;
		var strike = go.AddComponent<Strike>();
		(strike._kind, strike._attacker, strike._mount, strike._roundsLeft) = (kind, attacker, mount, profile.RoundCount);
		strike._nextRound = profile.FirstRoundDelay;
		strike._nextRadioCall = RadioCallDelay;
		// The barrage advances away from the caller, or in a random direction if they stand on the mark.
		var away = attacker.IsValid() ? (target - attacker.WorldPosition).WithZ( 0 ) : Vector3.Zero;
		strike._creepDirection = away.Length >= 1 ? away.Normal : Rotation.FromYaw( Game.Random.Float( 360 ) ).Forward;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		var profile = StrikeProfile.Get( _kind );
		UpdateIncomingSounds( profile );
		// The fragments fly when their bomb has landed.
		if ( _phosphorusImpact is { } impact && _sincePhosphorusDrop >= impact.Delay )
		{
			_phosphorusImpact = null;
			PhosphorusFragment.Scatter( _attacker, _mount, impact.Position, impact.Normal, profile.Radius );
		}
		if ( _nextRound > 0 || _phosphorusImpact is not null ) return;
		if ( _roundsLeft-- <= 0 )
		{
			GameObject.Destroy();
			return;
		}

		var interval = Game.Random.Float( profile.MinInterval, profile.MaxInterval );
		var extra = Math.Max( interval - 0.99f, 0 );
		_nextRound = extra + interval;
		// Each round but the first is heard coming in, as many seconds before it as the interval without the extra is long.
		if ( _kind == Kinds.Artillery && _roundsLeft > 0 ) (_nextIncomingSound, _isIncomingSoundPending) = (extra, true);
		DropRound( profile );
	}

	void UpdateIncomingSounds( in StrikeProfile profile )
	{
		if ( !_radioCallPlayed && _nextRadioCall <= 0 )
		{
			_radioCallPlayed = true;
			PlayIncomingSound( WorldPosition, profile.RadioCallSound, _mount );
		}
		if ( _isIncomingSoundPending && _nextIncomingSound <= 0 )
		{
			_isIncomingSoundPending = false;
			PlayIncomingSound( WorldPosition, "Airstrike.Incoming", _mount );
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void PlayIncomingSound( Vector3 target, string sound, string mount )
	{
		KillIcon.Preload( KillIcon.Artillery, KillIcon.Barrage, KillIcon.Napalm, KillIcon.Phosphorus );
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( sound, mount ) is { } incoming ) Sound.Play( incoming, target + Vector3.Up * 200 );
	}

	/// <summary>Drops the next round near the mark, or near the next step of a barrage.</summary>
	void DropRound( in StrikeProfile profile )
	{
		var scatter = new Vector3( Game.Random.Float( -1, 1 ), Game.Random.Float( -1, 1 ) ) * profile.Scatter;
		var offset = _kind == Kinds.Barrage ? _creepDirection * (_roundsDropped * BarrageStep) + scatter : scatter;
		_roundsDropped++;
		var above = WorldPosition + new Vector3( offset.x, offset.y, 64 );
		// Rounds fall from the open sky. As in the game, they hit the roof above the mark and not the room below it.
		var start = FindOpenSky( Scene, above, DropHeight );
		var round = Projectile.Spawn<ExplosiveRound>( _attacker, _mount, start, Vector3.Down * FallSpeed, profile.Damage, profile.Radius,
			"models/weapons/shells/gren.mdl" );
		round.ExplosionType = profile.ExplosionType;
		round.ExplosionSound = profile.ExplosionSound;
		round.IgniteRadius = profile.Ignites ? profile.Radius : 0;
		round.ScreenShake = new( profile.ShakeReach, 32, 0.7f );
		KillIcon.Attach( round.GameObject, profile.KillIconName );
		if ( _kind is Kinds.Napalm or Kinds.Phosphorus ) StartGroundEffects( start, above, profile.KillIconName );
	}

	/// <summary>The point at a height above another one, or just under the sky. Ignores roofs and floors in between.</summary>
	static Vector3 FindOpenSky( Scene scene, Vector3 from, float height )
	{
		var top = from.z + height;
		var position = from;
		for ( var i = 0; i < 64 && position.z < top; i++ )
		{
			var up = scene.Trace.Ray( position, position + Vector3.Up * (top - position.z) ).WithoutTags( TraceTags.NonGround ).Run();
			if ( !up.Hit ) return position.WithZ( top );
			if ( up.HasTag( "source1_sky" ) ) return up.EndPosition + Vector3.Down * 8;
			// This is a roof. Goes on just above it, or in steps while still inside it.
			position = up.EndPosition + Vector3.Up * (up.StartedSolid ? 16 : 1);
		}
		return position.WithZ( Math.Min( position.z, top ) );
	}

	/// <summary>Lights the fire of a napalm bomb, or prepares the fragments of a phosphorus bomb.</summary>
	/// <param name="start">Where the bomb is dropped.</param>
	/// <param name="above">Just above where it should land.</param>
	void StartGroundEffects( Vector3 start, Vector3 above, string killIcon )
	{
		var ground = Scene.Trace.Ray( start, above + Vector3.Down * 2000 ).WithoutTags( TraceTags.NonGround ).Run();
		if ( !ground.Hit ) return;
		if ( _kind == Kinds.Napalm )
		{
			var fire = GroundFire.Ignite<NapalmFire>( ground.EndPosition + Vector3.Up, _attacker, _mount );
			KillIcon.Attach( fire.GameObject, killIcon );
			return;
		}
		_phosphorusImpact = new( ground.Distance / FallSpeed, ground.EndPosition, ground.Normal );
		_sincePhosphorusDrop = 0;
	}
}
