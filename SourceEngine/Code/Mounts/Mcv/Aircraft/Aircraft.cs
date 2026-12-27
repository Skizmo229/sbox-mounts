namespace Source1.Mcv;

/// <summary>
/// What an addon needs to make the game's aircraft fly: their models, the parts that they break into, their sounds, and their guns as
/// prefabs. None of these are in the spawn menu.
/// </summary>
/// <remarks>
/// Addons find all of this by path, and Gameplay/Mcv/Mods.md lists the paths, so names of models, parts, prefabs and sounds have to stay as
/// they are.
/// </remarks>
public sealed partial class MilitaryConflictVietnam
{
	const string FlyableModels = $"{VehicleModels}/flyable";

	partial void AddAircraft( MountContext context )
	{
		AddAircraftSounds( context );
		foreach ( var entity in AircraftArmaments ) context.Add( ResourceType.PrefabFile, entity.RelativePath, new PrefabLoader( entity ) );
		foreach ( var aircraft in new[] { Huey, Cobra, Cayuse, Chinook, Mi4, Skyraider, Phantom, Provider, MinigunShape, BombShape } )
			AddAircraftModels( context, aircraft );
		foreach ( var gun in new[] { DoorM60, ChinTurret, GondolaTurret } ) AddAircraftGun( context, gun );
	}

	/// <summary>Adds the game's recordings of engines and rotors that are long enough to loop.</summary>
	void AddAircraftSounds( MountContext context )
	{
		foreach ( var (name, wavePath, volume, distance) in new[]
		{
			("helicopter", "ambient/helicopter_rotor_engine_1.wav", 1f, 12000f),
			("piston", "ambient/ambient_airplane_skyraider_fly_warehouse.wav", 1f, 14000f),
			("piston_far", "ambient/ambient_airplane_skyraider_fly_distance_1.wav", 0.8f, 14000f)
		} )
		{
			if ( GetByPath( $"mount://{Ident}/sound/{wavePath}.vsnd" ) is null ) continue;
			var loader = new AircraftSoundLoader( wavePath, volume, distance );
			context.Add( ResourceType.GameResource, $"sounds/aircraft/{name}.sound", loader );
		}
	}

	/// <summary>Adds the model of an aircraft and those of its breakaway parts, if the game has all of its files.</summary>
	void AddAircraftModels( MountContext context, AircraftShape aircraft )
	{
		if ( !aircraft.Airframe.Pieces.All( piece => HasModel( piece.Path ) ) ) return;
		AddDeveloperModel( context, aircraft.Airframe.Path, new AircraftModelLoader( aircraft ) );
		if ( aircraft.BreakawayParts.Length == 0 ) return;
		foreach ( var part in aircraft.BreakawayParts.Select( part => part.Name ).Append( AircraftShape.RemainderPart ) )
			AddDeveloperModel( context, aircraft.GetPartPath( part ), new AircraftPartLoader( aircraft, part ) );
	}

	/// <summary>Adds the model and the prefab of a gun that comes with its gunner's seat.</summary>
	void AddAircraftGun( MountContext context, VehicleDefinition gun )
	{
		foreach ( var shape in gun.Shape.Mounts ) AddDeveloperModel( context, shape.Path, new VehicleMountModelLoader( gun.Shape, shape ) );
		var entity = gun.CreateGunEntity( Ident );
		context.Add( ResourceType.PrefabFile, entity.RelativePath, new PrefabLoader( entity ) );
	}
}
