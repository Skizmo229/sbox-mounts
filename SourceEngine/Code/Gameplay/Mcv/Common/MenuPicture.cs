using System;

namespace Source1.Mcv;

/// <summary>
/// How the spawn menu takes its picture of an item. The engine's own way is one camera for everything, which shows long guns small and half
/// from the front, and is too dark for this game's guns and tanks.
/// </summary>
/// <param name="Pitch">How far the camera looks down, in degrees.</param>
/// <param name="Yaw">Which way the camera looks, in degrees. 180 shows an item from the front, and 270 shows its left side.</param>
/// <param name="Roll">How far the camera is tilted, in degrees. Less than 0 lifts the front of an item that points left.</param>
/// <param name="Zoom">How much larger the item is than when the box around it fills the picture.</param>
/// <param name="Light">How bright the light beside the camera is, on top of the engine's own lights.</param>
internal readonly record struct MenuPicture( float Pitch, float Yaw, float Roll, float Zoom, float Light )
{
	/// <summary>Guns, which point to the upper left like those of the Sandbox game.</summary>
	internal static readonly MenuPicture Gun = new( 10, 252, -35, 1.2f, 3 );
	/// <summary>Pistols, which are nearly as high as they are long.</summary>
	internal static readonly MenuPicture Pistol = Gun with { Roll = -20, Zoom = 1.15f };
	/// <summary>Two guns side by side.</summary>
	internal static readonly MenuPicture Pair = Gun with { Roll = -20, Zoom = 1.15f };
	/// <summary>Anything that stands or lies, such as grenades and crates.</summary>
	internal static readonly MenuPicture Thing = new( 16, 222, 0, 1.17f, 1.5f );
	/// <summary>Medical kits, whose models point the other way than those of other things.</summary>
	internal static readonly MenuPicture MedicalKit = Thing with { Yaw = Thing.Yaw - 180 };
	/// <summary>People, zombies and animals.</summary>
	internal static readonly MenuPicture Being = new( 8, 212, 0, BeingZoom, 0.7f );
	internal const float BeingZoom = 1.15f;
	/// <summary>Everything to drive, tow or man.</summary>
	internal static readonly MenuPicture Vehicle = new( 14, 222, 0, VehicleZoom, 0.9f );
	internal const float VehicleZoom = 1.18f;

	/// <summary>Sets the picture of a prefab.</summary>
	internal void Set( GameObject prefab )
	{
		var icon = new GameObject( prefab, true, "icon" ) { LocalRotation = Rotation.From( Pitch, Yaw, Roll ) };
		var camera = icon.AddComponent<ThumbnailCamera>();
		// A camera far away with a narrow view, like that of the Sandbox game's own weapons.
		camera.FieldOfView = 12;
		camera.FitToBounds = true;
		camera.Padding = 0.05f;
		camera.Zoom = Zoom;
		icon.AddComponent<PictureLight>().Set( Light );
	}
}

/// <summary>
/// The light beside the camera of a <see cref="MenuPicture"/>. The picture is taken of the prefab, where no code runs. An item that is
/// really there takes the light away before it is seen.
/// </summary>
[Hide]
public sealed class PictureLight : Component
{
	/// <summary>Adds the light. Its strength doesn't change with the distance, because the items are from 3 to 1000 inches long.</summary>
	internal void Set( float brightness )
	{
		// Out of the way of any item, up and to the right of the camera's line of sight
		const float Far = 3000;
		var toCamera = WorldRotation.Backward + WorldRotation.Up * 0.6f + WorldRotation.Right * 0.35f;
		var lamp = new GameObject( GameObject, true, "light" ) { WorldPosition = toCamera.Normal * Far };
		var light = lamp.AddComponent<PointLight>();
		light.LightColor = Color.White * brightness;
		light.Radius = Far * 2;
		light.Attenuation = 0;
		light.Shadows = false;
	}

	protected override void OnAwake()
	{
		if ( Scene.IsEditor ) return;
		foreach ( var lamp in GameObject.Children.ToArray() )
		{
			lamp.Enabled = false;
			lamp.Destroy();
		}
	}
}
