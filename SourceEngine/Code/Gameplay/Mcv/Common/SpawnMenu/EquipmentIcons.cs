using System;

namespace Source1.Mcv;

/// <summary>The game's pictures of weapons, which are SVGs, from its menus and kill notices.</summary>
internal sealed class EquipmentIcons( MilitaryConflictVietnam mount )
{
	const string Folder = "materials/panorama/images/icons/equipment";

	readonly Dictionary<string, Texture> _loadedIcons = [];

	internal static EquipmentIcons Current => MilitaryConflictVietnam.Mounted?.EquipmentIcons;

	/// <summary>Whether a texture is one of these pictures.</summary>
	internal static bool IsIcon( string path ) => path?.Contains( Folder, StringComparison.OrdinalIgnoreCase ) == true
		&& path.StartsWith( "mount://mcv/", StringComparison.OrdinalIgnoreCase );
	/// <summary>Whether a texture is one of these pictures, and not mirrored to point left.</summary>
	internal static bool IsUnmirroredIcon( string path ) => IsIcon( path ) && !path.Contains( ".svg.left." );

	/// <summary>The game's files have these two in reverse, as the letters on them show.</summary>
	static bool IsDrawnFacingLeft( string name ) => name.ToLowerInvariant() is "weapon_mk3a2" or "weapon_stielhand_explosive";

	/// <summary>A picture that points right, or null if the game has none.</summary>
	/// <param name="name">The name of a weapon's script, such as weapon_ak47, or of something else that has a picture.</param>
	internal Texture Find( string name ) => Find( name, IsDrawnFacingLeft( name ) );

	internal Texture Find( string name, bool mirrored )
	{
		var file = $"{Folder}/{name.ToLowerInvariant()}.svg";
		var path = $"mount://{mount.Ident}/{file}{(mirrored ? ".left" : "")}.vtex";
		if ( _loadedIcons.TryGetValue( path, out var icon ) && icon.IsValid() ) return icon;
		if ( mount.GetContentPath( file ) is null ) return null;
		return _loadedIcons[path] = VectorIconLoader.Rasterize( mount, file, path, square: false, mirrored );
	}
}
