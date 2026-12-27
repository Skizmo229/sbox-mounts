namespace Source1.Mcv;

/// <summary>Reads the Sandbox game's vehicle components by name, as other games load this mount without them.</summary>
internal static class SandboxVehicle
{
	/// <summary>Value of a property, or the default value if there is no such component or property.</summary>
	internal static T Read<T>( this Component vehicle, string name ) => vehicle.IsValid() ? ReadFrom<T>( vehicle, name ) : default;

	/// <summary>The same for any other object of the Sandbox game.</summary>
	internal static T ReadFrom<T>( object owner, string name ) =>
		owner is not null && Game.TypeLibrary.GetPropertyValue( owner, name ) is T value ? value : default;

	internal static bool IsDrivingAhead( this Component vehicle ) =>
		vehicle.Read<bool>( "ThrottleDown" ) && !vehicle.Read<bool>( "Reversing" );

	/// <summary>Speed of a vehicle's engine in rpm. It can be 0 while the wheels stand still.</summary>
	/// <param name="hull">The hull of a boat, which has the speed of its own engines, or null.</param>
	internal static float ReadRpm( Component vehicle, VehicleHull hull ) =>
		hull.IsValid() && !hull.IsAmphibious ? hull.Rpm : vehicle.Read<float>( "SoundRpm" );
}
