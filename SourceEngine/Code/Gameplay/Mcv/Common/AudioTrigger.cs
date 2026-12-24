namespace Source1.Mcv;

/// <summary>
/// A map's trigger_audio: a volume that makes a sound when a player moves through it fast enough. The game's maps have them in bushes,
/// which rustle, and in barbed wire. The faster the player is, the louder it is. Every machine plays the sounds itself, for all the
/// players that it sees.
/// </summary>
[Hide]
public sealed class AudioTrigger : PlayerTrigger
{
	/// <summary>The mount that the sound is from.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>The name of the sound, such as Player.TripOverBush.</summary>
	[Property] public string SoundName { get; set; }
	/// <summary>A player who isn't faster than this makes no sound, in units a second.</summary>
	[Property] public float Threshold { get; set; }
	/// <summary>Seconds until the same player can make the next sound.</summary>
	[Property] public float Delay { get; set; }

	/// <summary>Seconds between looks at the players in the volume, as in the game.</summary>
	const float Interval = 0.1f;
	/// <summary>The speed from which the sound is at its loudest, in units a second.</summary>
	const float Loudest = 250;

	/// <summary>Where each player in the volume was at the last look, and when they can make the next sound.</summary>
	readonly Dictionary<GameObject, (Vector3 Position, TimeUntil Next)> _inside = [];
	TimeSince _sinceLook;

	protected override bool TrackClientTouches => true;

	protected override void OccupancyChanged( GameObject actor, bool inside )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !inside ) _inside.Remove( actor );
		else if ( actor.IsValid() ) _inside[actor] = (actor.WorldPosition, 0);
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( _sinceLook < Interval ) return;
		float passed = _sinceLook;
		_sinceLook = 0;
		foreach ( var (player, (last, next)) in _inside.ToArray() )
		{
			if ( !player.IsValid() )
			{
				_inside.Remove( player );
				continue;
			}
			// The bodies of other players have no velocity on this machine, so it goes by how far they got.
			var speed = passed > Interval * 5 ? 0 : player.WorldPosition.Distance( last ) / passed;
			var sounds = next && speed > Threshold;
			_inside[player] = (player.WorldPosition, sounds ? Delay : next);
			if ( sounds ) Play( player.WorldPosition, speed );
		}
	}

	void Play( Vector3 position, float speed )
	{
		if ( Sounds.Sound( SoundName, MountName ) is not { } sound ) return;
		var handle = Sound.Play( sound, position );
		if ( handle.IsValid() ) handle.Volume *= (speed / Loudest).Clamp( 0, 1 );
	}
}
