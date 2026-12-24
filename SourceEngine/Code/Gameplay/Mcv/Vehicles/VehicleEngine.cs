using System;

namespace Source1.Mcv;

/// <summary>
/// The sound of a vehicle's engine, which goes by how fast it turns and how hard it pulls, and of the vehicle's tracks if it has any. Every
/// player's machine makes it, from what the host says that the engine does.
/// </summary>
[Title( "Vehicle Engine Sound" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleEngine : Component
{
	/// <summary>What an engine sounds like.</summary>
	public enum Kinds { Car, Truck, Diesel, TwoStroke, Single }

	/// <summary>The component of the Sandbox game that drives the vehicle.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>What drives the vehicle instead, for a boat.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>Name of the mount that has the game's sounds.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>What the engine sounds like.</summary>
	[Property] public Kinds Kind { get; set; }
	/// <summary>The highest engine speed, in turns per minute.</summary>
	[Property] public float MaxRpm { get; set; } = 4000;
	/// <summary>Engine speed while the driver leaves the engine alone, in turns per minute.</summary>
	[Property] public float IdleRpm { get; set; } = 700;
	/// <summary>How many times the engine's cylinders fire in a second at its highest speed, as far as one can hear them apart.</summary>
	[Property] public float Beats { get; set; } = 130;
	/// <summary>How loud the engine is.</summary>
	[Property] public float Volume { get; set; } = 1;
	/// <summary>Whether tracks are heard too.</summary>
	[Property] public bool HasTracks { get; set; }

	/// <summary>How fast the engine speeds up and slows down by itself, as shares of its highest speed per second.</summary>
	const float Rise = 1.5f, Fall = 0.8f;
	/// <summary>
	/// How long the engine takes to start, and how much of that it is turned over before it catches, in seconds. After that it settles.
	/// </summary>
	const float Starting = 1.1f, Catching = 0.45f;
	/// <summary>How far a tank goes from one clank of its tracks to the next, in inches.</summary>
	const float Clank = 24;
	/// <summary>A sound of the Sandbox game that the engine is as loud and as far away as.</summary>
	const string Like = "sounds/vehicles/buggy/firstgear.sound";

	readonly Layered _engine = new(), _tracks = new();
	Rigidbody _body;
	/// <summary>
	/// The engine speed that is heard, in turns per minute, how hard the engine pulls, from 0 to 1, and the speed of the tracks that is
	/// heard, in inches per second.
	/// </summary>
	float _rpm, _load, _rolling;
	bool _wasOn;
	TimeSince _started;

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless ) return;
		if ( Sandbox.Mounting.Directory.Get( MountName ) is not SourceGameMount { IsMounted: true } mount ) return;
		UpdateSpeed();
		var revs = _rpm / MathF.Max( MaxRpm, 1 );
		var loud = Volume * (0.4f + 0.6f * MathF.Pow( revs.Clamp( 0, 1 ), 0.8f )) * (0.7f + 0.3f * _load);
		// The sound dies away as the engine comes to a stop.
		if ( !_wasOn ) loud *= (_rpm / IdleRpm).Clamp( 0, 1 );
		_engine.Play( GameObject, (EngineVoice.Kinds)(int)Kind, mount, revs * Beats, loud, _load );

		if ( !HasTracks ) return;
		_body ??= GetComponent<Rigidbody>();
		var speed = _body.IsValid() ? MathF.Abs( _body.Velocity.Dot( WorldRotation.Forward ) ) : 0;
		_rolling = _rolling.LerpTo( speed, MathF.Min( Time.Delta * 8, 1 ) );
		_tracks.Play( GameObject, EngineVoice.Kinds.Tracks, mount, _rolling / Clank, 0.9f * (_rolling / 300).Clamp( 0, 1 ), 1 );
	}

	/// <summary>Works out how fast the engine turns and how hard it pulls.</summary>
	void UpdateSpeed()
	{
		var isOn = Vehicle.Read<bool>( "IsEngineOn" );
		if ( isOn && !_wasOn ) _started = 0;
		_wasOn = isOn;
		var isPulling = isOn && Vehicle.Read<bool>( "ThrottleDown" );
		_load = _load.Approach( isPulling ? 1 : 0, Time.Delta * (isPulling ? 5 : 3) );

		// The Sandbox game says that the engine stands still when the wheels do.
		var wanted = 0f;
		if ( isOn )
		{
			var rpm = Hull.IsValid() && !Hull.IsAmphibious ? Hull.Rpm : Vehicle.Read<float>( "SoundRpm" );
			wanted = MathF.Max( rpm, IdleRpm ).Clamp( 0, MaxRpm * 1.05f );
		}
		if ( isOn && _started < Starting )
		{
			if ( _started < Catching ) wanted = _rpm = IdleRpm * (0.3f + 0.06f * MathF.Sin( _started * 40 ));
			else wanted = MathF.Max( wanted, IdleRpm * 1.7f );
		}
		_rpm = _rpm.Approach( wanted, MaxRpm * Time.Delta * (wanted > _rpm ? Rise : Fall) );
	}

	protected override void OnDisabled()
	{
		_engine.Stop();
		_tracks.Stop();
	}

	/// <summary>
	/// Plays a sound that was recorded at several speeds. The two recordings nearest to the wanted speed are played at once, both brought
	/// to that speed, and each the louder the nearer it is. Each comes in two layers: an engine that pulls, and one that doesn't.
	/// </summary>
	sealed class Layered
	{
		/// <summary>The recordings that are playing, by their number.</summary>
		readonly Dictionary<int, (SoundHandle Pull, SoundHandle Coast)> _playing = [];

		/// <summary>Plays the sound for one frame.</summary>
		/// <param name="at">The object that it is heard from.</param>
		/// <param name="kind">Which sound it is.</param>
		/// <param name="mount">The game's mount.</param>
		/// <param name="rate">The wanted speed, in beats per second.</param>
		/// <param name="volume">How loud the sound is.</param>
		/// <param name="load">How hard the engine pulls, from 0 to 1.</param>
		internal void Play( GameObject at, EngineVoice.Kinds kind, SourceGameMount mount, float rate, float volume, float load )
		{
			if ( volume < 0.005f || EngineVoice.Of( kind, mount ) is not { } layers )
			{
				Stop();
				return;
			}
			var above = Array.FindIndex( layers, layer => layer.Rate > rate );
			var (first, second) = above switch
			{
				0 => (0, 0),
				< 0 => (layers.Length - 1, layers.Length - 1),
				_ => (above - 1, above)
			};
			// How far the wanted speed is from the slower recording to the faster one.
			var share = first == second ? 0
				: MathF.Log( rate / layers[first].Rate ) / MathF.Log( layers[second].Rate / layers[first].Rate );
			foreach ( var index in _playing.Keys.Where( index => index != first && index != second ).ToArray() ) End( index );
			Set( first, MathF.Cos( share * MathF.PI / 2 ) );
			if ( second != first ) Set( second, MathF.Sin( share * MathF.PI / 2 ) );

			void Set( int index, float part )
			{
				var layer = layers[index];
				if ( !_playing.TryGetValue( index, out var handles ) || !handles.Pull.IsValid() || !handles.Coast.IsValid() )
				{
					End( index );
					handles = _playing[index] = (Start( at, layer.Pull ), Start( at, layer.Coast ));
				}
				var pitch = (rate / layer.Rate).Clamp( 0.3f, 1.5f );
				foreach ( var (handle, loud) in new[] { (handles.Pull, MathF.Sqrt( load )), (handles.Coast, MathF.Sqrt( 1 - load )) } )
				{
					if ( !handle.IsValid() ) continue;
					handle.Volume = volume * part * loud;
					handle.Pitch = pitch;
				}
			}
		}

		/// <summary>Starts a recording without a volume, as far away and as muffled as <see cref="Like"/>.</summary>
		static SoundHandle Start( GameObject at, SoundFile file )
		{
			var handle = Sound.PlayFile( file, 0 );
			if ( !handle.IsValid() ) return handle;
			handle.Parent = at;
			handle.FollowParent = true;
			handle.LocalTransform = global::Transform.Zero;
			if ( !ResourceLibrary.TryGet<SoundEvent>( Like, out var like ) ) return handle;
			(handle.TargetMixer, handle.Distance, handle.Falloff) = (like.DefaultMixer.Get(), like.Distance, like.Falloff);
			(handle.DistanceAttenuation, handle.AirAbsorption) = (like.DistanceAttenuation, like.AirAbsorption);
			(handle.OcclusionEnabled, handle.ReverbEnabled) = (like.OcclusionEnabled, like.ReverbEnabled);
			return handle;
		}

		/// <summary>Stops a recording.</summary>
		void End( int index )
		{
			if ( !_playing.Remove( index, out var handles ) ) return;
			handles.Pull?.Stop( 0.05f );
			handles.Coast?.Stop( 0.05f );
		}

		/// <summary>Stops all recordings.</summary>
		internal void Stop()
		{
			foreach ( var index in _playing.Keys.ToArray() ) End( index );
		}
	}
}
