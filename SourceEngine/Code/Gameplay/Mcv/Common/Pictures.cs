using System;

namespace Source1.Mcv;

/// <summary>The pictures of weapons that the game has for its own menus and kill notices.</summary>
internal sealed class Pictures( MilitaryConflictVietnam mount )
{
	const string Icons = "materials/panorama/images/icons/equipment";
	/// <summary>Whether a texture is one of the game's pictures, by its path.</summary>
	internal static bool IsIcon( string path ) => path?.Contains( Icons, StringComparison.OrdinalIgnoreCase ) == true && path.StartsWith( "mount://mcv/", StringComparison.OrdinalIgnoreCase );
	/// <summary>Whether it's one of them the way the game draws it, and not turned to point left.</summary>
	internal static bool IsPicture( string path ) => IsIcon( path ) && !path.Contains( ".svg.left." );

	readonly Dictionary<string, Texture> _icons = [];

	/// <summary>Null when the game isn't there.</summary>
	internal static Pictures Current => Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true } mount ? mount.Pictures : null;

	/// <summary>Letters on these two are drawn in reverse, so they are only right the other way round.</summary>
	static bool IsBackwards( string name ) => name.ToLowerInvariant() is "weapon_mk3a2" or "weapon_stielhand_explosive";

	/// <summary>The picture for a weapon, or something else that has one, by its name: pointing right, or null.</summary>
	internal Texture Of( string name ) => Of( name, IsBackwards( name ) );

	internal Texture Of( string name, bool mirrored )
	{
		var file = $"{Icons}/{name.ToLowerInvariant()}.svg";
		var path = $"mount://{mount.Ident}/{file}{(mirrored ? ".left" : "")}.vtex";
		if ( _icons.TryGetValue( path, out var icon ) && icon.IsValid() ) return icon;
		return mount.GetContentPath( file ) is null ? null : _icons[path] = VectorIconLoader.Draw( mount, file, path, square: false, mirrored );
	}
}
