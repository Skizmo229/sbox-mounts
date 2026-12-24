using System;

namespace Source1.Mcv;

/// <summary>
/// Dyes the clothes of MCV's horde zombies, and the civilian uniform of its soldiers. Their materials have a mask of the cloth in the
/// texture's alpha ($blendtintbybasealpha), and the tint goes only where that mask is, so skin and blood keep their colors.
/// </summary>
static class ClothDye
{
	/// <summary>
	/// The colors of the civilian uniform. The first one leaves the cloth as it is. In the game a player mixes a color of their own from
	/// red, green and blue, none of which goes below 0.37.
	/// </summary>
	internal static readonly (string Name, Color32 Color)[] Civilian =
	[
		("Plain", new( 255, 255, 255 )), ("Khaki", new( 196, 178, 130 )), ("Tan", new( 186, 150, 104 )),
		("Brown", new( 146, 108, 95 )), ("Rust", new( 178, 104, 95 )), ("Red", new( 190, 95, 95 )),
		("Mustard", new( 200, 170, 95 )), ("Olive", new( 124, 130, 95 )), ("Green", new( 100, 140, 100 )),
		("Teal", new( 95, 140, 140 )), ("Light Blue", new( 120, 156, 196 )), ("Blue", new( 95, 110, 170 )),
		("Purple", new( 134, 100, 150 )), ("Gray", new( 150, 150, 146 )), ("Dark Gray", new( 96, 96, 100 ))
	];

	/// <summary>
	/// The colors of zombies' clothes, as peasants and soldiers wear them: faded khaki, olive, blues, browns, grays and white.
	/// </summary>
	static readonly Color32[] Dyes =
	[
		new( 196, 178, 130 ), new( 150, 140, 96 ), new( 118, 128, 80 ), new( 82, 104, 72 ), new( 64, 78, 120 ), new( 112, 142, 172 ),
		new( 146, 104, 72 ), new( 172, 96, 64 ), new( 150, 150, 146 ), new( 96, 96, 100 ), new( 236, 232, 220 ), new( 186, 160, 120 )
	];

	/// <summary>
	/// The dyed copies of materials, each with the import of the material that it is a copy of. When the game is mounted again, its
	/// textures are loaded anew but a copy keeps the old ones, so a copy of an older import has to be made again.
	/// </summary>
	static readonly Dictionary<(Material Original, Color32 Tint), (Material Cloth, object Import)> Dyed = new();
	/// <summary>What <see cref="IsTintable"/> found, by the materials' names.</summary>
	static readonly Dictionary<string, bool> Tintable = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>
	/// The dyes that <see cref="Random"/> has given out, one bit for each. A dye isn't given out again until all of them have been, so that
	/// zombies who come together have different colors. This isn't a list, because a hotload can keep a list's count but lose its contents.
	/// </summary>
	static int _dealt;

	/// <summary>
	/// Picks one of the zombies' dyes, a little lighter or darker each time. There are only six shades of each, because the dyed copy of a
	/// material is kept for every color.
	/// </summary>
	internal static Color Random()
	{
		if ( _dealt == (1 << Dyes.Length) - 1 ) _dealt = 0;
		int next;
		do next = Game.Random.Int( 0, Dyes.Length - 1 );
		while ( (_dealt & 1 << next) != 0 );
		_dealt |= 1 << next;
		var dye = Dyes[next].ToColor();
		var shade = 0.85f + 0.05f * Game.Random.Int( 0, 5 );
		return new Color( Math.Min( dye.r * shade, 1 ), Math.Min( dye.g * shade, 1 ), Math.Min( dye.b * shade, 1 ) );
	}

	/// <summary>Dyes every material of a body that has a mask of its cloth. White puts the game's own materials back.</summary>
	internal static void Dye( SkinnedModelRenderer renderer, Color color, string mountName )
	{
		if ( !renderer.IsValid() || renderer.Model is not { IsError: false }
			|| Sandbox.Mounting.Directory.Get( mountName ) is not SourceGameMount mount ) return;
		var prefix = $"source1/{mountName}/";
		var tint = (Color32)color;
		var white = tint.r == 255 && tint.g == 255 && tint.b == 255;
		var materials = renderer.Materials;
		for ( var i = 0; i < materials.Count; i++ )
		{
			var original = materials.GetOriginal( i );
			if ( !original.IsValid() || !original.Name.StartsWith( prefix, StringComparison.OrdinalIgnoreCase )
				|| !IsTintable( mount, original.Name[prefix.Length..] ) )
			{
				// The renderer may have had another body before, which left its dyed cloth in this material's place.
				if ( materials.GetOverride( i ) is { } left && Dyed.Values.Any( dye => dye.Cloth == left ) )
					materials.SetOverride( i, null );
				continue;
			}
			materials.SetOverride( i, white ? null : DyedCopy( mount, original, tint ) );
		}
	}

	/// <summary>The copy of a material in a color, which is made the first time.</summary>
	static Material DyedCopy( SourceGameMount mount, Material original, Color32 tint )
	{
		var import = mount.GetMaterialSource( original );
		if ( Dyed.TryGetValue( (original, tint), out var dyed ) && dyed.Cloth.IsValid() && ReferenceEquals( dyed.Import, import ) )
			return dyed.Cloth;
		var cloth = original.CreateCopy();
		// The shader reads the tint as linear light, as it does the material's own $color2.
		cloth.Set( "g_vSourceColorTint", tint.ToColor( srgb: true ) );
		Dyed[(original, tint)] = (cloth, import);
		return cloth;
	}

	/// <summary>Whether one of the game's materials has a mask of its cloth, by the material's path.</summary>
	static bool IsTintable( SourceGameMount mount, string name )
	{
		if ( Tintable.TryGetValue( name, out var known ) ) return known;
		var path = System.IO.Path.ChangeExtension( name, ".vmt" );
		var tintable = false;
		try
		{
			if ( mount.GetByPath( $"mount://{mount.Ident}/{path}.vmat" ) is not null )
			{
				var source = mount.GetSourceMaterial( path ).Source;
				tintable = new VmtParameters( VmtFile.SelectParameters( source ), path ).Boolean( "$blendtintbybasealpha" );
			}
		}
		catch ( Exception e )
		{
			Log.Trace( $"{path}: {e.Message}" );
		}
		return Tintable[name] = tintable;
	}
}
