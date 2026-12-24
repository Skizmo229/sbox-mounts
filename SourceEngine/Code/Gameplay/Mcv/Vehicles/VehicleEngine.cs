using System;

namespace Source1.Mcv;

/// <summary>
/// The sound of a vehicle's engine, which goes by how fast that turns and how hard it pulls, and of its tracks if it has any. Everybody's own machine
/// makes it, from what the host says that the engine does.
/// </summary>
[Title( "Vehicle Engine Sound" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleEngine : Component
{
	/// <summary>What kind of engine it sounds like.</summary>
	public enum Kinds { Car, Truck, Diesel, TwoStroke, Single }

	/// <summary>The part of the Sandbox game that drives.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>The part that does, for a boat.</summary>
	[Property] public VehicleHull Hull { get; set; }
	[Property] public string MountName { get; set; }
	[Property] public Kinds Kind { get; set; }
	[Property] public float MaxRpm { get; set; } = 4000;
	[Property] public float IdleRpm { get; set; } = 700;
	/// <summary>How many times its cylinders fire in a second at the most that it turns, as far as one can hear them apart.</summary>
	[Property] public float Beats { get; set; } = 130;
	[Property] public float Volume { get; set; } = 1;
	[Property] public bool HasTracks { get; set; }

	/// <summary>How fast it speeds up and slows down by itself, in shares of the most that it turns a second.</summary>
	const float Rise = 1.5f, Fall = 0.8f;
	/// <summary>In seconds. It turns over, catches, and settles.</summary>
	const float Starting = 1.1f, Catching = 0.45f;
	/// <summary>How far a tank goes from one clank to the next that is heard, in inches.</summary>
	const float Clank = 24;
	/// <summary>The sound that it is as loud and as far away as.</summary>
	const string Like = "sounds/vehicles/buggy/firstgear.sound";

	readonly Layered _engine = new(), _tracks = new();
	Rigidbody _body;
	float _rpm, _load, _rolling;
	bool _wasOn;
	TimeSince _started;

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless || Sandbox.Mounting.Directory.Get( MountName ) is not SourceGameMount { IsMounted: true } mount ) return;
		var isOn = Read<bool>( "IsEngineOn" );
		if ( isOn && !_wasOn ) _started = 0;
		_wasOn = isOn;
		var isPulling = isOn && Read<bool>( "ThrottleDown" );
		_load = _load.Approach( isPulling ? 1 : 0, Time.Delta * (isPulling ? 5 : 3) );

		// It says zero when the wheels stand still.
		var wanted = !isOn ? 0 : MathF.Max( Hull.IsValid() && !Hull.IsAmphibious ? Hull.Rpm : Read<float>( "SoundRpm" ), IdleRpm ).Clamp( 0, MaxRpm * 1.05f );
		if ( isOn && _started < Starting )
		{
			if ( _started < Catching ) wanted = _rpm = IdleRpm * (0.3f + 0.06f * MathF.Sin( _started * 40 ));
			else wanted = MathF.Max( wanted, IdleRpm * 1.7f );
		}
		_rpm = _rpm.Approach( wanted, MaxRpm * Time.Delta * (wanted > _rpm ? Rise : Fall) );
		var revs = _rpm / MathF.Max( MaxRpm, 1 );
		var loud = Volume * (0.4f + 0.6f * MathF.Pow( revs.Clamp( 0, 1 ), 0.8f )) * (0.7f + 0.3f * _load);
		// It dies away as it comes to a stop.
		if ( !isOn ) loud *= (_rpm / IdleRpm).Clamp( 0, 1 );
		_engine.Play( GameObject, (EngineVoice.Kinds)(int)Kind, mount, revs * Beats, loud, _load );

		if ( !HasTracks ) return;
		_body ??= GetComponent<Rigidbody>();
		var speed = _body.IsValid() ? MathF.Abs( _body.Velocity.Dot( WorldRotation.Forward ) ) : 0;
		_rolling = _rolling.LerpTo( speed, MathF.Min( Time.Delta * 8, 1 ) );
		_tracks.Play( GameObject, EngineVoice.Kinds.Tracks, mount, _rolling / Clank, 0.9f * (_rolling / 300).Clamp( 0, 1 ), 1 );
	}

	protected override void OnDisabled()
	{
		_engine.Stop();
		_tracks.Stop();
	}

	T Read<T>( string name ) => Vehicle.IsValid() && Game.TypeLibrary.GetPropertyValue( Vehicle, name ) is T value ? value : default;

	/// <summary>The two layers of a voice that are nearest to a speed, both brought to it, and each the louder the nearer it is.</summary>
	sealed class Layered
	{
		readonly Dictionary<int, (SoundHandle Pull, SoundHandle Coast)> _playing = [];

		internal void Play( GameObject at, EngineVoice.Kinds kind, SourceGameMount mount, float rate, float volume, float load )
		{
			if ( volume < 0.005f || EngineVoice.Of( kind, mount ) is not { } layers )
			{
				Stop();
				return;
			}
			var above = Array.FindIndex( layers, layer => layer.Rate > rate );
			var (first, second) = above switch { 0 => (0, 0), < 0 => (layers.Length - 1, layers.Length - 1), _ => (above - 1, above) };
			var share = first == second ? 0 : MathF.Log( rate / layers[first].Rate ) / MathF.Log( layers[second].Rate / layers[first].Rate );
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

		static SoundHandle Start( GameObject at, SoundFile file )
		{
			var handle = Sound.PlayFile( file, 0 );
			if ( !handle.IsValid() ) return handle;
			handle.Parent = at;
			handle.FollowParent = true;
			handle.LocalTransform = global::Transform.Zero;
			if ( ResourceLibrary.TryGet<SoundEvent>( Like, out var like ) )
				(handle.TargetMixer, handle.Distance, handle.Falloff, handle.DistanceAttenuation, handle.AirAbsorption, handle.OcclusionEnabled, handle.ReverbEnabled) =
					(like.DefaultMixer.Get(), like.Distance, like.Falloff, like.DistanceAttenuation, like.AirAbsorption, like.OcclusionEnabled, like.ReverbEnabled);
			return handle;
		}

		void End( int index )
		{
			if ( !_playing.Remove( index, out var handles ) ) return;
			handles.Pull?.Stop( 0.05f );
			handles.Coast?.Stop( 0.05f );
		}

		internal void Stop()
		{
			foreach ( var index in _playing.Keys.ToArray() ) End( index );
		}
	}
}
