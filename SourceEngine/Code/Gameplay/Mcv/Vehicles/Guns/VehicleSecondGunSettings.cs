using System.Text.Json.Serialization;

namespace Source1.Mcv;

/// <summary>
/// The settings of a vehicle's second gun. There is a class for each gun, and all three have the same properties: change them together.
/// <see cref="VehicleGunSettings"/> says why.
/// </summary>
[Title( "Vehicle Gun 2 Settings" )]
[Category( "Military Conflict: Vietnam" )]
[Icon( "tune" )]
public sealed class VehicleSecondGunSettings : VehicleGunSettings
{
	const string GroupName = "Gun 2";

	/// <summary>What the gun is.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), ReadOnly]
	public string Gun => GunTitle;

	/// <summary>Damage of a bullet or a shell.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Damage" )]
	[Range( 0, MaxDamage ), Step( 1 )]
	public float Damage { get => DamageSetting; set => DamageSetting = value; }

	/// <summary>Rate of fire while there are rounds in the gun.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Fire Rate (rounds/min)" )]
	[Range( MinRoundsPerMinute, MaxRoundsPerMinute ), Step( 10 ), ShowIf( nameof( HasBelt ), true )]
	public float FireRate { get => FireRateSetting; set => FireRateSetting = value; }

	/// <summary>How far a shot can stray from where the barrel points.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Spread (degrees)" )]
	[Range( 0, MaxSpreadDegrees ), Step( 0.01f )]
	public float Spread { get => SpreadSetting; set => SpreadSetting = value; }

	/// <summary>How many rounds the vehicle has room for.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Rounds Aboard" )]
	[Range( 1, MaxCapacity ), Step( 1 )]
	public int Capacity { get => CapacitySetting; set => CapacitySetting = value; }

	/// <summary>How many rounds go into the gun at a time.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Rounds Per Load" )]
	[Range( 1, MaxRoundsPerLoad ), Step( 1 )]
	public int RoundsPerLoad { get => RoundsPerLoadSetting; set => RoundsPerLoadSetting = value; }

	/// <summary>Time to load the gun once it is empty.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Reload Time (s)" )]
	[Range( 0, MaxReloadTime ), Step( 0.1f )]
	public float ReloadTime { get => ReloadTimeSetting; set => ReloadTimeSetting = value; }

	/// <summary>How hard a shot pushes the vehicle back.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Recoil Push (N·s)" )]
	[Range( 0, MaxRecoilImpulse ), Step( 10 )]
	public float RecoilImpulse { get => RecoilImpulseSetting; set => RecoilImpulseSetting = value; }

	/// <summary>How far the blast of a shell reaches.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Blast Radius (in)" )]
	[Range( MinBlastRadius, MaxBlastRadius ), Step( 1 ), ShowIf( nameof( FiresShells ), true )]
	public float BlastRadius { get => BlastRadiusSetting; set => BlastRadiusSetting = value; }

	/// <summary>How fast a shell flies.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Shell Speed (m/s)" )]
	[Range( MinShellSpeed, MaxShellSpeed ), Step( 5 ), ShowIf( nameof( FiresShells ), true )]
	public float ShellSpeed { get => ShellSpeedSetting; set => ShellSpeedSetting = value; }

	/// <summary>Damage of a shell to a vehicle that it hits, on top of its blast.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Armor Damage" )]
	[Range( 0, MaxArmorDamage ), Step( 10 ), ShowIf( nameof( FiresShells ), true )]
	public float ArmorDamage { get => ArmorDamageSetting; set => ArmorDamageSetting = value; }

	/// <summary>How fast the gun turns to the left and right.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Turn Speed (deg/s)" )]
	[Range( MinTraverseSpeed, MaxTraverseSpeed ), Step( 1 ), ShowIf( nameof( IsMainGun ), true )]
	public float TraverseSpeed { get => TraverseSpeedSetting; set => TraverseSpeedSetting = value; }

	/// <summary>How fast the gun goes up and down.</summary>
	[Property, ClientEditable, JsonIgnore, Group( GroupName ), Title( "Elevation Speed (deg/s)" )]
	[Range( MinTraverseSpeed, MaxTraverseSpeed ), Step( 1 ), ShowIf( nameof( IsMainGun ), true )]
	public float ElevationSpeed { get => ElevationSpeedSetting; set => ElevationSpeedSetting = value; }
}
