namespace Source1.Mcv;

/// <summary>The setting for whose arms hold the weapons in first person. It also has the player's own arms posed on each frame.</summary>
public sealed class ViewModelArms : GameObjectSystem<ViewModelArms>
{
	[Title( "Your Own Arms" ), Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_own_arms", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "Military Conflict: Vietnam weapons show the hands and arms of your own player model in first person, "
			+ "instead of a soldier's. Someone in one of the game's uniforms keeps the soldier's." )]
	public static bool UsesOwn { get; set; }

	// This runs after the engine has posed the weapons, and before the lens of the camera stretches them.
	public ViewModelArms( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 60, Pose, nameof( ViewModelArms ) );

	void Pose()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var view in Scene.GetAll<WeaponViewModel>() ) view.PoseOwnArms();
	}
}
