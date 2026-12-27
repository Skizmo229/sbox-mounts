using System;
using System.Buffers.Binary;

namespace Source1;

// CS:GO's branch bakes how much of the light is the sun's (BspFormat.HasBakedSunAmount), so that a live sun shadow takes only that part
// away. This file has what each step of the import does with those amounts: the lightmaps, the materials' inputs, and the static props'
// vertices.

partial class MapLoader
{
	/// <summary>
	/// Writes how much of each luxel (lightmap pixel) of a face is the sun's into the alpha of its encoded HDR light. For each light style,
	/// the map has the amounts in an extra plane after the planes of light: four bytes for each luxel, one for each plane of light.
	/// </summary>
	/// <param name="bsp">The map.</param>
	/// <param name="face">The face whose lightmap is written.</param>
	/// <param name="samples">The face's light as the map has it, without the extra planes.</param>
	/// <param name="luxels">How many luxels the face has.</param>
	/// <param name="planes">
	/// How many planes of light the face has: 1, or 4 for a bump-mapped face (the flat light and three directions).
	/// </param>
	/// <param name="styles">How bright each of the face's light styles is.</param>
	/// <param name="encoded">The light to write the amounts into, 8 bytes for each luxel.</param>
	private static void WriteSunAmounts( BspFile bsp, in BspFace face, ReadOnlySpan<byte> samples, int luxels, int planes,
		ReadOnlySpan<float> styles, Span<byte> encoded )
	{
		const int stride = 8;
		bool isBumped = planes == 4;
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
	/// Scales the sun amounts of the three bump directions so that the average light of the three is as bright as the flat light. The light
	/// itself gets the same correction when it is encoded, for each color channel.
	/// </summary>
	/// <param name="colors">A luxel's flat light, then its light from the three directions.</param>
	/// <param name="amounts">The sun amounts that belong to the same four.</param>
	private static void ScaleToFlatLight( ReadOnlySpan<Vector3> colors, Span<float> amounts )
	{
		var average = (colors[1] + colors[2] + colors[3]) * (1.0f / 3.0f);
		float total = average.x + average.y + average.z;
		float scale = total > 0 ? (colors[0].x + colors[0].y + colors[0].z) / total : 0;
		for ( int plane = 1; plane < 4; plane++ )
			amounts[plane] *= scale;
	}

	/// <summary>
	/// Keeps the live sun off a four-layer surface that has no live sun shadows, such as the ground of the 3D skybox. Its lightmap already
	/// holds the sun, and its shader would add the live one on top unless it knows the baked sun's light.
	/// </summary>
	private void LightOnlyByBakedSun( SourceMaterialOverrides bindings )
	{
		if ( !bindings.Flags["g_flSourceBakedSunShadows"] && _bakedShadowBindings.PropSun is var sun && sun != default )
			bindings.Vectors["g_vSourceBakedSunColor"] = sun;
	}
}

internal sealed partial class MapLightingBuilder
{
	/// <summary>
	/// Gives a material's inputs the sun's baked light and, for surfaces with the sun's live shadows, the direction of the sun.
	/// </summary>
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
	/// <summary>
	/// The sun's light, for static props to add to their baked light when the map keeps the two apart. It isn't an input of the material.
	/// </summary>
	internal Vector3 PropSun { get; set; }
}

internal sealed partial class StaticPropLighting
{
	/// <summary>How much of each vertex's light is the sun's, by mesh.</summary>
	private readonly Dictionary<(int BodyPart, int Model, int Lod, int Mesh), float[]> sunAmounts = [];

	/// <summary>How much of a vertex's light is the sun's, from 0 to 1. 0 for a map that doesn't say.</summary>
	public float GetSunAmount( (int BodyPart, int Model, int Lod, int Mesh) key, int vertex ) =>
		sunAmounts.GetValueOrDefault( key )?[vertex] ?? 0;

	/// <summary>
	/// Adds the sun's light to the vertex colors of a prop on a map with <see cref="BspFormat.HasBakedSunAmount"/>, whose baked colors
	/// leave the sun out.
	/// </summary>
	/// <param name="file">The prop's baked light, which has the sun amounts too.</param>
	/// <param name="mapped">The vertex colors by mesh, to add the sun to.</param>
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
				// The first strip group with this vertex sets its amount
				if ( float.IsNaN( amounts[original] ) )
					colors[original] += sun * (amounts[original] = amount);
				else if ( amounts[original] != amount )
					throw new InvalidDataException( "VHV strip groups disagree on their original vertex lighting." );
			}
		}
	}

	/// <summary>
	/// How much of the light in a vertex's sample is the sun's. A sample of 12 bytes has the light from three directions, with an amount in
	/// the fourth byte of each. Shorter samples have no amounts.
	/// </summary>
	private static float SunAmount( VhvFile.Mesh mesh, int vertex )
	{
		if ( mesh.Stride != 12 ) return 0;
		var sample = mesh.Colors.AsSpan( checked(vertex * mesh.Stride), mesh.Stride );
		// The three directions share the sun between them
		return (sample[3] + sample[7] + sample[11]) / 255f;
	}
}
