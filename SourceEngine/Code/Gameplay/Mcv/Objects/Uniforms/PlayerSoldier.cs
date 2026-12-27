using System;

namespace Source1.Mcv;

/// <summary>
/// A player who is dressed as one of the game's soldiers, carries a soldier's loadout, or both. A player gets this component the first time
/// they do either. In a uniform, their own body stays but can't be seen. It goes on holding weapons, sitting in seats, being hit and
/// falling, and the soldier takes its pose (<see cref="BodyReplacement"/>). The host decides what they wear, and every machine draws it.
/// </summary>
[Title( "MCV Player Soldier" ), Category( "Military Conflict: Vietnam" ), Icon( "military_tech" )]
public sealed class PlayerSoldier : Component, IUniform, ITeamMember
{
	/// <summary>A ragdoll's copy of the soldier has the same name.</summary>
	const string BodyObjectName = "mcv soldier";
	/// <summary>After this many seconds out of view, the engine may have to get the soldier ready again before it can draw them.</summary>
	const float MaxUnseenTime = 20;

	/// <summary>The army of the uniform, by its <see cref="Mcv.Army.Id"/>, or null for the player's own clothes.</summary>
	[Sync( SyncFlags.FromHost )] public string ArmyId { get; private set; }
	/// <summary>The soldier's model.</summary>
	[Sync( SyncFlags.FromHost )] public string ModelPath { get; private set; }
	/// <summary>What the soldier wears: an <see cref="Outfit"/> in JSON.</summary>
	[Sync( SyncFlags.FromHost )] public string OutfitJson { get; private set; }
	/// <summary>The army of the loadout, or null for none. The player has it for as long as one of its weapons is left.</summary>
	[Sync( SyncFlags.FromHost )] public string LoadoutArmyId { get; private set; }

	/// <summary>Seen in place of the player's body once it can be drawn.</summary>
	public SkinnedModelRenderer Body { get; private set; }

	/// <summary>Of the uniform, or null.</summary>
	internal Army Army => ArmyId is null ? null : Army.Find( ArmyId );

	bool IUniform.IsWorn => Army is not null;
	Color IUniform.Dye => _dresser.UniformColor;
	/// <summary>The uniform counts before the loadout, because it is what others see.</summary>
	Teams.FlagSide? ITeamMember.Team => (Army ?? (LoadoutArmyId is null ? null : Army.Find( LoadoutArmyId )))?.Team;

	/// <summary>Of the loadout. Only the host has them.</summary>
	BaseInventoryItem[] _loadoutWeapons = [];
	readonly SoldierDresser _dresser = new();
	readonly SoldierReadiness _readiness = new();
	/// <summary>What <see cref="Body"/> was made with.</summary>
	string _bodyModelPath;
	/// <summary>Null while the player's own body is shown.</summary>
	BodyReplacement _replacement;
	/// <summary>Whether the engine is known to have the soldier ready to draw.</summary>
	bool _isDrawable;
	/// <summary>By this screen's camera.</summary>
	RealTimeSince _sinceInView;

	/// <summary>Null for a player without a uniform.</summary>
	internal static PlayerSoldier FindDressed( GameObject player ) =>
		player?.GetComponent<PlayerSoldier>() is { Army: not null } soldier ? soldier : null;

	/// <summary>Puts a uniform on a player. What the game doesn't allow in the look is replaced. Runs on the host.</summary>
	internal static void Dress( PlayerController player, Army army, SoldierLook look )
	{
		if ( Wardrobe.Create( army ) is not { } wardrobe ) return;
		var (modelPath, outfit) = wardrobe.MakeValid( look );
		SetAppearance( player, army.Id, modelPath, Json.Serialize( outfit ) );
	}

	/// <summary>Runs on the host.</summary>
	internal static void Undress( PlayerController player ) => SetAppearance( player, null, null, null );

	/// <summary>Sets what a player wears, and remembers it for when they come back from the dead. Runs on the host.</summary>
	internal static void SetAppearance( PlayerController player, string armyId, string modelPath, string outfitJson )
	{
		var soldier = Modify( player,
			soldier => (soldier.ArmyId, soldier.ModelPath, soldier.OutfitJson) = (armyId, modelPath, outfitJson) );
		PlayerSoldierSystem.Current?.SaveAppearance( player, soldier );
	}

	/// <summary>Runs on the host.</summary>
	/// <param name="weapons">What the player got.</param>
	internal static void SetLoadout( PlayerController player, Army army, BaseInventoryItem[] weapons ) =>
		Modify( player, soldier => (soldier.LoadoutArmyId, soldier._loadoutWeapons) = (army.Id, weapons) );

	/// <summary>Changes the component of a player, who gets one if they have none yet.</summary>
	static PlayerSoldier Modify( PlayerController player, Action<PlayerSoldier> change )
	{
		var soldier = player.GetComponent<PlayerSoldier>();
		var isNew = !soldier.IsValid();
		if ( isNew ) soldier = player.AddComponent<PlayerSoldier>();
		change( soldier );
		if ( isNew ) player.Network.Refresh( soldier );
		return soldier;
	}

	/// <summary>Ends the loadout once the player has none of its weapons left.</summary>
	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || LoadoutArmyId is null ) return;
		var inventory = GetComponent<BaseInventoryComponent>();
		foreach ( var weapon in _loadoutWeapons )
			if ( weapon.IsValid() && inventory.IsValid() && inventory.Items.Contains( weapon ) ) return;
		(LoadoutArmyId, _loadoutWeapons) = (null, []);
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var player = GetComponent<PlayerController>();
		if ( Army is not { } army || ModelPath is null || !player.IsValid() || !player.Renderer.IsValid() )
		{
			RemoveBody();
			return;
		}
		// When the player changes their own clothes in the menu, everything that hangs on their body is removed, the soldier too.
		if ( !Body.IsValid() || _bodyModelPath != ModelPath || Body.GameObject.Parent != player.Renderer.GameObject )
		{
			RemoveBody();
			_bodyModelPath = ModelPath;
			CreateBody( player.Renderer );
		}
		_dresser.Update( Body, army, OutfitJson, GasMask.WornBy( GameObject )?.WornModelPath, mergeBones: false );
	}

	protected override void OnDisabled() => RemoveBody();

	void CreateBody( SkinnedModelRenderer playerBody )
	{
		var go = new GameObject( playerBody.GameObject, false, BodyObjectName ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		// When the Sandbox game makes a ragdoll of the player, it copies the things with this tag to it.
		go.Tags.Add( "clothing" );
		Body = MountedBody.AddTo( go, ModelPath );
		go.Enabled = true;
		_isDrawable = false;
		_readiness.Reset();
	}

	void RemoveBody()
	{
		_replacement?.Restore();
		_replacement = null;
		if ( Body.IsValid() ) Body.GameObject.Destroy();
		Body = null;
		_dresser.Reset();
	}

	/// <summary>
	/// Moves the soldier along with the player's body. Shows the player's own body until all of the soldier can be drawn, and if it isn't
	/// built like a person's. Runs every frame.
	/// </summary>
	internal void UpdateBody()
	{
		// Once the soldier has been seen, they stay visible while a part of their clothes changes.
		if ( _replacement is null && !_dresser.IsReady || !Body.IsValid()
			|| GetComponent<PlayerController>() is not { Renderer: { IsValid: true } playerBody }
			|| SoldierRetargeter.Get( playerBody.Model, Body.Model ) is null || !IsReadyToDraw( playerBody ) )
		{
			_replacement?.Restore();
			_replacement = null;
			if ( Body.IsValid() && Body.SceneModel is { } hidden ) hidden.RenderingEnabled = false;
			foreach ( var worn in _dresser.WornModels )
				if ( worn.IsValid() && worn.SceneModel is { } model ) model.RenderingEnabled = false;
			return;
		}
		if ( _replacement?.Original != playerBody || _replacement.Soldier != Body )
		{
			_replacement?.Restore();
			_replacement = new( playerBody, Body );
		}
		_replacement.Update( _dresser.WornModels );
	}

	/// <summary>Whether the engine can draw the soldier and their clothes. A hat may be ready before the person under it.</summary>
	bool IsReadyToDraw( SkinnedModelRenderer playerBody )
	{
		if ( IsInView( playerBody ) )
		{
			if ( _sinceInView > MaxUnseenTime )
			{
				_isDrawable = false;
				_readiness.Reset();
			}
			_sinceInView = 0;
		}
		return _isDrawable || (_isDrawable = _readiness.IsReady( Body, _dresser.WornModels ));
	}

	/// <summary>Whether this screen's camera sees the player's body. A player in first person doesn't see their own.</summary>
	bool IsInView( SkinnedModelRenderer playerBody ) => playerBody.SceneModel is { } model && Scene.Camera is { IsValid: true } camera
		&& (IsProxy || GetComponent<PlayerController>().ThirdPerson) && camera.GetFrustum().IsInside( model.Bounds, true );

	/// <summary>The soldier on a ragdoll that the Sandbox game made of a player, or null.</summary>
	internal static BodyReplacement FindOnRagdoll( ModelPhysics ragdoll )
	{
		if ( ragdoll.GetComponent<SkinnedModelRenderer>() is not { } ragdollBody ) return null;
		var parts = ragdoll.GameObject.Children.Select( child => child.GetComponent<SkinnedModelRenderer>() )
			.Where( part => part.IsValid() ).ToArray();
		var soldier = parts.FirstOrDefault( part => part.GameObject.Name == BodyObjectName );
		if ( soldier is null ) return null;
		// Parts whose bones have the game's names are what the soldier wore. The others were hidden under the soldier.
		var rest = parts.Where( part => part != soldier ).ToLookup( part => BodyReplacement.HasGameSkeleton( part.Model ) );
		return new( ragdollBody, soldier ) { WornItems = [.. rest[true]], HiddenClothes = [.. rest[false]] };
	}
}
