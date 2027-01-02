using System;

namespace Source1.Mcv;

/// <summary>How the spawn menu and the weapon bar show weapons.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// Weapons whose thumbnail is the game's own icon on a card. The fists have no model to show, and the morphine's syrette (w_morph,
	/// under 4 inches long) would be a speck.
	/// </summary>
	static readonly string[] IconPicturedWeapons = ["fists", "morphine"];

	static ThumbnailView GetWeaponThumbnail( Blueprint blueprint )
	{
		var view = GetThumbnailByType( blueprint );
		return blueprint.Data.AddOn?.PictureTilt is { } tilt ? view with { Roll = tilt } : view;
	}

	static ThumbnailView GetThumbnailByType( Blueprint blueprint )
	{
		if ( blueprint.IsPair ) return ThumbnailView.GunPair;
		return blueprint.Type switch
		{
			"pistol" or "revolver" or "flaregun" => ThumbnailView.Pistol,
			"grenade" or "smokegrenade" or "incendiary" or "c4" or "mine" or "fists" => ThumbnailView.Item,
			// From the front
			"equipment" when blueprint.Name.StartsWith( "gasmask", StringComparison.Ordinal ) =>
				ThumbnailView.Item with { Pitch = 4, Yaw = 195 },
			"equipment" when blueprint.Name.StartsWith( "medicbox", StringComparison.Ordinal ) => ThumbnailView.MedicalKit,
			"equipment" => ThumbnailView.Item,
			_ => ThumbnailView.Gun
		};
	}

	/// <summary>Replaces the thumbnail with the game's own icon on a card, if there is one.</summary>
	IEnumerable<EntityDefinition> WithIconCard( Blueprint blueprint, IEnumerable<EntityDefinition> parts ) =>
		HasIconCard( blueprint.Name ) ? WithPreview( parts, IconCardPath( blueprint.Name ) ) : parts;

	/// <summary>Whether a weapon's thumbnail is an icon, and the game has that icon.</summary>
	bool HasIconCard( string name ) => IconPicturedWeapons.Contains( name ) && GetContentPath( WeaponIconPath( name ) ) is not null;

	static string WeaponIconPath( string name ) => $"materials/panorama/images/icons/equipment/weapon_{name}.svg";

	/// <summary>Path of the model of the card with a weapon's icon.</summary>
	static string IconCardPath( string name ) => $"models/weapons/{name}_icon";

	/// <summary>
	/// Mounts the model for a weapon's thumbnail, and the card with its icon if it has one. Returns the path of the icon for the weapon
	/// bar, or null for the default.
	/// </summary>
	private protected override string MountScriptIcon( MountContext context, string script, VmtNode root )
	{
		var file = System.IO.Path.GetFileNameWithoutExtension( script ).ToLowerInvariant();
		var name = file.StartsWith( "weapon_", StringComparison.Ordinal ) ? file["weapon_".Length..] : null;
		if ( name is null ) return null;
		var picture = new WeaponPictureLoader( name ) { Flags = ResourceFlags.DeveloperOnly };
		context.Add( ResourceType.Model, WeaponPictureLoader.PathOf( name ), picture );
		if ( !HasIconCard( name ) ) return null;
		var card = new IconCardLoader( WeaponIconPath( name ) ) { Flags = ResourceFlags.DeveloperOnly };
		context.Add( ResourceType.Model, IconCardPath( name ), card );
		// Fists always have their icon in the weapon bar. That of morphine can be turned off in the weapon's options.
		if ( name != "fists" ) return null;
		var path = $"{script}.icon.vtex";
		context.Add( ResourceType.Texture, path, new VectorIconLoader( WeaponIconPath( name ) ) );
		return $"mount://{Ident}/{path}";
	}

	/// <summary>The grenade on the muzzle in the thumbnail of a rifle grenade. Null for any other weapon.</summary>
	internal string MuzzleGrenadeModel( string name ) =>
		name.EndsWith( "_riflegrenade", StringComparison.Ordinal ) ? RifleGrenadeModel( name ) : null;

	/// <summary>The icon of the strike that binoculars call. Null for anything else, and for binoculars with more than one kind.</summary>
	internal string StrikeIconPath( string name ) =>
		name is "binoculars_artillery" or "binoculars_barrage" or "binoculars_napalm" or "binoculars_phosphorus"
			&& GetContentPath( WeaponIconPath( name ) ) is not null ? WeaponIconPath( name ) : null;
}
