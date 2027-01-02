using System;

namespace Source1.Mcv;

/// <summary>
/// Dyes the clothes of the horde zombies and the civilian uniform of the soldiers. Their materials have a mask of the cloth in the
/// texture's alpha ($blendtintbybasealpha), and only the cloth takes the tint, not skin and blood.
/// </summary>
static class ClothDye
{
	/// <summary>
	/// Chosen for this mount. In the game, a player mixes a color of their own from red, green and blue, none of which goes below 0.37. The
	/// first one leaves the cloth as it is.
	/// </summary>
	internal static readonly (string Name, Color32 Color)[] CivilianColors =
	[
		("Plain", new( 255, 255, 255 )),
		("Khaki", new( 196, 178, 130 )),
		("Tan", new( 186, 150, 104 )),
		("Brown", new( 146, 108, 95 )),
		("Rust", new( 178, 104, 95 )),
		("Red", new( 190, 95, 95 )),
		("Mustard", new( 200, 170, 95 )),
		("Olive", new( 124, 130, 95 )),
		("Green", new( 100, 140, 100 )),
		("Teal", new( 95, 140, 140 )),
		("Light Blue", new( 120, 156, 196 )),
		("Blue", new( 95, 110, 170 )),
		("Purple", new( 134, 100, 150 )),
		("Gray", new( 150, 150, 146 )),
		("Dark Gray", new( 96, 96, 100 ))
	];

	/// <summary>Faded khaki, olive, blues, browns, grays and white, as peasants and soldiers wear.</summary>
	static readonly Color32[] ZombieColors =
	[
		new( 196, 178, 130 ), new( 150, 140, 96 ), new( 118, 128, 80 ), new( 82, 104, 72 ), new( 64, 78, 120 ), new( 112, 142, 172 ),
		new( 146, 104, 72 ), new( 172, 96, 64 ), new( 150, 150, 146 ), new( 96, 96, 100 ), new( 236, 232, 220 ), new( 186, 160, 120 )
	];

	/// <summary>
	/// Each with the import that it was copied from. When the game is mounted again, its textures are loaded anew but a copy keeps the old
	/// ones, so a copy of an older import has to be made again.
	/// </summary>
	static readonly Dictionary<(Material Original, Color32 Tint), (Material Cloth, object Import)> DyedCopies = new();
	/// <summary>What <see cref="IsTintable"/> found, by path.</summary>
	static readonly Dictionary<string, bool> TintableMaterials = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>
	/// One bit for each color. None comes twice until all have been used, so that zombies who come together look different. Not a list,
	/// because a hotload can keep a list's count but lose its contents.
	/// </summary>
	static int _usedZombieColors;

	/// <summary>Picks a color in one of six shades. Not more, because every color keeps its own copy of a material.</summary>
	internal static Color PickZombieColor()
	{
		if ( _usedZombieColors == (1 << ZombieColors.Length) - 1 ) _usedZombieColors = 0;
		int index;
		do index = Game.Random.Int( 0, ZombieColors.Length - 1 );
		while ( (_usedZombieColors & 1 << index) != 0 );
		_usedZombieColors |= 1 << index;
		var color = ZombieColors[index].ToColor();
		var brightness = 0.85f + 0.05f * Game.Random.Int( 0, 5 );
		return new Color( Math.Min( color.r * brightness, 1 ), Math.Min( color.g * brightness, 1 ), Math.Min( color.b * brightness, 1 ) );
	}

	/// <summary>Dyes every material of a body that has a mask of its cloth. White brings back the game's own materials.</summary>
	internal static void Apply( ModelRenderer renderer, Color color, string mountName )
	{
		if ( !renderer.IsValid() || renderer.Model is not { IsError: false }
			|| Sandbox.Mounting.Directory.Get( mountName ) is not SourceGameMount mount ) return;
		var prefix = $"source1/{mountName}/";
		var tint = (Color32)color;
		var isWhite = tint.r == 255 && tint.g == 255 && tint.b == 255;
		var materials = renderer.Materials;
		for ( var i = 0; i < materials.Count; i++ )
		{
			var original = materials.GetOriginal( i );
			if ( !original.IsValid() || !original.Name.StartsWith( prefix, StringComparison.OrdinalIgnoreCase )
				|| !IsTintable( mount, original.Name[prefix.Length..] ) )
			{
				// The renderer may have had another body before, which left its dyed cloth in this material's place.
				if ( materials.GetOverride( i ) is { } oldOverride && DyedCopies.Values.Any( dye => dye.Cloth == oldOverride ) )
					materials.SetOverride( i, null );
				continue;
			}
			materials.SetOverride( i, isWhite ? null : GetDyedCopy( mount, original, tint ) );
		}
	}

	/// <summary>Whether any material of a model has a mask of its cloth.</summary>
	internal static bool CanDye( Model model, string mountName )
	{
		if ( model is not { IsError: false } || Sandbox.Mounting.Directory.Get( mountName ) is not SourceGameMount mount ) return false;
		var prefix = $"source1/{mountName}/";
		return model.Materials.Any( material => material.IsValid()
			&& material.Name.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) && IsTintable( mount, material.Name[prefix.Length..] ) );
	}

	static Material GetDyedCopy( SourceGameMount mount, Material original, Color32 tint )
	{
		var import = mount.GetMaterialSource( original );
		if ( DyedCopies.TryGetValue( (original, tint), out var dyed ) && dyed.Cloth.IsValid() && ReferenceEquals( dyed.Import, import ) )
			return dyed.Cloth;
		var cloth = original.CreateCopy();
		// The shader reads the tint as linear light, as it does the material's own $color2.
		cloth.Set( "g_vSourceColorTint", tint.ToColor( srgb: true ) );
		DyedCopies[(original, tint)] = (cloth, import);
		return cloth;
	}

	static bool IsTintable( SourceGameMount mount, string name )
	{
		if ( TintableMaterials.TryGetValue( name, out var known ) ) return known;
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
		return TintableMaterials[name] = tintable;
	}
}
