namespace Source1.Mcv;

/// <summary>Loads the model of an aircraft.</summary>
internal sealed class AircraftModelLoader( AircraftShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildAircraft( Host, shape, Path );
}

/// <summary>Loads the model of one of the parts that an aircraft comes apart into.</summary>
internal sealed class AircraftPartLoader( AircraftShape shape, string part ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildAircraftPart( Host, shape, part, Path );
}

/// <summary>
/// Loads one of the game's long recordings of an engine or a rotor as a sound that is heard from far away. Whoever plays the sound starts
/// it over when it ends.
/// </summary>
internal sealed class AircraftSoundLoader( string wave, float volume, float distance ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => new SoundEvent
	{
		Sounds = Application.IsHeadless ? [] : [Host.LoadContentSound( $"sound/{wave}", "", 0 )],
		Volume = volume, Pitch = 1,
		Distance = distance, DistanceAttenuation = true, FalloffMode = SoundFalloffMode.Curve,
		Falloff = new Curve(
			new Curve.Frame( 0, 1 ), new Curve.Frame( 0.15f, 0.7f ), new Curve.Frame( 0.5f, 0.2f ), new Curve.Frame( 1, 0 ) )
	};
}
