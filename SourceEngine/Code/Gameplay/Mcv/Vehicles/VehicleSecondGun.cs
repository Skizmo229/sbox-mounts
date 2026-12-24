using System.Text.Json.Serialization;

namespace Source1.Mcv;

/// <summary>
/// The settings of a vehicle's second gun. The other two classes like this one have the same properties: change all three together.
/// </summary>
[Title( "Vehicle Gun 2 Settings" )]
[Category( "Military Conflict: Vietnam" )]
[Icon( "tune" )]
public sealed class VehicleSecondGun : VehicleGunSettings
{
	const string Name = "Gun 2";

	/// <summary>What the gun is.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), ReadOnly]
	public string Gun => Title;

	/// <summary>Damage of a bullet or a shell.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Damage" )]
	[Range( 0, MostDamage ), Step( 1 )]
	public float Damage { get => ItsDamage; set => ItsDamage = value; }

	/// <summary>How fast the gun fires while there are rounds in it.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Fire Rate (rounds/min)" )]
	[Range( SlowestFire, FastestFire ), Step( 10 ), ShowIf( nameof( HasBelt ), true )]
	public float FireRate { get => ItsFireRate; set => ItsFireRate = value; }

	/// <summary>How far a shot can stray from where the barrel points.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Spread (degrees)" )]
	[Range( 0, WidestSpread ), Step( 0.01f )]
	public float Spread { get => ItsSpread; set => ItsSpread = value; }

	/// <summary>How many rounds the vehicle has room for.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Rounds Aboard" )]
	[Range( 1, MostRounds ), Step( 1 )]
	public int Rounds { get => ItsRounds; set => ItsRounds = value; }

	/// <summary>How many rounds go into the gun at a time.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Rounds Per Load" )]
	[Range( 1, MostLoaded ), Step( 1 )]
	public int Load { get => ItsLoad; set => ItsLoad = value; }

	/// <summary>How long it takes to load the gun again once it is empty.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Reload Time (s)" )]
	[Range( 0, LongestLoad ), Step( 0.1f )]
	public float LoadTime { get => ItsLoadTime; set => ItsLoadTime = value; }

	/// <summary>How hard a shot pushes the vehicle back.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Recoil Push (N·s)" )]
	[Range( 0, HardestKick ), Step( 10 )]
	public float Kick { get => ItsKick; set => ItsKick = value; }

	/// <summary>How far the blast of a shell reaches.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Blast Radius (in)" )]
	[Range( SmallestBlast, LargestBlast ), Step( 1 ), ShowIf( nameof( FiresShells ), true )]
	public float BlastRadius { get => ItsBlastRadius; set => ItsBlastRadius = value; }

	/// <summary>How fast a shell flies.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Shell Speed (m/s)" )]
	[Range( SlowestShell, FastestShell ), Step( 5 ), ShowIf( nameof( FiresShells ), true )]
	public float ShellSpeed { get => ItsShellSpeed; set => ItsShellSpeed = value; }

	/// <summary>Damage of a shell to the vehicle that it hits, on top of its blast.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Armor Damage" )]
	[Range( 0, MostPiercing ), Step( 10 ), ShowIf( nameof( FiresShells ), true )]
	public float ArmorDamage { get => ItsArmorDamage; set => ItsArmorDamage = value; }

	/// <summary>How fast the gun turns to the left and to the right.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Turn Speed (deg/s)" )]
	[Range( SlowestTurn, FastestTurn ), Step( 1 ), ShowIf( nameof( TurnsByItself ), true )]
	public float TurnSpeed { get => ItsTurnSpeed; set => ItsTurnSpeed = value; }

	/// <summary>How fast the gun goes up and down.</summary>
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Elevation Speed (deg/s)" )]
	[Range( SlowestTurn, FastestTurn ), Step( 1 ), ShowIf( nameof( TurnsByItself ), true )]
	public float TiltSpeed { get => ItsTiltSpeed; set => ItsTiltSpeed = value; }
}
