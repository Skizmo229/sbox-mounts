using System;
using System.Buffers.Binary;

namespace Source1;

// CS:GO's branch bakes how much of the light is the sun's (BspFormat.HasBakedSunAmount), so that a live sun shadow takes only that part away.

partial class MapLoader
{
	/// <summary>
	/// Writes how much of each encoded HDR luxel is the sun's into its alpha. The map has it in a plane of its own after the light's: four bytes
	/// a luxel, one for each of the light's planes, for each style.
	/// </summary>
	private static void WriteSunAmounts( BspFile bsp, in BspFace face, ReadOnlySpan<byte> samples, int luxels, int planes, ReadOnlySpan<float> styles, Span<byte> encoded )
	{
		const int stride = 8;
		int planeBytes = checked(luxels * 4);
		var lighting = bsp.LightingData.AsSpan( face.LightOffset, checked(styles.Length * (planes + 1) * planeBytes) );
		Span<Vector3> colors = stackalloc Vector3[4];
		Span<float> amounts = stackalloc float[4];
		for ( int luxel = 0; luxel < luxels; luxel++ )
		{
			colors.Clear();
			amounts.Clear();
			for ( int style = 0; style < styles.Length; style++ )
			{
				float weight = styles[style];
				if ( weight <= 0 )
					continue;
				var sun = lighting.Slice( (style * (planes + 1) + planes) * planeBytes + luxel * 4, 4 );
				for ( int plane = 0; plane < planes; plane++ )
				{
					amounts[plane] += sun[plane] * (weight / 255);
					if ( planes == 4 )
						colors[plane] += LightmapCodec.Decode( samples.Slice( (style * planes + plane) * planeBytes + luxel * 4, 4 ) ) * weight;
				}
			}

			if ( planes == 4 )
			{
				// The same correction the light itself gets as it is encoded
				var average = (colors[1] + colors[2] + colors[3]) * (1.0f / 3.0f);
				float total = average.x + average.y + average.z;
				float scale = total > 0 ? (colors[0].x + colors[0].y + colors[0].z) / total : 0;
				for ( int plane = 1; plane < 4; plane++ )
					amounts[plane] *= scale;
			}
			for ( int plane = 0; plane < planes; plane++ )
				BinaryPrimitives.WriteUInt16LittleEndian( encoded[((plane * luxels + luxel) * stride + 6)..], (ushort)Math.Clamp( amounts[plane] * 4096.0f, 0, 65535 ) );
		}
	}
}

internal sealed partial class MapLightingBuilder
{
	private void AddBakedSun( SourceMaterialOverrides bindings, bool shadows )
	{
		var sun = bsp.Format.HasBakedSunAmount ? bsp.ImportedSunIndex : -1;
		if ( sun < 0 ) return;
		bindings.PropSun = bsp.worldLights[sun].Intensity;
		if ( !shadows || !bsp.HasLightmapSunAmount ) return;
		bindings.Vectors["g_vSourceBakedSunColor"] = bindings.PropSun;
		// Toward the sun, for the sun highlight of map surfaces ($phong)
		bindings.Vectors["g_vSourceSunDirection"] = -bsp.worldLights[sun].Normal;
	}
}

internal sealed partial class SourceMaterialOverrides
{
	/// <summary>The sun that props add to their baked light, where the map keeps it apart. It isn't a material input.</summary>
	internal Vector3 PropSun { get; set; }
}

internal sealed partial class StaticPropLighting
{
	private readonly Dictionary<(int BodyPart, int Model, int Lod, int Mesh), float[]> sunAmounts = [];

	/// <summary>How much of a vertex's light is the sun's, for maps that say.</summary>
	public float GetSunAmount( (int BodyPart, int Model, int Lod, int Mesh) key, int vertex ) => sunAmounts.GetValueOrDefault( key )?[vertex] ?? 0;

	/// <summary>The colors of such a map leave the sun out, so it is added to them here.</summary>
	private void AddBakedSun( VhvFile file, Dictionary<(int BodyPart, int Model, int Lod, int Mesh), Vector3[]> mapped )
	{
		if ( BakedShadowBindings?.PropSun is not { } sun || sun == default ) return;
		for ( int i = 0; i < file.Meshes.Length; i++ )
		{
			var source = vtx.LightingMeshes[i];
			var key = (source.BodyPart, source.Model, source.Lod, source.Mesh);
			var colors = mapped[key];
			if ( !sunAmounts.TryGetValue( key, out var amounts ) )
				Array.Fill( sunAmounts[key] = amounts = new float[colors.Length], float.NaN );
			for ( int vertex = 0; vertex < source.Vertices.Length; vertex++ )
			{
				int original = source.Vertices[vertex];
				var amount = SunAmount( file.Meshes[i], vertex );
				if ( float.IsNaN( amounts[original] ) )
					colors[original] += sun * (amounts[original] = amount);
				else if ( amounts[original] != amount )
					throw new InvalidDataException( "VHV strip groups disagree on their original vertex lighting." );
			}
		}
	}

	private static float SunAmount( VhvFile.Mesh mesh, int vertex )
	{
		if ( mesh.Stride != 12 ) return 0;
		var sample = mesh.Colors.AsSpan( checked(vertex * mesh.Stride), mesh.Stride );
		// The bump-lighting directions share the sun between them
		return (sample[3] + sample[7] + sample[11]) / 255f;
	}
}
