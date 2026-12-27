namespace Source1.Mcv;

/// <summary>
/// The light beside the camera of a <see cref="ThumbnailView"/>. The picture is taken of the prefab, where no code runs. An item that is
/// really there removes the light before it is seen.
/// </summary>
[Hide]
public sealed class ThumbnailLight : Component
{
	/// <summary>Adds the light, without falloff because the items are from 3 to 1000 inches long.</summary>
	internal void AddLamp( float brightness )
	{
		// Out of the way of any item, up and to the right of the camera's line of sight.
		const float LampDistance = 3000;
		var lampDirection = WorldRotation.Backward + WorldRotation.Up * 0.6f + WorldRotation.Right * 0.35f;
		var lamp = new GameObject( GameObject, true, "light" ) { WorldPosition = lampDirection.Normal * LampDistance };
		var light = lamp.AddComponent<PointLight>();
		light.LightColor = Color.White * brightness;
		light.Radius = LampDistance * 2;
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
