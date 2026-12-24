namespace Source1.Mcv;

/// <summary>Sets how the spawn menu takes its picture of a prefab.</summary>
static class MenuPicture
{
	/// <summary>
	/// Turns the picture's camera around the prefab. The menu looks at everything from the front left. A model that doesn't point ahead in
	/// its file, and only does in the game because its animations turn it, is seen from behind that way.
	/// </summary>
	/// <param name="yaw">Which way the model in the file points, in degrees from ahead.</param>
	internal static void Face( GameObject prefab, float yaw )
	{
		// Apart from the yaw, these are what the engine uses for a prefab without a camera.
		var icon = new GameObject( prefab, true, "icon" ) { LocalRotation = Rotation.From( 20, 225 + yaw, 0 ) };
		var camera = icon.AddComponent<ThumbnailCamera>();
		camera.FieldOfView = 25;
		camera.FitToBounds = true;
		camera.Padding = 0.1f;
	}
}
