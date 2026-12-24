using System;

namespace Source1.Mcv;

/// <summary>
/// Makes the sound of an engine at any speed. MCV only has recordings of engines that idle. This class cuts such a recording into its
/// single beats, one for each time that a cylinder fires, and puts them together again as often as they come in an engine that turns
/// faster. Playing the whole recording faster would make it squeak. Each voice is made on the player's own machine the first time that it
/// is heard, from the files of the game.
/// </summary>
internal sealed class EngineVoice
{
	/// <summary>A recording that a voice is made from.</summary>
	/// <param name="Path">The recording's path in the game's content.</param>
	/// <param name="Rate">How many beats it has in a second.</param>
	/// <param name="Cycle">How many beats go by before they repeat.</param>
	/// <param name="Share">How loud it is among the voice's other recordings.</param>
	/// <param name="Pitch">How much higher its beats are played, for an engine that is smaller than the recorded one.</param>
	readonly record struct Take( string Path, float Rate, int Cycle, float Share = 1, float Pitch = 1 );

	/// <summary>The sound of an engine at one speed.</summary>
	/// <param name="Rate">The speed, in beats a second.</param>
	/// <param name="Pull">The sound while the engine pulls.</param>
	/// <param name="Coast">The sound while the engine runs without load. It has the same beats at the same times.</param>
	internal sealed record Layer( float Rate, SoundFile Pull, SoundFile Coast );

	/// <summary>
	/// The kinds of engine there is a voice for. Tracks is the clanking of a tank's tracks. VehicleEngine turns its own kinds into these by
	/// their number, so the order has to stay.
	/// </summary>
	internal enum Kinds { Car, Truck, Diesel, TwoStroke, Single, Tracks }

	const string Truck = "sound/ambient/ambient_truck_engine_idle.wav", Car = "sound/ambient/vietnam_ambient_caridle_loop.wav",
		Saw = "sound/weapons/weapon_chainsaw/chainsaw_gunfire_loop_attack.wav";
	/// <summary>The recordings that <see cref="Clanks"/> is made of, in sound/physics/metal.</summary>
	static readonly string[] Metal =
	[
		"metal_box_impact_soft1", "metal_box_impact_soft2", "metal_box_impact_soft3",
		"chain_impact_soft1", "chain_impact_soft3",
		"metal_solid_impact_soft1", "metal_solid_impact_soft2"
	];

	/// <summary>Samples a second of the game's recordings and of the finished sounds.</summary>
	const int SampleRate = 44100;
	/// <summary>About how long each finished sound is before it starts over, in seconds.</summary>
	const float Length = 2.4f;
	/// <summary>The level (<see cref="Level"/>) of each finished sound.</summary>
	const float Loudness = 0.16f;

	readonly Take[] _takes;
	/// <summary>The speeds that the voice is made at, in beats a second.</summary>
	readonly float[] _rates;
	/// <summary>
	/// How much higher single beats sound as they come faster: 0 not at all, 1 as much as a recording that is played faster.
	/// </summary>
	readonly float _tone;
	/// <summary>How much is added of everything above the low notes.</summary>
	readonly float _bright;
	/// <summary>The highest notes that are left in while the engine pulls and while it coasts, in hertz.</summary>
	readonly float _pullTop, _coastTop;

	EngineVoice( Take[] takes, float[] rates, float tone, float bright, float pullTop, float coastTop ) =>
		(_takes, _rates, _tone, _bright, _pullTop, _coastTop) = (takes, rates, tone, bright, pullTop, coastTop);

	/// <summary>What each voice is made of: its recordings, the speeds that it is made at, and how it sounds.</summary>
	static readonly Dictionary<Kinds, EngineVoice> Voices = new()
	{
		[Kinds.Car] = new( [new( Car, 37.7f, 4 ), new( Truck, 24.5f, 4, 0.9f, 1.5f )], [24, 34, 48, 68, 96, 136, 190],
			tone: 0.45f, bright: 1.4f, pullTop: 5500, coastTop: 1700 ),
		[Kinds.Truck] = new( [new( Truck, 24.5f, 6 ), new( Car, 37.7f, 6, 0.6f )], [20, 28, 40, 57, 80, 113, 160],
			tone: 0.4f, bright: 0.9f, pullTop: 4500, coastTop: 1500 ),
		[Kinds.Diesel] = new( [new( Truck, 24.5f, 6 )], [18, 25, 36, 51, 72, 102, 145],
			tone: 0.35f, bright: 1.2f, pullTop: 5000, coastTop: 1600 ),
		[Kinds.TwoStroke] = new( [new( Saw, 100.2f, 2 )], [16, 24, 36, 54, 80, 120],
			tone: 0.3f, bright: 0, pullTop: 3200, coastTop: 1300 ),
		[Kinds.Single] = new( [new( Truck, 24.5f, 2, 1, 1.9f )], [8, 12, 18, 27, 40],
			tone: 0.35f, bright: 1, pullTop: 4000, coastTop: 1500 ),
		[Kinds.Tracks] = new( [], [4, 7, 12, 20, 32],
			tone: 0, bright: 0, pullTop: 3500, coastTop: 2200 )
	};

	/// <summary>The voices that are finished.</summary>
	static readonly Dictionary<Kinds, Layer[]> _made = [];
	/// <summary>The voices that are being made, or that couldn't be.</summary>
	static readonly HashSet<Kinds> _making = [];

	/// <summary>The layers of a voice from slow to fast, or null until they are finished. The first call starts making them.</summary>
	internal static Layer[] Of( Kinds kind, SourceGameMount mount )
	{
		if ( _made.TryGetValue( kind, out var layers )
			&& layers.All( layer => layer.Pull.IsValid() && layer.Coast.IsValid() ) ) return layers;
		if ( _making.Add( kind ) ) Make( kind, mount );
		return null;
	}

	static async void Make( Kinds kind, SourceGameMount mount )
	{
		try
		{
			var voice = Voices[kind];
			var waves = await GameTask.RunInThreadAsync( () => voice.Render( mount ) );
			SoundFile File( string name, byte[] wave ) => SoundFile.FromPcm( $"mcv/engines/{kind}_{name}.vsnd".ToLowerInvariant(), wave,
				new SoundFile.PcmOptions { Channels = 1, Rate = SampleRate, Bits = 16, Loop = true } );
			if ( waves is not null )
				_made[kind] = [.. waves.Select( ( wave, i ) =>
					new Layer( voice._rates[i], File( $"{i}_pull", wave.Pull ), File( $"{i}_coast", wave.Coast ) ) )];
		}
		catch ( Exception e ) when ( e is IOException or InvalidDataException )
		{
			Log.Trace( $"No sound for {kind} engines: {e.Message}" );
		}
		finally
		{
			// A voice that couldn't be made stays in _making, so that it isn't tried again.
			if ( _made.ContainsKey( kind ) ) _making.Remove( kind );
		}
	}

	/// <summary>A recording whose beats were found.</summary>
	/// <param name="Wave">The recording's samples.</param>
	/// <param name="Marks">Where in the recording its beats are, in samples.</param>
	/// <param name="Spacing">How many samples apart the beats are.</param>
	/// <param name="Cycle">How many beats go by before they repeat.</param>
	/// <param name="Share">How loud the recording is among the voice's others.</param>
	/// <param name="Pitch">How much higher its beats are played.</param>
	sealed record Beats( float[] Wave, int[] Marks, float Spacing, int Cycle, float Share, float Pitch );

	/// <summary>Makes the voice at each of its speeds, as 16-bit samples. Null if a recording has too few beats.</summary>
	(byte[] Pull, byte[] Coast)[] Render( SourceGameMount mount )
	{
		var sources = _takes.Length > 0
			? _takes.Select( take => FindBeats( ReadRecording( mount, take.Path ), take ) ).ToArray()
			: [Clanks( mount )];
		if ( sources.Any( source => source.Marks.Length < source.Cycle * 3 ) ) return null;
		return [.. _rates.Select( rate =>
		{
			var wave = LayBeats( sources, rate );
			return (ToPcm( Finish( wave, true ) ), ToPcm( Finish( wave, false ) ));
		} )];
	}

	/// <summary>
	/// Puts the beats of all recordings together at a speed. The end of the sound runs over into its start, so there is no seam where it
	/// repeats.
	/// </summary>
	float[] LayBeats( Beats[] sources, float rate )
	{
		var cycle = sources.Max( source => source.Cycle );
		var count = Math.Max( 1, (int)MathF.Round( Length * rate / cycle ) ) * cycle;
		var wave = new float[(int)MathF.Round( count * SampleRate / rate )];
		foreach ( var source in sources ) AddBeats( source, rate, count, wave );
		return wave;
	}

	/// <summary>Adds one recording's beats to a sound.</summary>
	/// <param name="source">The recording.</param>
	/// <param name="rate">The speed of the engine, in beats a second.</param>
	/// <param name="count">How many beats the sound has.</param>
	/// <param name="wave">The sound.</param>
	void AddBeats( Beats source, float rate, int count, float[] wave )
	{
		var (recording, marks, ownSpacing, cycle, share, pitch) = source;
		var spacing = SampleRate / rate;
		// The same seed for all, so that every machine makes the same sound.
		var random = new Random( 3 );
		// How fast the samples of a beat are played, and how many samples of the sound it takes up before and after its loudest point
		var speed = pitch * MathF.Pow( rate * ownSpacing / SampleRate, _tone );
		var before = (int)MathF.Min( 0.45f * ownSpacing, 0.6f * spacing );
		var after = (int)MathF.Min( 1.1f * ownSpacing, 2.4f * spacing );
		var usable = marks.Where( mark => mark > before * speed + 2 && mark < recording.Length - after * speed - 2 ).ToArray();
		var cycles = usable.Length / cycle;
		if ( cycles == 0 ) return;
		var part = new float[wave.Length];
		var start = 0;
		for ( var beat = 0; beat < count; beat++ )
		{
			// The beats of a cycle stay in order. The cycles are picked at random, unless the recording has enough beats for the whole
			// sound.
			if ( beat % cycle == 0 ) start = count <= usable.Length ? beat % (cycles * cycle) : random.Next( cycles ) * cycle;
			var mark = usable[start + beat % cycle];
			var middle = (int)((beat + (random.NextSingle() - 0.5f) * 0.04f) * spacing);
			var loud = 0.93f + 0.14f * random.NextSingle();
			for ( var i = -before; i < after; i++ )
			{
				var at = mark + i * speed;
				var whole = (int)at;
				var fade = 0.5f + 0.5f * MathF.Cos( MathF.PI * i / (i < 0 ? before : after) );
				part[(middle + i + wave.Length) % wave.Length] +=
					MathX.Lerp( recording[whole], recording[whole + 1], at - whole ) * fade * loud;
			}
		}
		var level = share / MathF.Max( Level( part ), 1e-5f );
		for ( var i = 0; i < wave.Length; i++ ) wave[i] += part[i] * level;
	}

	/// <summary>Makes a sound harsher for an engine that pulls, or duller for one that coasts, and gives it its loudness.</summary>
	float[] Finish( float[] wave, bool isPulling )
	{
		var level = 0.9f / MathF.Max( Level( wave ), 1e-5f );
		var done = new float[wave.Length];
		float low = 0, first = 0, second = 0;
		var (split, top) = (FilterShare( 500 ), FilterShare( isPulling ? _pullTop : _coastTop ));
		// Twice around, so that the filters start the sound in the state that they end it in.
		for ( var i = 0; i < wave.Length * 2; i++ )
		{
			var value = wave[i % wave.Length] * level;
			if ( isPulling ) value = MathF.Tanh( value ) * 1.25f;
			low += (value - low) * split;
			value += (value - low) * (isPulling ? _bright : _bright * 0.4f);
			first += (value - first) * top;
			second += (first - second) * top;
			done[i % wave.Length] = second;
		}
		level = Loudness / MathF.Max( Level( done ), 1e-5f );
		for ( var i = 0; i < done.Length; i++ ) done[i] *= level;
		return done;
	}

	/// <summary>
	/// For a filter that lets through notes below a frequency in hertz: the share of the way toward each new sample that the filter's value
	/// goes.
	/// </summary>
	static float FilterShare( float hertz ) => 1 - MathF.Exp( -MathF.Tau * hertz / SampleRate );

	/// <summary>How loud a sound is: the root mean square of its samples.</summary>
	static float Level( float[] wave ) => MathF.Sqrt( wave.Sum( value => value * value ) / wave.Length );

	/// <summary>A sound as 16-bit samples.</summary>
	static byte[] ToPcm( float[] wave )
	{
		var bytes = new byte[wave.Length * 2];
		for ( var i = 0; i < wave.Length; i++ )
			System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian( bytes.AsSpan( i * 2 ),
				(short)(wave[i].Clamp( -1, 1 ) * short.MaxValue) );
		return bytes;
	}

	/// <summary>Finds the loudest point of every beat in the first seconds of a recording, each about one beat after the last.</summary>
	static Beats FindBeats( float[] wave, Take take )
	{
		const float Seconds = 8;
		wave = wave[..Math.Min( wave.Length, (int)(Seconds * SampleRate) )];
		var spacing = SampleRate / take.Rate;

		// How loud the recording is at each sample, without its lowest notes and smoothed
		var loud = new float[wave.Length];
		float low = 0, first = 0, second = 0;
		var (rumble, smooth) = (FilterShare( 60 ), FilterShare( 160 ));
		for ( var i = 0; i < wave.Length; i++ )
		{
			low += (wave[i] - low) * rumble;
			first += (MathF.Abs( wave[i] - low ) - first) * smooth;
			second += (first - second) * smooth;
			loud[i] = second;
		}
		// The smoothing filters lag behind the recording by this many samples
		const int late = SampleRate / 480;

		// The loudest sample in a range. Samples count less the farther they are from where a beat is expected, if that is above 0
		int Loudest( int from, int to, float expected )
		{
			var (best, most) = (from, -1f);
			for ( var i = from; i < to; i++ )
			{
				var off = expected > 0 ? (i - expected) / (0.16f * spacing) : 0;
				var value = loud[Math.Min( i + late, loud.Length - 1 )] * MathF.Exp( -off * off / 2 );
				if ( value > most ) (best, most) = (i, value);
			}
			return best;
		}

		var marks = new List<int> { Loudest( 0, (int)(2 * spacing), 0 ) };
		while ( marks[^1] + 1.3f * spacing < wave.Length )
			marks.Add( Loudest( (int)(marks[^1] + 0.75f * spacing), (int)(marks[^1] + 1.25f * spacing), marks[^1] + spacing ) );
		return new( wave, [.. marks], spacing, take.Cycle, take.Share, take.Pitch );
	}

	/// <summary>
	/// The links of a tank's tracks as they hit the ground, as a recording whose beats are the game's sounds of falling steel and chain,
	/// one after the other. They come 9 a second, and repeat after 7.
	/// </summary>
	static Beats Clanks( SourceGameMount mount )
	{
		// A quarter of a second for each clank
		const int Room = SampleRate / 4;
		var wave = new float[Room * (Metal.Length * 3 + 2)];
		var marks = new List<int>();
		var pieces = Metal.Select( name => ReadRecording( mount, $"sound/physics/metal/{name}.wav" ) ).ToArray();
		for ( var i = 0; i < pieces.Length * 3; i++ )
		{
			var piece = pieces[i * 3 % pieces.Length];
			var at = Room * (i + 1);
			var level = 0.12f / MathF.Max( Level( piece ), 1e-5f );
			for ( var s = 0; s < Math.Min( piece.Length, Room ); s++ ) wave[at + s] = piece[s] * level;
			marks.Add( at + SampleRate / 200 );
		}
		return new( wave, [.. marks], SampleRate / 9f, 7, 1, 1 );
	}

	/// <summary>Reads one of the game's WAV files, with its channels mixed into one.</summary>
	static float[] ReadRecording( SourceGameMount mount, string path )
	{
		if ( !mount.TryOpenContentFile( path, out var stream ) ) throw new FileNotFoundException( path );
		using ( stream )
			return ReadWave( stream ) ?? throw new InvalidDataException( $"{path} isn't the kind of wave that it should be." );
	}

	/// <summary>The samples of a WAV file, or null if they aren't uncompressed 16-bit samples at <see cref="SampleRate"/>.</summary>
	static float[] ReadWave( Stream stream )
	{
		// "fmt " and "data"
		const uint formatChunk = 0x20746d66, dataChunk = 0x61746164;
		const int uncompressed = 1;
		using var reader = new BinaryReader( stream );
		var (channels, bits, rate) = (0, 0, 0);
		for ( long at = 12; at + 8 <= stream.Length; )
		{
			stream.Position = at;
			var (chunk, length) = (reader.ReadUInt32(), reader.ReadInt32());
			if ( length < 0 ) return null;
			if ( chunk == formatChunk )
			{
				if ( reader.ReadUInt16() != uncompressed ) return null;
				channels = reader.ReadUInt16();
				rate = reader.ReadInt32();
				stream.Position += 6;
				bits = reader.ReadUInt16();
			}
			else if ( chunk == dataChunk && bits == 16 && rate == SampleRate && channels > 0 )
				return Mix( reader.ReadBytes( (int)Math.Min( length, stream.Length - stream.Position ) ), channels );
			// Chunks start at even places
			at += 8L + length + (length & 1);
		}
		return null;
	}

	/// <summary>Turns 16-bit samples into numbers from -1 to 1, and several channels into their average.</summary>
	static float[] Mix( byte[] bytes, int channels )
	{
		var wave = new float[bytes.Length / (2 * channels)];
		for ( var i = 0; i < wave.Length; i++ )
			for ( var channel = 0; channel < channels; channel++ )
			{
				var sample = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian( bytes.AsSpan( (i * channels + channel) * 2 ) );
				wave[i] += sample / 32768f / channels;
			}
		return wave;
	}
}
