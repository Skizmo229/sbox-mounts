using System;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// How flags get into a scene: by the entities of a map, or from the spawn menu.
public sealed partial class CaptureFlag
{
	/// <summary>
	/// Lets one of a map's own flags be captured. This component goes on an object of its own beside the map's flag, because every machine
	/// shows or hides that by its own setting, but the state of the capture has to reach all of them.
	/// </summary>
	/// <param name="point">The map's entity for the flag.</param>
	/// <param name="zone">The map's entity for the area that the flag is taken from.</param>
	/// <param name="area">The box of that area, relative to the flag.</param>
	internal static void AddToMap( GameObject world, GameObject mapFlagObject, string mount, MapEntity point, MapEntity zone, BBox area )
	{
		var letter = ((char)('A' + Math.Clamp( point.Integer( "point_default_letter" ), 0, 25 ))).ToString();
		var obj = new GameObject( world, false, $"Control point {letter}" )
		{
			LocalPosition = point.Vector( "origin" ),
			NetworkMode = NetworkMode.Object
		};
		var flag = obj.AddComponent<CaptureFlag>();
		(flag.IsMapFlag, flag.CaptureArea, flag.MountName, flag.MapFlagObject, flag.Letter) = (true, area, mount, mapFlagObject, letter);
		flag.UsSkin = point.Integer( "point_captured_us_skin", flag.UsSkin );
		flag.VcSkin = point.Integer( "point_captured_vc_skin", flag.VcSkin );
		flag.NeutralSkin = point.Integer( "point_neutral_skin", flag.NeutralSkin );
		// 2 is no one.
		flag.StartingOwner = point.Integer( "point_default_owner", 2 ) switch { 0 => FlagSide.US, 1 => FlagSide.VC, _ => FlagSide.Neutral };
		flag.CaptureTime = zone.Number( "point_time_for_capture", flag.CaptureTime );
		flag.NeutralizeTime = zone.Number( "point_time_for_neutralize", flag.NeutralizeTime );
		flag.PeopleNeeded = Math.Max( zone.Integer( "point_players_needed", 1 ), 1 );
		// Only for the display. The box decides who is beside the flag.
		flag.Radius = new[] { area.Mins, area.Maxs }.Max( corner => corner.WithZ( 0 ).Length );
		obj.Enabled = true;
	}

	/// <summary>For the spawn menu. The game's models have the flag of the US as skin 0, the Viet Cong's as 1 and no one's as 2.</summary>
	internal static EntityDefinition CreateDefinition( string mount, string name, string title, string model ) =>
		new( mount, EntityKind.Building, name, title, model, null )
		{
			Description = "Stand by it to capture it for your side",
			Build = p =>
			{
				PlaceablePrefab.AddBody( p, p.Root );
				var flag = p.Root.AddComponent<CaptureFlag>();
				flag.MountName = mount;
				flag.Renderer = p.Renderer;
				ThumbnailView.Item.AddTo( p.Root );
			}
		};
}
