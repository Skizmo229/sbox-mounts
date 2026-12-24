using System;

namespace Source1.Mcv;

/// <summary>
/// A soldier as the spawn menu shows them. The real soldiers dress themselves once they have spawned, which is too late for
/// a picture. So this is one of the ways that a soldier can turn out: a face, a uniform, a hat, a weapon, and the
/// equipment, whose gear they have on their back.
/// </summary>
/// <param name="Role">The soldier's class, or null for an army that has one soldier for all classes.</param>
/// <param name="Face">The model of the soldier.</param>
/// <param name="Weapon">The weapon in the soldier's hands, by its script's name without "weapon_", as is the equipment.</param>
internal sealed record SoldierPicture( Army Army, string Role, string Face, string Uniform, string Hat,
	string Weapon, string Equipment = null )
{
	/// <summary>What the soldier in each picture has, by the name of their prefab.</summary>
	static readonly Dictionary<string, (string Uniform, string Hat, string Weapon, string Equipment)> Outfits = new()
	{
		["us_assault"] = ("jungle_us", "hat_helmetus", "m16a1", null),
		["us_medic"] = ("jungle_us", "hat_helmetus_peace", "m3a1", "medicbox_us"),
		["us_gunner"] = ("tiger_us", "hat_Bandana1", "m60", "ammobox_us"),
		["us_sniper"] = ("beogam_us", "hat_Boonie", "m40", null),
		["us_engineer"] = ("jungle_us", "hat_helmetus_war", "m870", "m9a1"),
		["us_radioman"] = ("greenhigh_us", "hat_patrol", "car15", "binoculars_us"),
		["vc_assault"] = ("green_vc", "hat_nva1", "ak47", null),
		["vc_medic"] = ("color_vc", "hat_commie", "sks", "medicbox_vc"),
		["vc_gunner"] = ("jungle_vc", "hat_Bandana1", "rpd", "ammobox_vc"),
		["vc_sniper"] = ("tiger_vc", "hat_vc2", "m91", null),
		["vc_engineer"] = ("jungle_vc", "hat_brp", "k50m", "rpg7"),
		["vc_radioman"] = ("green_vc", "hat_nva5", "type56", "binoculars_vc"),
		["ww2_us"] = (null, null, "m1g", null),
		["ww2_ger"] = (null, null, "mp40", null),
		["ww2_sov"] = (null, null, "ppsh41d", null)
	};

	/// <summary>The name of the soldier's prefab, from the army and the class.</summary>
	internal static string NameOf( Army army, string role ) =>
		role is null ? army.Id.ToLowerInvariant() : $"{army.Id.ToLowerInvariant()}_{role}";

	/// <summary>
	/// The path of the model that the picture is taken of. The mount makes it, as <see cref="SourceModelBuilder.BuildSoldier"/> says.
	/// </summary>
	internal static string ModelOf( Army army, string role ) => $"models/player/{NameOf( army, role )}_equipped";

	/// <summary>
	/// The soldiers of all pictures: one for each class in the Vietnam War, and one for each army in the Second World War.
	/// </summary>
	internal static IEnumerable<SoldierPicture> All => Army.All.SelectMany( army =>
		army.IsOlder ? [Of( army, null )] : Loadouts.Roles.Select( role => Of( army, role ) ) );

	static SoldierPicture Of( Army army, string role )
	{
		var (uniform, hat, weapon, equipment) = Outfits[NameOf( army, role )];
		// Each class gets another of the army's faces.
		var face = army.Faces[Math.Max( Array.IndexOf( Loadouts.Roles, role ), 0 ) % army.Faces.Length];
		return new( army, role, face, uniform, hat, weapon, equipment );
	}
}

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// Registers the models of the soldiers in the spawn menu's pictures. This has to come before the entities that show them.
	/// </summary>
	void MountSoldierPictures( Sandbox.Mounting.MountContext context )
	{
		foreach ( var picture in SoldierPicture.All.Where( picture => GetContentPath( picture.Face ) is not null ) )
			context.Add( Sandbox.Mounting.ResourceType.Model, SoldierPicture.ModelOf( picture.Army, picture.Role ),
				new SoldierPictureLoader( picture ) { Flags = Sandbox.Mounting.ResourceFlags.DeveloperOnly } );
	}
}
