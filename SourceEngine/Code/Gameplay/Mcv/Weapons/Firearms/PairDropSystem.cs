namespace Source1.Mcv;

/// <summary>
/// Makes a tap of the drop key drop one gun of a pair, and holding it drop both. The Sandbox game drops on the press, so that press is
/// taken away from it. Only for pairs whose guns the game also has by themselves.
/// </summary>
public sealed class PairDropSystem : GameObjectSystem<PairDropSystem>
{
	internal const string DropAction = "drop";
	/// <summary>Seconds that the key is held to drop both guns.</summary>
	const float HoldTime = 0.35f;

	/// <summary>The pair that was in hand when the key was pressed, until it's clear what to drop.</summary>
	Firearm _pair;
	RealTimeSince _sincePress;

	// Runs before the player's own controls, which run as the components update.
	public PairDropSystem( Scene scene ) : base( scene ) => Listen( Stage.StartUpdate, 0, Update, nameof( PairDropSystem ) );

	void Update()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		if ( _pair is not null )
		{
			var pair = _pair;
			if ( !pair.IsValid() || !pair.IsActive ) _pair = null;
			else if ( !Input.Down( DropAction ) )
			{
				_pair = null;
				pair.DropOneOfPair();
			}
			else if ( _sincePress >= HoldTime )
			{
				_pair = null;
				pair.Inventory.Drop( pair );
			}
			return;
		}

		if ( !Input.Pressed( DropAction ) ) return;
		var player = Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy );
		if ( !player.IsValid() || !player.UseInputControls ) return;
		if ( player.GetComponentInChildren<BaseInventoryComponent>( true )?.ActiveItem is not Firearm { IsPair: true } held ) return;
		if ( GunPairs.FindSinglePrefab( held.GameObject.PrefabInstanceSource ) is null ) return;
		_pair = held;
		_sincePress = 0;
		Input.Clear( DropAction );
	}
}
