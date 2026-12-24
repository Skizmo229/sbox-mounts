using System;

namespace Source1.Mcv;

/// <summary>
/// A player who is dressed as one of the game's soldiers. The player's own body stays but can't be seen. It goes on holding weapons,
/// sitting in seats, being hit and falling, and the soldier takes its pose. A player gets this component the first time they dress up or
/// take a loadout. <see cref="Side"/> is null while they wear their own clothes.
/// </summary>
[Title( "MCV Player Soldier" ), Category( "Military Conflict: Vietnam" ), Icon( "military_tech" )]
public sealed class PlayerSoldier : Component, IUniform, ITeamMember
{
	/// <summary>
	/// The army whose soldier the player is dressed as, by the name that <see cref="Mcv.Army"/> has for it, or null for their own clothes.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public string Side { get; private set; }
	/// <summary>The soldier's model.</summary>
	[Sync( SyncFlags.FromHost )] public string Face { get; private set; }
	/// <summary>What the soldier wears, as an <see cref="Outfit"/> in JSON.</summary>
	[Sync( SyncFlags.FromHost )] public string Clothes { get; private set; }

	/// <summary>
	/// The army whose loadout the player carries, by the name that <see cref="Mcv.Army"/> has for it, or null for none. The player has it
	/// for as long as one of its weapons is left.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public string Loadout { get; private set; }

	/// <summary>The army whose soldier the player is dressed as, or null.</summary>
	internal Army Army => Side is null ? null : Army.Of( Side );
	/// <summary>The soldier's body, which is seen in place of the player's once it can be drawn.</summary>
	public SkinnedModelRenderer Body { get; private set; }

	bool IUniform.IsWorn => Army is not null;
	Color IUniform.Dye => _dress.Dye;
	/// <summary>The side of the uniform, or else of the loadout, because the uniform is what others see.</summary>
	Teams.FlagSide? ITeamMember.Team => (Army ?? (Loadout is null ? null : Army.Of( Loadout )))?.Flag;

	/// <summary>The name of the soldier's object, which a ragdoll's copy has too.</summary>
	const string Name = "mcv soldier";
	/// <summary>
	/// When nobody has seen the soldier for this many seconds, the engine may have to get their model ready again before it can draw them.
	/// </summary>
	const float Forgotten = 20;
	/// <summary>On the host: the weapons of the loadout.</summary>
	BaseInventoryItem[] _arms = [];
	readonly SoldierDress _dress = new();
	readonly SoldierReadiness _readiness = new();
	/// <summary>The model that <see cref="Body"/> was made with.</summary>
	string _face;
	/// <summary>Moves the soldier while they can be seen, or null.</summary>
	SoldierBody _pose;
	/// <summary>Whether the engine is known to have the soldier ready to draw.</summary>
	bool _drawn;
	/// <summary>Since the soldier was last in view of this screen's camera.</summary>
	RealTimeSince _viewed;

	/// <summary>What a player is dressed as, or null if they wear their own clothes.</summary>
	internal static PlayerSoldier Of( GameObject player ) =>
		player?.GetComponent<PlayerSoldier>() is { Army: not null } soldier ? soldier : null;

	/// <summary>
	/// Dresses a player as a soldier of an army. Whatever the game doesn't allow in the look is replaced. Runs on the host.
	/// </summary>
	internal static void PutOn( PlayerController player, Army army, Look look )
	{
		if ( Wardrobe.Of( army ) is not { } wardrobe ) return;
		var (face, clothes) = wardrobe.Fit( look );
		Set( player, army.Id, face, Json.Serialize( clothes ) );
	}

	/// <summary>Gives a player their own body back. Runs on the host.</summary>
	internal static void TakeOff( PlayerController player ) => Set( player, null, null, null );

	/// <summary>Sets what a player is dressed as, and remembers it for when they come back from the dead. Runs on the host.</summary>
	internal static void Set( PlayerController player, string side, string face, string clothes )
	{
		var soldier = Change( player, soldier => (soldier.Side, soldier.Face, soldier.Clothes) = (side, face, clothes) );
		PlayerSoldiers.Current?.Remember( player, soldier );
	}

	/// <summary>Notes that a player has taken an army's loadout. Runs on the host.</summary>
	/// <param name="arms">The weapons that the player got.</param>
	internal static void Equip( PlayerController player, Army army, BaseInventoryItem[] arms ) =>
		Change( player, soldier => (soldier.Loadout, soldier._arms) = (army.Id, arms) );

	/// <summary>Changes the component of a player, who gets one if they have none yet.</summary>
	static PlayerSoldier Change( PlayerController player, Action<PlayerSoldier> change )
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
		if ( !Networking.IsHost || Loadout is null ) return;
		var inventory = GetComponent<BaseInventoryComponent>();
		foreach ( var weapon in _arms )
			if ( weapon.IsValid() && inventory.IsValid() && inventory.Items.Contains( weapon ) ) return;
		(Loadout, _arms) = (null, []);
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var player = GetComponent<PlayerController>();
		if ( Army is not { } army || Face is null || !player.IsValid() || !player.Renderer.IsValid() )
		{
			Leave();
			return;
		}
		// The soldier's body can be gone: when the player changes their own clothes in the menu, everything that
		// hangs on the player's body is removed.
		if ( !Body.IsValid() || _face != Face || Body.GameObject.Parent != player.Renderer.GameObject )
		{
			Leave();
			_face = Face;
			Make( player.Renderer );
		}
		_dress.Update( Body, army, Clothes, GasMask.WornBy( GameObject )?.WornModel, merges: false );
	}

	/// <summary>Makes the soldier's body, as a child of the player's.</summary>
	void Make( SkinnedModelRenderer own )
	{
		var go = new GameObject( own.GameObject, false, Name ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		// When the Sandbox game makes a ragdoll of the player, it copies the things with this tag to it.
		go.Tags.Add( "clothing" );
		Body = go.AddComponent<SkinnedModelRenderer>();
		Body.UseAnimGraph = false;
		var mounted = go.AddComponent<MountedModel>();
		(mounted.MountName, mounted.ModelPath, mounted.Renderer) = ("mcv", Face, Body);
		go.Enabled = true;
		_drawn = false;
		_readiness.Reset();
	}

	/// <summary>
	/// Moves the soldier along with the player's body. The player's own body is shown until everything of the soldier can be drawn, and
	/// always if it isn't built like a person's. Runs every frame.
	/// </summary>
	internal void Pose()
	{
		// Once the soldier has been seen, they stay visible while a part of their clothes changes.
		if ( _pose is null && !_dress.IsReady || !Body.IsValid()
			|| GetComponent<PlayerController>() is not { Renderer: { IsValid: true } own }
			|| SoldierPose.Of( own.Model, Body.Model ) is null || !IsDrawn( own ) )
		{
			_pose?.Restore();
			_pose = null;
			if ( Body.IsValid() && Body.SceneModel is { } early ) early.RenderingEnabled = false;
			foreach ( var worn in _dress.Worn )
				if ( worn.IsValid() && worn.SceneModel is { } model ) model.RenderingEnabled = false;
			return;
		}
		if ( _pose?.Own != own || _pose.Soldier != Body )
		{
			_pose?.Restore();
			_pose = new( own, Body );
		}
		_pose.Update( _dress.Worn );
	}

	/// <summary>
	/// Whether the engine has the soldier and their clothes ready to draw. Until then only a hat would be seen, with nobody under it.
	/// </summary>
	bool IsDrawn( SkinnedModelRenderer own )
	{
		if ( InView( own ) )
		{
			if ( _viewed > Forgotten )
			{
				_drawn = false;
				_readiness.Reset();
			}
			_viewed = 0;
		}
		return _drawn || (_drawn = _readiness.Check( Body, _dress.Worn ));
	}

	/// <summary>Whether the player's body is in view of this screen's camera. A player in first person doesn't see their own.</summary>
	bool InView( SkinnedModelRenderer own ) => own.SceneModel is { } model && Scene.Camera is { IsValid: true } camera
		&& (IsProxy || GetComponent<PlayerController>().ThirdPerson) && camera.GetFrustum().IsInside( model.Bounds, true );

	/// <summary>Removes the soldier and shows the player's own body again.</summary>
	void Leave()
	{
		_pose?.Restore();
		_pose = null;
		if ( Body.IsValid() ) Body.GameObject.Destroy();
		Body = null;
		_dress.Clear();
	}

	protected override void OnDisabled() => Leave();

	/// <summary>The soldier on a ragdoll that the Sandbox game made of a player, or null if the ragdoll has none.</summary>
	internal static SoldierBody OfRagdoll( ModelPhysics ragdoll )
	{
		if ( ragdoll.GetComponent<SkinnedModelRenderer>() is not { } own ) return null;
		var parts = ragdoll.GameObject.Children.Select( child => child.GetComponent<SkinnedModelRenderer>() )
			.Where( part => part.IsValid() ).ToArray();
		var soldier = parts.FirstOrDefault( part => part.GameObject.Name == Name );
		if ( soldier is null ) return null;
		// A part whose bones have the game's names is something that the soldier wore. The other parts were hidden under the soldier.
		var rest = parts.Where( part => part != soldier ).ToLookup( part => SoldierBody.Fits( part.Model ) );
		return new( own, soldier ) { Worn = [.. rest[true]], Under = [.. rest[false]] };
	}
}
