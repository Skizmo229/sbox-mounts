namespace Source1.Mcv;

/// <summary>
/// Shows the game's own reloads on guns in players' hands, for everyone who sees that player. The Sandbox game's body has one reload for
/// all guns, in which nothing on the gun moves. Here magazines come out, rounds go in one by one, and both hands follow. Soldiers don't
/// need it: their guns hang on the bones of the game's animations.
/// </summary>
public sealed class ThirdPersonReloadSystem : GameObjectSystem<ThirdPersonReloadSystem>
{
	readonly Dictionary<WeaponWorldModel, ThirdPersonReload> _active = [];

	public ThirdPersonReloadSystem( Scene scene ) : base( scene )
	{
		// Hands need their targets before the engine poses the bodies. A gun that no hand holds follows the posed body.
		Listen( Stage.StartUpdate, 0, Update, nameof( ThirdPersonReloadSystem ) );
		Listen( Stage.FinishUpdate, 40, UpdateGunTransforms, $"{nameof( ThirdPersonReloadSystem )} guns" );
	}

	void Update()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var model in Scene.GetAll<WeaponWorldModel>() )
			if ( !_active.ContainsKey( model ) && ThirdPersonReload.TryStart( model ) is { } reload ) _active[model] = reload;
		foreach ( var (model, reload) in _active.ToArray() )
			if ( !reload.Update() ) _active.Remove( model );
	}

	void UpdateGunTransforms()
	{
		foreach ( var reload in _active.Values ) reload.UpdateGunTransform();
	}
}
