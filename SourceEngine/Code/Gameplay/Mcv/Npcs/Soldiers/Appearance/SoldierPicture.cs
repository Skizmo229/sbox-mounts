using System;

namespace Source1.Mcv;

/// <summary>
/// What a soldier wears and holds in their spawn menu picture. Real soldiers pick that at random after they have spawned, which is too
/// late for a picture.
/// </summary>
/// <param name="Role">The class, or null for an army that has one soldier for all classes.</param>
/// <param name="Face">Path of the soldier's model.</param>
/// <param name="Weapon">Script name without "weapon_".</param>
/// <param name="Equipment">Script name without "weapon_". Only the gear for it shows, on the soldier's back.</param>
internal sealed record SoldierPicture( Army Army, string Role, string Face, string Uniform, string Hat,
	string Weapon, string Equipment = null )
{
	readonly record struct Contents( string Uniform, string Hat, string Weapon, string Equipment = null );

	/// <summary>By the name of the soldier's prefab.</summary>
	static readonly Dictionary<string, Contents> AllContents = new()
	{
		//                       uniform          hat                     weapon     equipment
		["us_assault"]    = new( "jungle_us",     "hat_helmetus",         "m16a1" ),
		["us_medic"]      = new( "jungle_us",     "hat_helmetus_peace",   "m3a1",    "medicbox_us" ),
		["us_gunner"]     = new( "tiger_us",      "hat_Bandana1",         "m60",     "ammobox_us" ),
		["us_sniper"]     = new( "beogam_us",     "hat_Boonie",           "m40" ),
		["us_engineer"]   = new( "jungle_us",     "hat_helmetus_war",     "m870",    "m9a1" ),
		["us_radioman"]   = new( "greenhigh_us",  "hat_patrol",           "car15",   "binoculars_us" ),
		["vc_assault"]    = new( "green_vc",      "hat_nva1",             "ak47" ),
		["vc_medic"]      = new( "color_vc",      "hat_commie",           "sks",     "medicbox_vc" ),
		["vc_gunner"]     = new( "jungle_vc",     "hat_Bandana1",         "rpd",     "ammobox_vc" ),
		["vc_sniper"]     = new( "tiger_vc",      "hat_vc2",              "m91" ),
		["vc_engineer"]   = new( "jungle_vc",     "hat_brp",              "k50m",    "rpg7" ),
		["vc_radioman"]   = new( "green_vc",      "hat_nva5",             "type56",  "binoculars_vc" ),
		["ww2_us"]        = new( null,            null,                   "m1g" ),
		["ww2_ger"]       = new( null,            null,                   "mp40" ),
		["ww2_sov"]       = new( null,            null,                   "ppsh41d" )
	};

	internal static string GetPrefabName( Army army, string role ) =>
		role is null ? army.Id.ToLowerInvariant() : $"{army.Id.ToLowerInvariant()}_{role}";

	/// <summary>Path of the model that <see cref="SourceModelBuilder.BuildSoldierPicture"/> makes for the picture.</summary>
	internal static string GetModelPath( Army army, string role ) => $"models/player/{GetPrefabName( army, role )}_equipped";

	/// <summary>One per class for the armies of the Vietnam War, and one per army for those of the Second World War.</summary>
	internal static IEnumerable<SoldierPicture> All => Army.All.SelectMany( army =>
		army.IsWw2 ? [Create( army, null )] : Loadouts.Roles.Select( role => Create( army, role ) ) );

	static SoldierPicture Create( Army army, string role )
	{
		var (uniform, hat, weapon, equipment) = AllContents[GetPrefabName( army, role )];
		var face = army.Faces[Math.Max( Array.IndexOf( Loadouts.Roles, role ), 0 ) % army.Faces.Length];
		return new( army, role, face, uniform, hat, weapon, equipment );
	}
}

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>Has to run before the entities that show these models are added.</summary>
	void AddSoldierPictures( Sandbox.Mounting.MountContext context )
	{
		foreach ( var picture in SoldierPicture.All.Where( picture => GetContentPath( picture.Face ) is not null ) )
			context.Add( Sandbox.Mounting.ResourceType.Model, SoldierPicture.GetModelPath( picture.Army, picture.Role ),
				new SoldierPictureLoader( picture ) { Flags = Sandbox.Mounting.ResourceFlags.DeveloperOnly } );
	}
}
