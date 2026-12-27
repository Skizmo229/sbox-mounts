namespace Source1.Mcv;

/// <summary>
/// How the spawn menu takes its picture of an item. The engine uses one camera for everything, which shows long guns small and half from
/// the front, and is too dark for this game's guns and tanks. Angles are in degrees.
/// </summary>
/// <param name="Pitch">How far the camera looks down.</param>
/// <param name="Yaw">Which way the camera looks. 180 shows an item from the front, 270 its left side.</param>
/// <param name="Roll">Tilt of the camera. Less than 0 lifts the front of an item that points left.</param>
/// <param name="Zoom">1 fits the item's bounds into the picture. More makes it larger.</param>
/// <param name="LightBrightness">The light beside the camera, on top of the engine's own lights.</param>
internal readonly record struct ThumbnailView( float Pitch, float Yaw, float Roll, float Zoom, float LightBrightness )
{
	internal const float CharacterZoom = 1.15f;
	internal const float VehicleZoom = 1.18f;

	/// <summary>Points to the upper left, like the guns of the Sandbox game.</summary>
	internal static readonly ThumbnailView Gun = new( 10, 252, -35, 1.2f, 3 );
	/// <summary>Pistols are nearly as high as they are long.</summary>
	internal static readonly ThumbnailView Pistol = Gun with { Roll = -20, Zoom = 1.15f };
	/// <summary>Two guns side by side.</summary>
	internal static readonly ThumbnailView GunPair = Gun with { Roll = -20, Zoom = 1.15f };
	/// <summary>Anything that stands or lies, such as grenades and crates.</summary>
	internal static readonly ThumbnailView Item = new( 16, 222, 0, 1.17f, 1.5f );
	/// <summary>The models of medical kits point the other way than other items.</summary>
	internal static readonly ThumbnailView MedicalKit = Item with { Yaw = Item.Yaw - 180 };
	/// <summary>People, zombies and animals.</summary>
	internal static readonly ThumbnailView Character = new( 8, 212, 0, CharacterZoom, 0.7f );
	/// <summary>Everything to drive, tow or man.</summary>
	internal static readonly ThumbnailView Vehicle = new( 14, 222, 0, VehicleZoom, 0.9f );

	internal void AddTo( GameObject prefab )
	{
		var icon = new GameObject( prefab, true, "icon" ) { LocalRotation = Rotation.From( Pitch, Yaw, Roll ) };
		var camera = icon.AddComponent<ThumbnailCamera>();
		// Far away with a narrow view, like the camera of the Sandbox game's own weapons.
		camera.FieldOfView = 12;
		camera.FitToBounds = true;
		camera.Padding = 0.05f;
		camera.Zoom = Zoom;
		icon.AddComponent<ThumbnailLight>().AddLamp( LightBrightness );
	}
}
