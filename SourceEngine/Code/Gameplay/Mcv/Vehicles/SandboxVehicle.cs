namespace Source1.Mcv;

/// <summary>
/// What the components of this folder share to work with the Sandbox game's vehicles. Other games load this mount without having those, so
/// their properties are only ever asked for by name.
/// </summary>
internal static class SandboxVehicle
{
	/// <summary>Tags of what doesn't count as ground under a vehicle.</summary>
	internal static readonly string[] NoGround = ["player", "npc", "trigger", "projectile", "playerclip"];

	/// <summary>Tags of what shots and lines of sight go through.</summary>
	internal static readonly string[] NoTarget = ["trigger", "projectile", "playerclip"];

	/// <summary>
	/// The value of a property of the component that drives a vehicle. It is the default one while there is no such component or property.
	/// </summary>
	internal static T Read<T>( this Component vehicle, string name ) => vehicle.IsValid() ? ReadFrom<T>( vehicle, name ) : default;

	/// <summary>
	/// The value of a property of any object of the Sandbox game, or the default one if there is no such object or property.
	/// </summary>
	internal static T ReadFrom<T>( object owner, string name ) =>
		owner is not null && Game.TypeLibrary.GetPropertyValue( owner, name ) is T value ? value : default;
}
