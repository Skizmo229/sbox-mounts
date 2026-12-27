namespace Source1.Mcv;

/// <summary>
/// A map's trigger_audio: a volume that makes a sound when a player moves through it, louder the faster they are. The game's maps have them
/// in bushes and barbed wire. Every machine plays the sounds itself, for all the players that it sees.
/// </summary>
[Hide]
public sealed class AudioTrigger : PlayerTrigger
{
	/// <summary>The mount that the sound is from.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>The sound script, such as Player.TripOverBush.</summary>
	[Property] public string SoundName { get; set; }
	/// <summary>A player who isn't faster than this makes no sound, in inches per second.</summary>
	[Property] public float MinSpeed { get; set; }
	/// <summary>Seconds until the same player can make the next sound.</summary>
	[Property] public float Cooldown { get; set; }

	/// <summary>In seconds, as in the game.</summary>
	const float CheckInterval = 0.1f;
	/// <summary>In inches per second.</summary>
	const float FullVolumeSpeed = 250;

	/// <summary>With their position at the last check, and when they can make the next sound.</summary>
	readonly Dictionary<GameObject, (Vector3 Position, TimeUntil NextSound)> _playersInside = [];
	TimeSince _sinceCheck;

	protected override bool TrackClientTouches => true;

	protected override void OccupancyChanged( GameObject actor, bool inside )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !inside ) _playersInside.Remove( actor );
		else if ( actor.IsValid() ) _playersInside[actor] = (actor.WorldPosition, 0);
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( _sinceCheck < CheckInterval ) return;
		float elapsed = _sinceCheck;
		_sinceCheck = 0;
		foreach ( var (player, (lastPosition, nextSound)) in _playersInside.ToArray() )
		{
			if ( !player.IsValid() )
			{
				_playersInside.Remove( player );
				continue;
			}
			// By how far they got, because the bodies of other players have no velocity on this machine.
			var speed = elapsed > CheckInterval * 5 ? 0 : player.WorldPosition.Distance( lastPosition ) / elapsed;
			var isTriggered = nextSound && speed > MinSpeed;
			_playersInside[player] = (player.WorldPosition, isTriggered ? Cooldown : nextSound);
			if ( isTriggered ) Play( player.WorldPosition, speed );
		}
	}

	void Play( Vector3 position, float speed )
	{
		if ( Sounds.Sound( SoundName, MountName ) is not { } sound ) return;
		var handle = Sound.Play( sound, position );
		if ( handle.IsValid() ) handle.Volume *= (speed / FullVolumeSpeed).Clamp( 0, 1 );
	}
}
