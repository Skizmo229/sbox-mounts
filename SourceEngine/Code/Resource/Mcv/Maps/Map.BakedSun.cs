using System;
using System.Buffers.Binary;

namespace Source1;

// CS:GO's branch bakes how much of the light is the sun's (BspFormat.HasBakedSunAmount), so that a live sun shadow only takes that part
// away. Each step of the import has its share of the work here: the lightmaps, the materials, and the static props' vertices.

partial class MapLoader
{
	/// <summary>
	/// Writes how much of a face's light is the sun's into the alpha of its encoded HDR light. For each light style, the map has the
	/// amounts in an extra plane after the planes of light: four bytes per luxel, one for each plane of light.
	/// </summary>
	/// <param name="samples">The face's light as in the map, without the extra planes.</param>
	/// <param name="planes">1, or 4 for a bump-mapped face: the flat light and three directions.</param>
	/// <param name="encoded">8 bytes per luxel.</param>
	private static void WriteSunAmounts( BspFile bsp, in BspFace face, ReadOnlySpan<byte> samples, int luxels, int planes,
		ReadOnlySpan<float> styleWeights, Span<byte> encoded )
	{
		const int stride = 8;
		bool isBumped = planes == 4;
		int planeBytes = checked(luxels * 4);
		var lighting = bsp.LightingData.AsSpan( face.LightOffset, checked(styleWeights.Length * (planes + 1) * planeBytes) );
		Span<Vector3> colors = stackalloc Vector3[4];
		Span<float> amounts = stackalloc float[4];
		for ( int luxel = 0; luxel < luxels; luxel++ )
		{
			colors.Clear();
			amounts.Clear();
			for ( int style = 0; style < styleWeights.Length; style++ )
			{
				float weight = styleWeights[style];
				if ( weight <= 0 )
					continue;
				var sun = lighting.Slice( (style * (planes + 1) + planes) * planeBytes + luxel * 4, 4 );
				for ( int plane = 0; plane < planes; plane++ )
					amounts[plane] += sun[plane] * (weight / 255);
				if ( !isBumped )
					continue;
				for ( int plane = 0; plane < planes; plane++ )
					colors[plane] += LightmapCodec.Decode( samples.Slice( (style * planes + plane) * planeBytes + luxel * 4, 4 ) ) * weight;
			}

			if ( isBumped )
				ScaleToFlatLight( colors, amounts );
			for ( int plane = 0; plane < planes; plane++ )
				BinaryPrimitives.WriteUInt16LittleEndian( encoded[((plane * luxels + luxel) * stride + 6)..],
					(ushort)Math.Clamp( amounts[plane] * 4096.0f, 0, 65535 ) );
		}
	}

	/// <summary>
	/// The average light of the three bump directions is made as bright as the flat light when it is encoded. This scales their sun amounts
	/// in the same way.
	/// </summary>
	/// <param name="colors">A luxel's flat light, then its light from the three directions.</param>
	private static void ScaleToFlatLight( ReadOnlySpan<Vector3> colors, Span<float> amounts )
	{
		var average = (colors[1] + colors[2] + colors[3]) * (1.0f / 3.0f);
		float total = average.x + average.y + average.z;
		float scale = total > 0 ? (colors[0].x + colors[0].y + colors[0].z) / total : 0;
		for ( int plane = 1; plane < 4; plane++ )
			amounts[plane] *= scale;
	}

	/// <summary>
	/// Keeps the live sun off a four-layer surface without live sun shadows, such as the ground of the 3D skybox. Its lightmap already
	/// holds the sun, and its shader would add the live one on top unless it gets the baked sun's color.
	/// </summary>
	private void ExcludeLiveSun( SourceMaterialOverrides bindings )
	{
		if ( !bindings.Flags["g_flSourceBakedSunShadows"] && _bakedShadowBindings.SunLight is var sun && sun != default )
			bindings.Vectors["g_vSourceBakedSunColor"] = sun;
	}
}

internal sealed partial class MapLightingBuilder
{
	/// <summary>
	/// Notes the baked sun's color, and gives it and the sun's direction to the material of a surface with live sun shadows.
	/// </summary>
	private void AddBakedSun( SourceMaterialOverrides bindings, bool hasLiveShadows )
	{
		var sun = bsp.Format.HasBakedSunAmount ? bsp.ImportedSunIndex : -1;
		if ( sun < 0 ) return;
		bindings.SunLight = bsp.worldLights[sun].Intensity;
		if ( !hasLiveShadows || !bsp.HasLightmapSunAmount ) return;
		bindings.Vectors["g_vSourceBakedSunColor"] = bindings.SunLight;
		// Toward the sun, for the highlight of map surfaces ($phong)
		bindings.Vectors["g_vSourceSunDirection"] = -bsp.worldLights[sun].Normal;
	}
}

internal sealed partial class SourceMaterialOverrides
{
	/// <summary>The baked sun's color, for static props, whose baked light leaves the sun out, and four-layer surfaces.</summary>
	internal Vector3 SunLight { get; set; }
}

internal sealed partial class StaticPropLighting
{
	private readonly Dictionary<(int BodyPart, int Model, int Lod, int Mesh), float[]> sunAmounts = [];

	/// <summary>How much of a vertex's light is the sun's, from 0 to 1.</summary>
	public float GetSunAmount( (int BodyPart, int Model, int Lod, int Mesh) key, int vertex ) =>
		sunAmounts.GetValueOrDefault( key )?[vertex] ?? 0;

	/// <summary>Adds the sun to a prop's vertex colors, which leave it out with <see cref="BspFormat.HasBakedSunAmount"/>.</summary>
	private void AddBakedSun( VhvFile file, Dictionary<(int BodyPart, int Model, int Lod, int Mesh), Vector3[]> vertexColors )
	{
		if ( BakedShadowBindings?.SunLight is not { } sun || sun == default ) return;
		for ( int i = 0; i < file.Meshes.Length; i++ )
		{
			var source = vtx.LightingMeshes[i];
			var key = (source.BodyPart, source.Model, source.Lod, source.Mesh);
			var colors = vertexColors[key];
			if ( !sunAmounts.TryGetValue( key, out var amounts ) )
				Array.Fill( sunAmounts[key] = amounts = new float[colors.Length], float.NaN );
			for ( int vertex = 0; vertex < source.Vertices.Length; vertex++ )
			{
				int original = source.Vertices[vertex];
				var amount = SunAmount( file.Meshes[i], vertex );
				// The first strip group with this vertex sets its amount
				if ( float.IsNaN( amounts[original] ) )
					colors[original] += sun * (amounts[original] = amount);
				else if ( amounts[original] != amount )
					throw new InvalidDataException( "VHV strip groups disagree on their original vertex lighting." );
			}
		}
	}

	/// <summary>A sample of 12 bytes has the light from three directions, each with its sun amount in the fourth byte.</summary>
	private static float SunAmount( VhvFile.Mesh mesh, int vertex )
	{
		if ( mesh.Stride != 12 ) return 0;
		var sample = mesh.Colors.AsSpan( checked(vertex * mesh.Stride), mesh.Stride );
		// The three directions share the sun between them
		return (sample[3] + sample[7] + sample[11]) / 255f;
	}
}
