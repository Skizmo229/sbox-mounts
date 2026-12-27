namespace Source1.Mcv;

/// <summary>The setting for whose arms hold the weapons in first person. Poses the player's own arms every frame.</summary>
public sealed class OwnArmsSystem : GameObjectSystem<OwnArmsSystem>
{
	[Title( "Your Own Arms" ), Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_own_arms", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "Military Conflict: Vietnam weapons show the hands and arms of your own player model in first person. "
			+ "Off shows a soldier's, as someone in one of the game's uniforms always has." )]
	public static bool UseOwnArms { get; set; } = true;

	// After the engine has posed the weapons, and before the lens of the camera stretches them.
	public OwnArmsSystem( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 60, PoseOwnArms, nameof( OwnArmsSystem ) );

	void PoseOwnArms()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var view in Scene.GetAll<WeaponViewModel>() ) view.PoseOwnArms();
	}
}
