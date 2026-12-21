using System;

namespace Source1.Mcv;

/// <summary>
/// Dyes the clothes of MCV's horde zombies. Their body materials keep a mask of the cloth in the texture's alpha
/// ($blendtintbybasealpha), and the tint goes only where that mask is, so skin and blood keep their colours.
/// </summary>
static class ZombieClothes
{
	/// <summary>Colours that peasants' and soldiers' clothes come in: faded khaki, olive, blues, browns, greys and white.</summary>
	static readonly Color32[] Dyes =
	[
		new( 196, 178, 130 ), new( 150, 140, 96 ), new( 118, 128, 80 ), new( 82, 104, 72 ), new( 64, 78, 120 ), new( 112, 142, 172 ),
		new( 146, 104, 72 ), new( 172, 96, 64 ), new( 150, 150, 146 ), new( 96, 96, 100 ), new( 236, 232, 220 ), new( 186, 160, 120 )
	];

	static readonly Dictionary<(Material Original, Color32 Tint), Material> Dyed = new();
	static readonly Dictionary<string, bool> Tintable = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>One of the dyes, a little lighter or darker each time.</summary>
	internal static Color Random()
	{
		var dye = Game.Random.FromArray( Dyes ).ToColor();
		var shade = Game.Random.Float( 0.85f, 1.1f );
		return new Color( Math.Min( dye.r * shade, 1 ), Math.Min( dye.g * shade, 1 ), Math.Min( dye.b * shade, 1 ) );
	}

	/// <summary>Puts the colour on every material of the body that marks its cloth; white puts the game's own materials back.</summary>
	internal static void Dye( SkinnedModelRenderer renderer, Color color, string mountName )
	{
		if ( !renderer.IsValid() || renderer.Model is not { IsError: false } || Sandbox.Mounting.Directory.Get( mountName ) is not SourceGameMount mount ) return;
		var prefix = $"source1/{mountName}/";
		var tint = (Color32)color;
		var white = tint.r == 255 && tint.g == 255 && tint.b == 255;
		var materials = renderer.Materials;
		for ( var i = 0; i < materials.Count; i++ )
		{
			var original = materials.GetOriginal( i );
			if ( !original.IsValid() || !original.Name.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) || !IsTintable( mount, original.Name[prefix.Length..] ) ) continue;
			if ( white )
			{
				materials.SetOverride( i, null );
				continue;
			}
			if ( !Dyed.TryGetValue( (original, tint), out var dyed ) || !dyed.IsValid() )
			{
				dyed = original.CreateCopy();
				// The shader reads the tint as linear light, as it does the material's own $color2.
				dyed.Set( "g_vSourceColorTint", tint.ToColor( srgb: true ) );
				Dyed[(original, tint)] = dyed;
			}
			materials.SetOverride( i, dyed );
		}
	}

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
