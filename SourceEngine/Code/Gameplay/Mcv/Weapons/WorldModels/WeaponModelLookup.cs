using System;

namespace Source1.Mcv;

/// <summary>Finds out which weapon a spawned model shows, from the model, its bodygroups and its skin.</summary>
static class WeaponModelLookup
{
	/// <summary>The bodygroup of the smoke grenades' models that has a mesh for each skin.</summary>
	const string SkinPart = "body";

	/// <summary>The prefab of the weapon that a model shows with its bodygroups and skin, or null.</summary>
	internal static string FindPrefab( ModelRenderer look ) => FindWeapon( look ) is { } weapon ? GetPrefabPath( weapon ) : null;

	static string GetPrefabPath( WeaponScriptData weapon ) =>
		$"mount://{McvMount.Ident}/entities/weapons/{weapon.ClassName["weapon_".Length..]}.prefab";

	/// <summary>Several weapons can share one model, each with other bodygroups or another skin.</summary>
	internal static WeaponScriptData FindWeapon( ModelRenderer look )
	{
		const string extension = ".vmdl";
		if ( look.Model?.ResourcePath is not { } name || !name.EndsWith( extension, StringComparison.OrdinalIgnoreCase ) ) return null;
		if ( Sandbox.Mounting.Directory.Get( MountContent.Of( name ) ) is not MilitaryConflictVietnam mount ) return null;

		// A view model is mounted as a prop under a path that isn't the model's own.
		var viewModel = (mount.GetByPath( name ) as ViewModelPropLoader)?.ViewModelPath;
		var model = viewModel ?? name[$"mount://{mount.Ident}/".Length..^extension.Length];
		var weapons = (mount.GetWeaponData( model ) ?? []).OfType<WeaponScriptData>()
			.Where( weapon => model.Equals( viewModel is null ? weapon.WorldModel : weapon.ViewModel, StringComparison.OrdinalIgnoreCase )
				&& mount.GetByPath( GetPrefabPath( weapon ) ) is not null );
		// If nothing on the model tells two weapons apart, a rifle comes before the launcher under it, and a plain weapon, which has the
		// shorter name, before its variants.
		return weapons.OrderBy( weapon => CountDifferences( look, weapon ) )
			.ThenBy( weapon => weapon.WeaponType?.ToLowerInvariant() is "grenadelauncher" or "riflegrenade" )
			.ThenBy( weapon => weapon.ClassName.Length )
			.ThenBy( weapon => weapon.ClassName, StringComparer.Ordinal )
			.FirstOrDefault();
	}

	/// <summary>0 for a perfect match. A scope or a grenade says more about which weapon it is than a magazine or a bipod.</summary>
	static int CountDifferences( ModelRenderer look, WeaponScriptData weapon )
	{
		var parts = look.Model.Parts.All.Where( part => look.GetBodyGroup( part.Index ) != weapon.Parts.GetValueOrDefault( part.Name ) );
		return parts.Sum( part => part.Name switch
		{
			SkinPart => 0,
			"magazine" => 1,
			"bipod" => 2,
			_ => 4
		} ) + (GetSkin( look ) == weapon.Skin ? 0 : 4);
	}

	static int GetSkin( ModelRenderer look )
	{
		if ( ModelSkins.TryParse( look.MaterialGroup, out var skin ) ) return skin;
		return look.Model.Parts.Get( SkinPart ) is { } part ? look.GetBodyGroup( part.Index ) : 0;
	}
}
