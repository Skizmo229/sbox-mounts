using System;

namespace Source1.Mcv;

/// <summary>
/// What an engine sounds like at any speed. MCV only has recordings of engines that idle, so this takes one apart into the single beats of its
/// cylinders, and lays those down again as fast as they come in an engine that turns that fast. Played faster instead, it would squeak. Every voice is
/// made on the player's own machine the first time that it's heard, from the files of the game.
/// </summary>
internal sealed class EngineVoice
{
	/// <summary>
	/// A recording, how many beats it has in a second, and how many of those go by before they start over. Then how loud it is among the others, and how
	/// much higher its beats are played, for an engine that is smaller than the one it's of.
	/// </summary>
	readonly record struct Take( string Path, float Rate, int Cycle, float Share = 1, float Pitch = 1 );

	/// <summary>One speed of an engine, in beats a second, while it pulls and while it's let go. Both have the same beats at the same time.</summary>
	internal sealed record Layer( float Rate, SoundFile Pull, SoundFile Coast );

	internal enum Kinds { Car, Truck, Diesel, TwoStroke, Single, Tracks }

	const string Truck = "sound/ambient/ambient_truck_engine_idle.wav", Car = "sound/ambient/vietnam_ambient_caridle_loop.wav",
		Saw = "sound/weapons/weapon_chainsaw/chainsaw_gunfire_loop_attack.wav";
	static readonly string[] Metal =
	[
		"metal_box_impact_soft1", "metal_box_impact_soft2", "metal_box_impact_soft3", "chain_impact_soft1", "chain_impact_soft3", "metal_solid_impact_soft1", "metal_solid_impact_soft2"
	];

	const int Rate = 44100;
	const float Length = 2.4f, Loudness = 0.16f;

	readonly Take[] _takes;
	readonly float[] _rates;
	/// <summary>How much brighter beats get as they come faster, how much is added above the low notes, and the highest notes left in either way.</summary>
	readonly float _tone, _bright, _pullTop, _coastTop;

	EngineVoice( Take[] takes, float[] rates, float tone, float bright, float pullTop, float coastTop ) =>
		(_takes, _rates, _tone, _bright, _pullTop, _coastTop) = (takes, rates, tone, bright, pullTop, coastTop);

	static readonly Dictionary<Kinds, EngineVoice> Voices = new()
	{
		[Kinds.Car] = new( [new( Car, 37.7f, 4 ), new( Truck, 24.5f, 4, 0.9f, 1.5f )], [24, 34, 48, 68, 96, 136, 190], 0.45f, 1.4f, 5500, 1700 ),
		[Kinds.Truck] = new( [new( Truck, 24.5f, 6 ), new( Car, 37.7f, 6, 0.6f )], [20, 28, 40, 57, 80, 113, 160], 0.4f, 0.9f, 4500, 1500 ),
		[Kinds.Diesel] = new( [new( Truck, 24.5f, 6 )], [18, 25, 36, 51, 72, 102, 145], 0.35f, 1.2f, 5000, 1600 ),
		[Kinds.TwoStroke] = new( [new( Saw, 100.2f, 2 )], [16, 24, 36, 54, 80, 120], 0.3f, 0, 3200, 1300 ),
		[Kinds.Single] = new( [new( Truck, 24.5f, 2, 1, 1.9f )], [8, 12, 18, 27, 40], 0.35f, 1, 4000, 1500 ),
		[Kinds.Tracks] = new( [], [4, 7, 12, 20, 32], 0, 0, 3500, 2200 )
	};

	static readonly Dictionary<Kinds, Layer[]> _made = [];
	static readonly HashSet<Kinds> _making = [];

	/// <summary>The layers of a voice from slow to fast, or null until they are there.</summary>
	internal static Layer[] Of( Kinds kind, SourceGameMount mount )
	{
		if ( _made.TryGetValue( kind, out var layers ) && layers.All( layer => layer.Pull.IsValid() && layer.Coast.IsValid() ) ) return layers;
		if ( _making.Add( kind ) ) Make( kind, mount );
		return null;
	}

	static async void Make( Kinds kind, SourceGameMount mount )
	{
		try
		{
			var voice = Voices[kind];
			var waves = await GameTask.RunInThreadAsync( () => voice.Render( mount ) );
			SoundFile File( string name, byte[] wave ) => SoundFile.FromPcm( $"mcv/engines/{kind}_{name}.vsnd".ToLowerInvariant(), wave, new SoundFile.PcmOptions { Channels = 1, Rate = Rate, Bits = 16, Loop = true } );
			if ( waves is not null ) _made[kind] = [.. waves.Select( ( wave, i ) => new Layer( voice._rates[i], File( $"{i}_pull", wave.Pull ), File( $"{i}_coast", wave.Coast ) ) )];
		}
		catch ( Exception e ) when ( e is IOException or InvalidDataException )
		{
			Log.Trace( $"No sound for {kind} engines: {e.Message}" );
		}
		finally
		{
			// What fails once isn't tried again.
			if ( _made.ContainsKey( kind ) ) _making.Remove( kind );
		}
	}

	/// <summary>A recording, the places in it where its beats are, and how far apart those are.</summary>
	sealed record Beats( float[] Wave, int[] Marks, float Spacing, int Cycle, float Share, float Pitch );

	(byte[] Pull, byte[] Coast)[] Render( SourceGameMount mount )
	{
		var sources = _takes.Length > 0 ? _takes.Select( take => Find( Read( mount, take.Path ), take ) ).ToArray() : [Clanks( mount )];
		if ( sources.Any( source => source.Marks.Length < source.Cycle * 3 ) ) return null;
		return [.. _rates.Select( rate =>
		{
			var wave = Lay( sources, rate );
			return (Write( Finish( wave, true ) ), Write( Finish( wave, false ) ));
		} )];
	}

	/// <summary>Lays beats down in a ring, so that it has no seam where it starts over.</summary>
	float[] Lay( Beats[] sources, float rate )
	{
		var cycle = sources.Max( source => source.Cycle );
		var count = Math.Max( 1, (int)MathF.Round( Length * rate / cycle ) ) * cycle;
		var wave = new float[(int)MathF.Round( count * Rate / rate )];
		var spacing = Rate / rate;
		foreach ( var (from, marks, own, turns, share, pitch) in sources )
		{
			// Every machine makes the same.
			var random = new Random( 3 );
			var speed = pitch * MathF.Pow( rate * own / Rate, _tone );
			var before = (int)MathF.Min( 0.45f * own, 0.6f * spacing );
			var after = (int)MathF.Min( 1.1f * own, 2.4f * spacing );
			var usable = marks.Where( mark => mark > before * speed + 2 && mark < from.Length - after * speed - 2 ).ToArray();
			var cycles = usable.Length / turns;
			if ( cycles == 0 ) continue;
			var part = new float[wave.Length];
			var start = 0;
			for ( var beat = 0; beat < count; beat++ )
			{
				// One cycle after another as they were, from somewhere else every time.
				if ( beat % turns == 0 ) start = count <= usable.Length ? beat % (cycles * turns) : random.Next( cycles ) * turns;
				var mark = usable[start + beat % turns];
				var middle = (int)((beat + (random.NextSingle() - 0.5f) * 0.04f) * spacing);
				var loud = 0.93f + 0.14f * random.NextSingle();
				for ( var i = -before; i < after; i++ )
				{
					var at = mark + i * speed;
					var whole = (int)at;
					var fade = 0.5f + 0.5f * MathF.Cos( MathF.PI * i / (i < 0 ? before : after) );
					part[(middle + i + wave.Length) % wave.Length] += MathX.Lerp( from[whole], from[whole + 1], at - whole ) * fade * loud;
				}
			}
			var level = share / MathF.Max( Level( part ), 1e-5f );
			for ( var i = 0; i < wave.Length; i++ ) wave[i] += part[i] * level;
		}
		return wave;
	}

	/// <summary>An engine that pulls is harsher, and one that is let go is dull.</summary>
	float[] Finish( float[] wave, bool isPulling )
	{
		var level = 0.9f / MathF.Max( Level( wave ), 1e-5f );
		var done = new float[wave.Length];
		float low = 0, first = 0, second = 0;
		var (split, top) = (Share( 500 ), Share( isPulling ? _pullTop : _coastTop ));
		// Twice round, so that the filters come to the start as they leave the end.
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

	/// <summary>How much of the way a value goes in one sample, for a filter that lets through what is below this many hertz.</summary>
	static float Share( float hertz ) => 1 - MathF.Exp( -MathF.Tau * hertz / Rate );

	static float Level( float[] wave ) => MathF.Sqrt( wave.Sum( value => value * value ) / wave.Length );

	static byte[] Write( float[] wave )
	{
		var bytes = new byte[wave.Length * 2];
		for ( var i = 0; i < wave.Length; i++ )
			System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian( bytes.AsSpan( i * 2 ), (short)(wave[i].Clamp( -1, 1 ) * short.MaxValue) );
		return bytes;
	}

	/// <summary>Finds the loudest point of every beat, each about as far from the one before as the recording has them.</summary>
	static Beats Find( float[] wave, Take take )
	{
		const float Seconds = 8;
		wave = wave[..Math.Min( wave.Length, (int)(Seconds * Rate) )];
		var spacing = Rate / take.Rate;
		var loud = new float[wave.Length];
		float low = 0, first = 0, second = 0;
		var (rumble, smooth) = (Share( 60 ), Share( 160 ));
		for ( var i = 0; i < wave.Length; i++ )
		{
			low += (wave[i] - low) * rumble;
			first += (MathF.Abs( wave[i] - low ) - first) * smooth;
			second += (first - second) * smooth;
			loud[i] = second;
		}
		// The filters are that much behind.
		const int late = Rate / 480;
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

	/// <summary>The links of a tank's tracks as they come down: pieces of steel and chain that fall, one after the other.</summary>
	static Beats Clanks( SourceGameMount mount )
	{
		const int Room = Rate / 4;
		var wave = new float[Room * (Metal.Length * 3 + 2)];
		var marks = new List<int>();
		var pieces = Metal.Select( name => Read( mount, $"sound/physics/metal/{name}.wav" ) ).ToArray();
		for ( var i = 0; i < pieces.Length * 3; i++ )
		{
			var piece = pieces[i * 3 % pieces.Length];
			var at = Room * (i + 1);
			var level = 0.12f / MathF.Max( Level( piece ), 1e-5f );
			for ( var s = 0; s < Math.Min( piece.Length, Room ); s++ ) wave[at + s] = piece[s] * level;
			marks.Add( at + Rate / 200 );
		}
		return new( wave, [.. marks], Rate / 9f, 7, 1, 1 );
	}

	/// <summary>The left and right of one of the game's waves together.</summary>
	static float[] Read( SourceGameMount mount, string path )
	{
		if ( !mount.TryOpenContentFile( path, out var stream ) ) throw new FileNotFoundException( path );
		using ( stream )
		{
			using var reader = new BinaryReader( stream );
			var (channels, bits, rate) = (0, 0, 0);
			for ( long at = 12; at + 8 <= stream.Length; )
			{
				stream.Position = at;
				var (chunk, length) = (reader.ReadUInt32(), reader.ReadInt32());
				if ( length < 0 ) break;
				if ( chunk == 0x20746d66 )
				{
					if ( reader.ReadUInt16() != 1 ) break;
					channels = reader.ReadUInt16();
					rate = reader.ReadInt32();
					stream.Position += 6;
					bits = reader.ReadUInt16();
				}
				else if ( chunk == 0x61746164 && bits == 16 && rate == Rate && channels > 0 )
				{
					var bytes = reader.ReadBytes( (int)Math.Min( length, stream.Length - stream.Position ) );
					var wave = new float[bytes.Length / (2 * channels)];
					for ( var i = 0; i < wave.Length; i++ )
						for ( var channel = 0; channel < channels; channel++ )
							wave[i] += System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian( bytes.AsSpan( (i * channels + channel) * 2 ) ) / 32768f / channels;
					return wave;
				}
				at += 8L + length + (length & 1);
			}
		}
		throw new InvalidDataException( $"{path} isn't the kind of wave that it should be." );
	}
}
