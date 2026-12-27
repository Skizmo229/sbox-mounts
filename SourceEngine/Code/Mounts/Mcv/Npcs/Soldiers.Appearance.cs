using System;

namespace Source1.Mcv;

// The soldiers' models and materials.
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>Number of choices, by the model's path and the body group's name.</summary>
	readonly Dictionary<string, Dictionary<string, int>> _bodyGroupCounts = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<(Material, string), Material> _paintedHeads = [];

	/// <summary>How many choices a body group of a soldier's model has. Reads only the model's header, not its meshes.</summary>
	/// <param name="bodyGroup">Name in the game's files.</param>
	internal int GetBodyGroupChoiceCount( string modelPath, string bodyGroup )
	{
		if ( !_bodyGroupCounts.TryGetValue( modelPath, out var parts ) )
		{
			if ( !TryOpenContentFile( modelPath, out var stream ) ) return 0;
			using ( stream )
			{
				var mdl = new MdlFile( stream );
				parts = Enumerable.Range( 0, mdl.BodyPartCount ).DistinctBy( mdl.GetBodyPartName, StringComparer.OrdinalIgnoreCase )
					.ToDictionary( mdl.GetBodyPartName, i => mdl.GetBodyPart( i ).NumModels, StringComparer.OrdinalIgnoreCase );
			}
			_bodyGroupCounts[modelPath] = parts;
		}
		return parts.GetValueOrDefault( bodyGroup );
	}

	/// <summary>
	/// The material of a soldier's head with face paint, or null for a material that isn't a head's. The game's head materials name the
	/// texture with the paints, but don't show it until a paint is chosen.
	/// </summary>
	/// <param name="paintName">Name in the loadout file.</param>
	internal Material GetPaintedHead( Material head, string section, string paintName )
	{
		const string paints = "models/player/facepaint/facepaints_full";
		if ( head is null || GetMaterialSource( head )?.Source.Parameters.GetValueOrDefault( "$detail" ) != paints
			|| VietnamLoadouts?.GetFacePaint( section, paintName ) is not { } paint ) return null;
		var key = (head, $"{section}_{paintName}".ToLowerInvariant());
		if ( _paintedHeads.TryGetValue( key, out var painted ) && painted.IsValid ) return painted;
		var bindings = new SourceMaterialOverrides();
		bindings.Textures["g_tDetail"] = GetSourceTexture( paints ).GetFrame( paint.Frame );
		bindings.Scalars["g_flSourceDetailBlendFactor"] = 1;
		bindings.Vectors["g_vSourceDetailTransformU"] = new( paint.Scale.x, 0, paint.Offset.x );
		bindings.Vectors["g_vSourceDetailTransformV"] = new( 0, paint.Scale.y, paint.Offset.y );
		var path = $"{System.IO.Path.ChangeExtension( head.Name, null )}_{key.Item2}.vmat";
		return _paintedHeads[key] = CreateMaterialVariant( head, path, bindings );
	}
}
