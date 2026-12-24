using Source1.Mcv;

namespace Source1;

// The loaders of all the models that a vehicle is put together from. SourceModelBuilder does the work.

/// <summary>Loads the model of a vehicle that can be driven, or of a whole one that is only parked.</summary>
internal sealed class VehicleModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildVehicle( Host, shape, Path );
}

/// <summary>Loads the wheels and belts of a tracked vehicle.</summary>
internal sealed class VehicleTrackModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildTracks( Host, shape, Path );
}

/// <summary>Loads the turret of a vehicle.</summary>
internal sealed class VehicleTurretModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildTurret( Host, shape, Path );
}

/// <summary>Loads one of a vehicle's guns out in the open.</summary>
internal sealed class VehicleMountModelLoader( VehicleShape shape, MountShape gun ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildMount( Host, shape, gun, Path );
}

/// <summary>Loads one of the missiles on a launcher.</summary>
internal sealed class VehicleMissileModelLoader( VehicleShape shape, MountShape launcher ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildMissile( Host, shape, launcher, Path );
}

/// <summary>Loads the spade of a self-propelled gun.</summary>
internal sealed class VehicleSpadeModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildSpade( Host, shape, Path );
}

/// <summary>Loads the mast and the forks of a forklift.</summary>
internal sealed class VehicleLiftModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildLift( Host, shape, Path );
}

/// <summary>Loads the rear half of a cyclo.</summary>
internal sealed class VehicleCycleModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildCycle( Host, shape, Path );
}

/// <summary>Loads the folding legs of a towed gun.</summary>
internal sealed class VehicleFoldsModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildFolds( Host, shape, Path );
}

/// <summary>Loads a drawbar that swings.</summary>
internal sealed class VehicleDrawbarModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildDrawbar( Host, shape, Path );
}

/// <summary>Loads the motor on the stern of a boat, or its propeller.</summary>
internal sealed class VehicleMotorModelLoader( VehicleShape shape, bool isPropeller ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildMotor( Host, shape, isPropeller, Path );
}

/// <summary>Loads one of a boat's oars.</summary>
internal sealed class VehicleOarModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildOar( Host, shape, Path );
}
