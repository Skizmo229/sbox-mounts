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

	/// <summary>A Refract material bends the scene behind the particle by its normal map, and has no picture of its own.</summary>
	/// <param name="refractNormal">The normal map as the engine's refraction needs it.</param>
	bool TryRefractMaterial( string material, out VmtFile source, out VmtParameters parameters, out SourceTexture normal,
		out Texture refractNormal )
	{
		source = null;
		parameters = default;
		normal = null;
		refractNormal = null;
		try
		{
			var asset = Host.GetSourceMaterial( material );
			if ( !asset.RefractiveBeam || string.IsNullOrWhiteSpace( asset.BeamTexturePath ) ) return false;
			source = asset.Source;
			parameters = new VmtParameters( VmtFile.SelectParameters( source ), material );
			normal = Host.GetSourceTexture( asset.BeamTexturePath );
			refractNormal = CreateRefractNormal( normal, asset.BeamTexturePath );
			return true;
		}
		catch ( FileNotFoundException e )
		{
			unsupported.Add( $"missing particle art: {e.FileName}" );
			return false;
		}
	}

	/// <summary>
	/// Source's Refract scales the bend by the normal map's alpha, if it has one: a raindrop's map bends only where the drop is. The engine
	/// reads only red and green, so the alpha is multiplied into them. Maps that are cut into sequences are left as they are.
	/// </summary>
	Texture CreateRefractNormal( SourceTexture source, string path )
	{
		if ( (source.Header.Flags & (VtfFlags.ONEBITALPHA | VtfFlags.EIGHTBITALPHA)) == 0 || source.Sheet is { Sequences.Length: > 0 } )
			return source.GetFrame( 0 );
		var name = $"source1/{Host.Ident}/{VmtFile.NormalizePath( path, ".vtf" )}.refract";
		return source.CreateConverted( name, normal => new( ToByte( 0.5f + (normal.x - 0.5f) * normal.w ),
			ToByte( 0.5f + (normal.y - 0.5f) * normal.w ), ToByte( normal.z ), ToByte( normal.w ) ) );

		static byte ToByte( float value ) => (byte)MathF.Round( Math.Clamp( value, 0, 1 ) * 255 );
	}
}
