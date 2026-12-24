namespace Source1.Mcv;

/// <summary>
/// Has the drop key drop one gun of a pair when it's tapped, and both when it's held. The game itself drops at the press, so this takes
/// that press away from it. Only for pairs whose guns the game also has by themselves.
/// </summary>
public sealed class PairDrops : GameObjectSystem<PairDrops>
{
	internal const string Action = "drop";
	/// <summary>Seconds that the drop key is held to drop both guns.</summary>
	const float HoldFor = 0.35f;

	/// <summary>The pair in hand when the drop key was pressed, until it's decided what to drop.</summary>
	Firearm _pair;
	RealTimeSince _pressed;

	// This runs before the player's own controls, which run as the components update.
	public PairDrops( Scene scene ) : base( scene ) => Listen( Stage.StartUpdate, 0, Look, nameof( PairDrops ) );

	void Look()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		if ( _pair is not null )
		{
			var pair = _pair;
			if ( !pair.IsValid() || !pair.IsActive ) _pair = null;
			else if ( !Input.Down( Action ) )
			{
				_pair = null;
				pair.DropOne();
			}
			else if ( _pressed >= HoldFor )
			{
				_pair = null;
				pair.Inventory.Drop( pair );
			}
			return;
		}

		if ( !Input.Pressed( Action ) ) return;
		var player = Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy );
		if ( !player.IsValid() || !player.UseInputControls ) return;
		if ( player.GetComponentInChildren<BaseInventoryComponent>( true )?.ActiveItem is not Firearm { IsPair: true } held ) return;
		if ( Firearm.SingleOf( held.GameObject.PrefabInstanceSource ) is null ) return;
		_pair = held;
		_pressed = 0;
		Input.Clear( Action );
	}
}
