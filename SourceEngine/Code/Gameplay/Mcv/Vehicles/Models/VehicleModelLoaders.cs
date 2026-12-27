using Source1.Mcv;

namespace Source1;

// The loaders of the models that a vehicle is put together from. SourceModelBuilder does the work.

/// <summary>The body of a vehicle, or the whole vehicle as one model.</summary>
internal sealed class VehicleModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildVehicle( Host, shape, Path );
}

/// <summary>The wheels and belts of a tracked vehicle.</summary>
internal sealed class VehicleTrackModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildTracks( Host, shape, Path );
}

/// <summary>The turret of a vehicle.</summary>
internal sealed class VehicleTurretModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildTurret( Host, shape, Path );
}

/// <summary>One of a vehicle's guns out in the open.</summary>
internal sealed class VehicleMountModelLoader( VehicleShape shape, MountShape gun ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildMount( Host, shape, gun, Path );
}

/// <summary>One of the missiles on a launcher.</summary>
internal sealed class VehicleMissileModelLoader( VehicleShape shape, MountShape launcher ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildMissile( Host, shape, launcher, Path );
}

/// <summary>The spade of a self-propelled gun.</summary>
internal sealed class VehicleSpadeModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildSpade( Host, shape, Path );
}

/// <summary>The mast and the forks of a forklift.</summary>
internal sealed class VehicleLiftModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildLift( Host, shape, Path );
}

/// <summary>The rider's half of a cyclo.</summary>
internal sealed class VehicleCycloModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildCyclo( Host, shape, Path );
}

/// <summary>The folding legs of a towed gun.</summary>
internal sealed class VehicleLegsModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildLegs( Host, shape, Path );
}

/// <summary>A drawbar that swings.</summary>
internal sealed class VehicleDrawbarModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildDrawbar( Host, shape, Path );
}

/// <summary>The motor on the stern of a boat, or its propeller.</summary>
internal sealed class VehicleLongTailMotorModelLoader( VehicleShape shape, bool isPropeller ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildLongTailMotor( Host, shape, isPropeller, Path );
}

/// <summary>One of a boat's oars.</summary>
internal sealed class VehicleOarModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildOar( Host, shape, Path );
}
