using System;

namespace Source1.Mcv;

/// <summary>
/// Moves the soldiers that players are dressed as (<see cref="PlayerSoldier"/>), also after they have fallen, and dresses players who come
/// back from the dead as before.
/// </summary>
public sealed class PlayerSoldierSystem : GameObjectSystem<PlayerSoldierSystem>
{
	readonly record struct Appearance( string ArmyId, string ModelPath, string OutfitJson );

	readonly record struct LastSeen( Model Body, Army Army, string OutfitJson, Vector3 Position, RealTimeSince Age );

	/// <summary>In seconds, for a soldier who is gone.</summary>
	const float RecentDuration = 3;

	/// <summary>By the id of the player's connection. Only the host has these.</summary>
	readonly Dictionary<Guid, Appearance> _savedAppearances = [];
	/// <summary>Every ragdoll in the scene, with null for one without a soldier.</summary>
	readonly Dictionary<ModelPhysics, BodyReplacement> _ragdolls = [];
	/// <summary>When a player falls, their component is gone before the ragdoll is there.</summary>
	readonly Dictionary<PlayerSoldier, LastSeen> _recentSoldiers = [];

	// Moves the soldiers after the engine has posed the bodies, and before anything is drawn.
	public PlayerSoldierSystem( Scene scene ) : base( scene )
	{
		Listen( Stage.StartUpdate, 0, RestoreAppearances, nameof( PlayerSoldierSystem ) );
		Listen( Stage.FinishUpdate, 50, UpdateBodies, nameof( PlayerSoldierSystem ) );
	}

	static Guid GetOwnerId( PlayerController player ) => player.Network.Owner?.Id ?? Guid.Empty;

	/// <summary>Runs on the host.</summary>
	internal void SaveAppearance( PlayerController player, PlayerSoldier soldier )
	{
		if ( soldier.ArmyId is null ) _savedAppearances.Remove( GetOwnerId( player ) );
		else _savedAppearances[GetOwnerId( player )] = new( soldier.ArmyId, soldier.ModelPath, soldier.OutfitJson );
	}

	/// <summary>Players who came back from the dead have a new object, without the component.</summary>
	void RestoreAppearances()
	{
		if ( !Networking.IsHost || !Game.IsPlaying || _savedAppearances.Count == 0 ) return;
		foreach ( var player in Scene.GetAll<PlayerController>().ToArray() )
			if ( !player.GetComponent<PlayerSoldier>( true ).IsValid()
				&& _savedAppearances.TryGetValue( GetOwnerId( player ), out var saved ) )
				PlayerSoldier.SetAppearance( player, saved.ArmyId, saved.ModelPath, saved.OutfitJson );
	}

	void UpdateBodies()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		foreach ( var soldier in Scene.GetAll<PlayerSoldier>() )
		{
			soldier.UpdateBody();
			if ( soldier.Army is { } army && soldier.OutfitJson is not null && soldier.Body is { IsValid: true, Model: { } body } )
				_recentSoldiers[soldier] = new( body, army, soldier.OutfitJson, soldier.WorldPosition, 0 );
		}
		foreach ( var (soldier, last) in _recentSoldiers )
			if ( last.Age > RecentDuration ) _recentSoldiers.Remove( soldier );

		foreach ( var ragdoll in Scene.GetAll<ModelPhysics>() )
			if ( !_ragdolls.ContainsKey( ragdoll ) )
				_ragdolls[ragdoll] = ragdoll.Tags.Has( "ragdoll" ) ? FindRagdollSoldier( ragdoll ) : null;
		foreach ( var (ragdoll, soldier) in _ragdolls )
		{
			if ( !ragdoll.IsValid() ) _ragdolls.Remove( ragdoll );
			else soldier?.Update();
		}
	}

	/// <summary>
	/// The soldier on a ragdoll, or null. A ragdoll is copied without the face paint and the uniform's color, so these are put on again.
	/// </summary>
	BodyReplacement FindRagdollSoldier( ModelPhysics ragdoll )
	{
		if ( PlayerSoldier.FindOnRagdoll( ragdoll ) is not { } fallen ) return null;
		// Of the soldiers with this face, the one who was nearest to the ragdoll.
		var candidates = _recentSoldiers.Values.Where( last => last.Body == fallen.Soldier.Model )
			.OrderBy( last => last.Position.DistanceSquared( ragdoll.WorldPosition ) ).ToArray();
		if ( candidates.Length > 0 )
			SoldierDresser.ApplyFacePaintAndDye( fallen.Soldier, candidates[0].Army, candidates[0].OutfitJson );
		return fallen;
	}
}
