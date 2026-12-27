using System;

namespace Source1;

/// <summary>Updates every <see cref="PropFade"/> of a scene for this player's view.</summary>
public sealed class PropFadeSystem : GameObjectSystem<PropFadeSystem>
{
	public PropFadeSystem( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 70, UpdateFades, nameof( PropFadeSystem ) );

	void UpdateFades()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying || Scene.Camera is not { IsValid: true } camera ) return;
		var eye = camera.WorldPosition;
		// A narrower view than usual, as through a scope, brings everything nearer
		var distanceScale = Math.Min(
			MathF.Tan( camera.FieldOfView.DegreeToRadian() / 2 ) / MathF.Tan( Preferences.FieldOfView.DegreeToRadian() / 2 ), 1 );
		foreach ( var fade in Scene.GetAll<PropFade>() ) fade.UpdateFade( eye, distanceScale );
	}
}
