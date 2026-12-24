using System;

namespace Source1.Mcv;

/// <summary>
/// Moves the soldiers that players are dressed as, also after they have fallen, and dresses a player
/// who comes back from the dead as before.
/// </summary>
public sealed class PlayerSoldiers : GameObjectSystem<PlayerSoldiers>
{
	/// <summary>What each player is dressed as, by the id of their connection. Only the host has this.</summary>
	readonly Dictionary<Guid, (string Side, string Face, string Clothes)> _dressed = [];
	/// <summary>Every ragdoll in the scene, with the soldier on it, or null for one that has none.</summary>
	readonly Dictionary<ModelPhysics, SoldierBody> _ragdolls = [];
	/// <summary>
	/// What each soldier wore and where they were, a moment ago. When a player falls, their component is gone before the ragdoll is there.
	/// </summary>
	readonly Dictionary<PlayerSoldier, (Model Body, Army Army, string Clothes, Vector3 Position, RealTimeSince Since)> _lately = [];
	/// <summary>Seconds that this is kept for a soldier who is gone.</summary>
	const float Lately = 3;

	// The soldiers are moved after the engine has posed the bodies, and before anything is drawn.
	public PlayerSoldiers( Scene scene ) : base( scene )
	{
		Listen( Stage.StartUpdate, 0, Return, nameof( PlayerSoldiers ) );
		Listen( Stage.FinishUpdate, 50, Pose, nameof( PlayerSoldiers ) );
	}

	/// <summary>
	/// The soldier on a ragdoll, or null. A ragdoll is copied without the face paint and the color of
	/// the uniform, so those are put on again.
	/// </summary>
	SoldierBody Fallen( ModelPhysics ragdoll )
	{
		if ( PlayerSoldier.OfRagdoll( ragdoll ) is not { } fallen ) return null;
		// Of the soldiers with this face, the one who was nearest to the ragdoll.
		var alike = _lately.Values.Where( last => last.Body == fallen.Soldier.Model )
			.OrderBy( last => last.Position.DistanceSquared( ragdoll.WorldPosition ) ).ToArray();
		if ( alike.Length > 0 ) SoldierDress.Paint( fallen.Soldier, alike[0].Army, alike[0].Clothes );
		return fallen;
	}

	static Guid Key( PlayerController player ) => player.Network.Owner?.Id ?? Guid.Empty;

	/// <summary>Notes what a player is dressed as.</summary>
	internal void Remember( PlayerController player, PlayerSoldier soldier )
	{
		if ( soldier.Side is null ) _dressed.Remove( Key( player ) );
		else _dressed[Key( player )] = (soldier.Side, soldier.Face, soldier.Clothes);
	}

	/// <summary>Dresses the players who came back from the dead. They have a new object, without the component.</summary>
	void Return()
	{
		if ( !Networking.IsHost || !Game.IsPlaying || _dressed.Count == 0 ) return;
		foreach ( var player in Scene.GetAll<PlayerController>().ToArray() )
			if ( !player.GetComponent<PlayerSoldier>( true ).IsValid() && _dressed.TryGetValue( Key( player ), out var worn ) )
				PlayerSoldier.Set( player, worn.Side, worn.Face, worn.Clothes );
	}

	/// <summary>Moves all soldiers, on living players and on ragdolls.</summary>
	void Pose()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		foreach ( var soldier in Scene.GetAll<PlayerSoldier>() )
		{
			soldier.Pose();
			if ( soldier.Army is { } army && soldier.Clothes is not null && soldier.Body is { IsValid: true, Model: { } body } )
				_lately[soldier] = (body, army, soldier.Clothes, soldier.WorldPosition, 0);
		}
		foreach ( var (soldier, last) in _lately )
			if ( last.Since > Lately ) _lately.Remove( soldier );

		foreach ( var fallen in Scene.GetAll<ModelPhysics>() )
			if ( !_ragdolls.ContainsKey( fallen ) ) _ragdolls[fallen] = fallen.Tags.Has( "ragdoll" ) ? Fallen( fallen ) : null;
		foreach ( var (fallen, soldier) in _ragdolls )
		{
			if ( !fallen.IsValid() ) _ragdolls.Remove( fallen );
			else soldier?.Update();
		}
	}
}
