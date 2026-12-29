using System;

namespace Source1;

/// <summary>
/// What only some mounts read from particle systems, by the switches of <see cref="SourceGameMount"/>. The shared loader does its own
/// reading where a Try method returns false.
/// </summary>
internal sealed partial class SourceParticlePrefabLoader
{
	/// <summary>
	/// On a system that takes its color from control point 1, which the game sets as the effect's tint. Smoke and gas of Military Conflict:
	/// Vietnam do.
	/// </summary>
	internal const string ControlPointColorTag = "source1_cp1_color";

	/// <summary>In seconds. s&amp;box never ends a particle with a lifetime below about 0.0001.</summary>
	const float MinLifetime = 0.001f;

	string SourcePath => sourcePath;

	/// <summary>Limits that only count for the whole effect, not for the systems in it.</summary>
	void AddLimits( GameObject root, PcfFile.Element system )
	{
		AddPlayLimit( root, system );
		AddDrawDistance( root, system );
	}

	void AddDrawDistance( GameObject root, PcfFile.Element system )
	{
		const float unlimited = 100000;
		var distance = system.Number( "maximum draw distance", unlimited );
		if ( !Host.LimitsParticleDrawDistance || distance >= unlimited || system.Boolean( "screen space effect" )
			|| system.Boolean( "view model effect" ) ) return;
		root.AddComponent<SourceParticleDrawDistance>().Distance = distance;
	}

	/// <summary>A costly system can name a cheaper one to play while enough of the costly one are playing.</summary>
	void AddPlayLimit( GameObject root, PcfFile.Element system )
	{
		if ( !Host.SupportsCsgoParticles || system.Text( "fallback replacement definition" ) is not { Length: > 0 } cheaper
			|| system.Number( "fallback max count", -1 ) is not (> 0 and var maxCount) ) return;
		var limit = root.AddComponent<SourceParticleLimit>();
		limit.SystemName = system.Name;
		limit.MaxCount = (int)maxCount;
		limit.Replacement = cheaper;
	}

	/// <summary>Whether it bends the scene behind it, as heat haze and raindrops do.</summary>
	bool IsRefractMaterial( string material )
	{
		if ( string.IsNullOrWhiteSpace( material ) ) return false;
		try
		{
			return Host.GetSourceMaterial( material ).RefractiveBeam;
		}
		catch ( FileNotFoundException )
		{
			return false;
		}
	}
}
