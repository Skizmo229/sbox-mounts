using System;

namespace Source1.Mcv;

/// <summary>The game's pictures of weapons, from its menus and kill notices.</summary>
internal sealed class Pictures( MilitaryConflictVietnam mount )
{
	/// <summary>The folder of the pictures in the game's content.</summary>
	const string Icons = "materials/panorama/images/icons/equipment";
	/// <summary>Whether a texture is one of the game's pictures, by the texture's path.</summary>
	internal static bool IsIcon( string path ) => path?.Contains( Icons, StringComparison.OrdinalIgnoreCase ) == true
		&& path.StartsWith( "mount://mcv/", StringComparison.OrdinalIgnoreCase );
	/// <summary>Whether a texture is one of the game's pictures the way the game draws it, and not mirrored to point left.</summary>
	internal static bool IsPicture( string path ) => IsIcon( path ) && !path.Contains( ".svg.left." );

	/// <summary>The pictures that were loaded, by the textures' paths.</summary>
	readonly Dictionary<string, Texture> _icons = [];

	/// <summary>The pictures of the mounted game, or null when it isn't mounted.</summary>
	internal static Pictures Current =>
		Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true } mount ? mount.Pictures : null;

	/// <summary>
	/// Whether a picture has to be mirrored even to point right. These two are drawn in reverse, as the letters on them show.
	/// </summary>
	static bool IsBackwards( string name ) => name.ToLowerInvariant() is "weapon_mk3a2" or "weapon_stielhand_explosive";

	/// <summary>The picture of a weapon, or of something else that has one, pointing right. Null if the game has none.</summary>
	/// <param name="name">The name of the weapon's script, such as weapon_ak47.</param>
	internal Texture Of( string name ) => Of( name, IsBackwards( name ) );

	/// <summary>The same picture as the game draws it, or mirrored.</summary>
	internal Texture Of( string name, bool mirrored )
	{
		var file = $"{Icons}/{name.ToLowerInvariant()}.svg";
		var path = $"mount://{mount.Ident}/{file}{(mirrored ? ".left" : "")}.vtex";
		if ( _icons.TryGetValue( path, out var icon ) && icon.IsValid() ) return icon;
		if ( mount.GetContentPath( file ) is null ) return null;
		return _icons[path] = VectorIconLoader.Draw( mount, file, path, square: false, mirrored );
	}
}
