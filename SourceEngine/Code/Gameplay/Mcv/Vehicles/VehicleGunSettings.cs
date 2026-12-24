using System;
using System.Text.Json.Serialization;

namespace Source1.Mcv;

/// <summary>
/// What a player can change about a gun of a vehicle: in the editor's inspector, or in the Sandbox game's menu on it (hold C and click it).
/// That menu shows all components of one type as one and changes them together, so every gun of a vehicle has a type of its own.
/// </summary>
public abstract class VehicleGunSettings : Component
{
	[Property, Hide] public VehicleGun Part { get; set; }
	/// <summary>Whether it is the one that its turret is for, and not another next to that.</summary>
	[Property, Hide] public bool TurnsByItself { get; set; }
	[Property, Hide] public bool FiresShells { get; set; }
	[Property, Hide, JsonIgnore] public bool HasBelt => Part.IsValid() && Part.Load > 1;

	/// <summary>
	/// As far as each of them goes. Whoever may use the menu can send the host any number at all.
	/// </summary>
	protected const float MostDamage = 1000, SlowestFire = 10, FastestFire = 1500, WidestSpread = 10, LongestLoad = 60, HardestKick = 50000,
		SmallestBlast = 10, LargestBlast = 1500, SlowestShell = 20, FastestShell = 1500, MostPiercing = 5000, SlowestTurn = 1, FastestTurn = 180;
	protected const int MostRounds = 5000, MostLoaded = 500;

	protected string Title => Part.IsValid() ? Part.Title : "";
	protected float ItsDamage { get => Part.Damage; set => Part.Damage = value.Clamp( 0, MostDamage ); }
	protected float ItsFireRate { get => Part.FireRate * 60; set => Part.FireRate = value.Clamp( SlowestFire, FastestFire ) / 60; }
	protected float ItsSpread { get => MathF.Atan( Part.Spread ).RadianToDegree(); set => Part.Spread = MathF.Tan( value.Clamp( 0, WidestSpread ).DegreeToRadian() ); }
	protected int ItsRounds { get => Part.Capacity; set => Part.SetRoom( value.Clamp( 1, MostRounds ), Part.Load ); }
	protected int ItsLoad { get => Part.Load; set => Part.SetRoom( Part.Capacity, value.Clamp( 1, MostLoaded ) ); }
	protected float ItsLoadTime { get => Part.LoadTime; set => Part.LoadTime = value.Clamp( 0, LongestLoad ); }
	protected float ItsKick { get => Part.Kick; set => Part.Kick = value.Clamp( 0, HardestKick ); }
	protected float ItsBlastRadius { get => Part.BlastRadius; set => Part.BlastRadius = FiresShells ? value.Clamp( SmallestBlast, LargestBlast ) : 0; }
	protected float ItsShellSpeed { get => Part.ShellSpeed / VehicleGun.InchesPerMeter; set => Part.ShellSpeed = value.Clamp( SlowestShell, FastestShell ) * VehicleGun.InchesPerMeter; }
	protected float ItsArmorDamage { get => Part.Piercing; set => Part.Piercing = value.Clamp( 0, MostPiercing ); }
	protected float ItsTurnSpeed { get => Part.Turret.TurnSpeed; set => Part.Turret.TurnSpeed = value.Clamp( SlowestTurn, FastestTurn ); }
	protected float ItsTiltSpeed { get => Part.Turret.TiltSpeed; set => Part.Turret.TiltSpeed = value.Clamp( SlowestTurn, FastestTurn ); }

	/// <summary>Settings for each gun of a vehicle that has just been put together, in the order that its seats have them.</summary>
	internal static void AddTo( GameObject root )
	{
		var guns = root.Components.GetAll<VehicleGun>( FindMode.EverythingInSelf ).ToArray();
		for ( var i = 0; i < guns.Length; i++ )
		{
			VehicleGunSettings settings = i switch
			{
				0 => root.AddComponent<VehicleFirstGun>(),
				1 => root.AddComponent<VehicleSecondGun>(),
				_ => root.AddComponent<VehicleThirdGun>()
			};
			(settings.Part, settings.TurnsByItself, settings.FiresShells) = (guns[i], guns[i].Turret.Guns[0] == guns[i], guns[i].BlastRadius > 0);
		}
	}
}

[Title( "Vehicle Gun 1 Settings" )]
[Category( "Military Conflict: Vietnam" )]
[Icon( "tune" )]
public sealed class VehicleFirstGun : VehicleGunSettings
{
	const string Name = "Gun 1";

	[Property, ClientEditable, JsonIgnore, Group( Name ), ReadOnly] public string Gun => Title;
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Damage" ), Range( 0, MostDamage ), Step( 1 )] public float Damage { get => ItsDamage; set => ItsDamage = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Fire Rate (rounds/min)" ), Range( SlowestFire, FastestFire ), Step( 10 ), ShowIf( nameof( HasBelt ), true )] public float FireRate { get => ItsFireRate; set => ItsFireRate = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Spread (degrees)" ), Range( 0, WidestSpread ), Step( 0.01f )] public float Spread { get => ItsSpread; set => ItsSpread = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Rounds Aboard" ), Range( 1, MostRounds ), Step( 1 )] public int Rounds { get => ItsRounds; set => ItsRounds = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Rounds Per Load" ), Range( 1, MostLoaded ), Step( 1 )] public int Load { get => ItsLoad; set => ItsLoad = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Reload Time (s)" ), Range( 0, LongestLoad ), Step( 0.1f )] public float LoadTime { get => ItsLoadTime; set => ItsLoadTime = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Recoil Push (N·s)" ), Range( 0, HardestKick ), Step( 10 )] public float Kick { get => ItsKick; set => ItsKick = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Blast Radius (in)" ), Range( SmallestBlast, LargestBlast ), Step( 1 ), ShowIf( nameof( FiresShells ), true )] public float BlastRadius { get => ItsBlastRadius; set => ItsBlastRadius = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Shell Speed (m/s)" ), Range( SlowestShell, FastestShell ), Step( 5 ), ShowIf( nameof( FiresShells ), true )] public float ShellSpeed { get => ItsShellSpeed; set => ItsShellSpeed = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Armor Damage" ), Range( 0, MostPiercing ), Step( 10 ), ShowIf( nameof( FiresShells ), true )] public float ArmorDamage { get => ItsArmorDamage; set => ItsArmorDamage = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Turn Speed (deg/s)" ), Range( SlowestTurn, FastestTurn ), Step( 1 ), ShowIf( nameof( TurnsByItself ), true )] public float TurnSpeed { get => ItsTurnSpeed; set => ItsTurnSpeed = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Elevation Speed (deg/s)" ), Range( SlowestTurn, FastestTurn ), Step( 1 ), ShowIf( nameof( TurnsByItself ), true )] public float TiltSpeed { get => ItsTiltSpeed; set => ItsTiltSpeed = value; }
}

[Title( "Vehicle Gun 2 Settings" )]
[Category( "Military Conflict: Vietnam" )]
[Icon( "tune" )]
public sealed class VehicleSecondGun : VehicleGunSettings
{
	const string Name = "Gun 2";

	[Property, ClientEditable, JsonIgnore, Group( Name ), ReadOnly] public string Gun => Title;
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Damage" ), Range( 0, MostDamage ), Step( 1 )] public float Damage { get => ItsDamage; set => ItsDamage = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Fire Rate (rounds/min)" ), Range( SlowestFire, FastestFire ), Step( 10 ), ShowIf( nameof( HasBelt ), true )] public float FireRate { get => ItsFireRate; set => ItsFireRate = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Spread (degrees)" ), Range( 0, WidestSpread ), Step( 0.01f )] public float Spread { get => ItsSpread; set => ItsSpread = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Rounds Aboard" ), Range( 1, MostRounds ), Step( 1 )] public int Rounds { get => ItsRounds; set => ItsRounds = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Rounds Per Load" ), Range( 1, MostLoaded ), Step( 1 )] public int Load { get => ItsLoad; set => ItsLoad = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Reload Time (s)" ), Range( 0, LongestLoad ), Step( 0.1f )] public float LoadTime { get => ItsLoadTime; set => ItsLoadTime = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Recoil Push (N·s)" ), Range( 0, HardestKick ), Step( 10 )] public float Kick { get => ItsKick; set => ItsKick = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Blast Radius (in)" ), Range( SmallestBlast, LargestBlast ), Step( 1 ), ShowIf( nameof( FiresShells ), true )] public float BlastRadius { get => ItsBlastRadius; set => ItsBlastRadius = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Shell Speed (m/s)" ), Range( SlowestShell, FastestShell ), Step( 5 ), ShowIf( nameof( FiresShells ), true )] public float ShellSpeed { get => ItsShellSpeed; set => ItsShellSpeed = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Armor Damage" ), Range( 0, MostPiercing ), Step( 10 ), ShowIf( nameof( FiresShells ), true )] public float ArmorDamage { get => ItsArmorDamage; set => ItsArmorDamage = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Turn Speed (deg/s)" ), Range( SlowestTurn, FastestTurn ), Step( 1 ), ShowIf( nameof( TurnsByItself ), true )] public float TurnSpeed { get => ItsTurnSpeed; set => ItsTurnSpeed = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Elevation Speed (deg/s)" ), Range( SlowestTurn, FastestTurn ), Step( 1 ), ShowIf( nameof( TurnsByItself ), true )] public float TiltSpeed { get => ItsTiltSpeed; set => ItsTiltSpeed = value; }
}

[Title( "Vehicle Gun 3 Settings" )]
[Category( "Military Conflict: Vietnam" )]
[Icon( "tune" )]
public sealed class VehicleThirdGun : VehicleGunSettings
{
	const string Name = "Gun 3";

	[Property, ClientEditable, JsonIgnore, Group( Name ), ReadOnly] public string Gun => Title;
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Damage" ), Range( 0, MostDamage ), Step( 1 )] public float Damage { get => ItsDamage; set => ItsDamage = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Fire Rate (rounds/min)" ), Range( SlowestFire, FastestFire ), Step( 10 ), ShowIf( nameof( HasBelt ), true )] public float FireRate { get => ItsFireRate; set => ItsFireRate = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Spread (degrees)" ), Range( 0, WidestSpread ), Step( 0.01f )] public float Spread { get => ItsSpread; set => ItsSpread = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Rounds Aboard" ), Range( 1, MostRounds ), Step( 1 )] public int Rounds { get => ItsRounds; set => ItsRounds = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Rounds Per Load" ), Range( 1, MostLoaded ), Step( 1 )] public int Load { get => ItsLoad; set => ItsLoad = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Reload Time (s)" ), Range( 0, LongestLoad ), Step( 0.1f )] public float LoadTime { get => ItsLoadTime; set => ItsLoadTime = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Recoil Push (N·s)" ), Range( 0, HardestKick ), Step( 10 )] public float Kick { get => ItsKick; set => ItsKick = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Blast Radius (in)" ), Range( SmallestBlast, LargestBlast ), Step( 1 ), ShowIf( nameof( FiresShells ), true )] public float BlastRadius { get => ItsBlastRadius; set => ItsBlastRadius = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Shell Speed (m/s)" ), Range( SlowestShell, FastestShell ), Step( 5 ), ShowIf( nameof( FiresShells ), true )] public float ShellSpeed { get => ItsShellSpeed; set => ItsShellSpeed = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Armor Damage" ), Range( 0, MostPiercing ), Step( 10 ), ShowIf( nameof( FiresShells ), true )] public float ArmorDamage { get => ItsArmorDamage; set => ItsArmorDamage = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Turn Speed (deg/s)" ), Range( SlowestTurn, FastestTurn ), Step( 1 ), ShowIf( nameof( TurnsByItself ), true )] public float TurnSpeed { get => ItsTurnSpeed; set => ItsTurnSpeed = value; }
	[Property, ClientEditable, JsonIgnore, Group( Name ), Title( "Elevation Speed (deg/s)" ), Range( SlowestTurn, FastestTurn ), Step( 1 ), ShowIf( nameof( TurnsByItself ), true )] public float TiltSpeed { get => ItsTiltSpeed; set => ItsTiltSpeed = value; }
}
