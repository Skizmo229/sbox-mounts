using System;
using System.Text.Json.Serialization;

namespace Source1.Mcv;

/// <summary>
/// What a player can change about a gun of a vehicle: in the editor's inspector, or in the Sandbox game's menu on it (hold C and click it).
/// That menu shows all components of one type as one and changes them together, so each gun of a vehicle has a type of its own:
/// <see cref="VehicleFirstGun"/>, <see cref="VehicleSecondGun"/> and <see cref="VehicleThirdGun"/>.
/// </summary>
public abstract class VehicleGunSettings : Component
{
	/// <summary>The gun.</summary>
	[Property, Hide] public VehicleGun Part { get; set; }
	/// <summary>Whether the gun is the one that its turret is for, and not another one next to that.</summary>
	[Property, Hide] public bool TurnsByItself { get; set; }
	/// <summary>Whether the gun fires shells, and not bullets.</summary>
	[Property, Hide] public bool FiresShells { get; set; }
	/// <summary>Whether several rounds go into the gun at a time.</summary>
	[Property, Hide, JsonIgnore] public bool HasBelt => Part.IsValid() && Part.Load > 1;

	// The furthest that each setting goes. Whoever may use the menu can send the host any number at all.

	/// <summary>Limits of the damage, of the spread in degrees, and of the time that loading takes in seconds.</summary>
	protected const float MostDamage = 1000, WidestSpread = 10, LongestLoad = 60;
	/// <summary>Limits of the rate of fire, in rounds per minute.</summary>
	protected const float SlowestFire = 10, FastestFire = 1500;
	/// <summary>Limits of the push of a shot in newton-seconds, and of the damage of a shell to armor.</summary>
	protected const float HardestKick = 50000, MostPiercing = 5000;
	/// <summary>Limits of the reach of a blast, in inches.</summary>
	protected const float SmallestBlast = 10, LargestBlast = 1500;
	/// <summary>Limits of the speed of a shell, in meters per second.</summary>
	protected const float SlowestShell = 20, FastestShell = 1500;
	/// <summary>Limits of the speeds that a gun turns and tilts at, in degrees per second.</summary>
	protected const float SlowestTurn = 1, FastestTurn = 180;
	/// <summary>Limits of the rounds aboard, and of those that go into the gun at a time.</summary>
	protected const int MostRounds = 5000, MostLoaded = 500;

	/// <summary>Name of the gun.</summary>
	protected string Title => Part.IsValid() ? Part.Title : "";

	// What the settings read and change. The classes for each gun show these to players.

	protected float ItsDamage
	{
		get => Part.Damage;
		set => Part.Damage = value.Clamp( 0, MostDamage );
	}

	protected float ItsFireRate
	{
		get => Part.FireRate * 60;
		set => Part.FireRate = value.Clamp( SlowestFire, FastestFire ) / 60;
	}

	protected float ItsSpread
	{
		get => MathF.Atan( Part.Spread ).RadianToDegree();
		set => Part.Spread = MathF.Tan( value.Clamp( 0, WidestSpread ).DegreeToRadian() );
	}

	protected int ItsRounds
	{
		get => Part.Capacity;
		set => Part.SetRoom( value.Clamp( 1, MostRounds ), Part.Load );
	}

	protected int ItsLoad
	{
		get => Part.Load;
		set => Part.SetRoom( Part.Capacity, value.Clamp( 1, MostLoaded ) );
	}

	protected float ItsLoadTime
	{
		get => Part.LoadTime;
		set => Part.LoadTime = value.Clamp( 0, LongestLoad );
	}

	protected float ItsKick
	{
		get => Part.Kick;
		set => Part.Kick = value.Clamp( 0, HardestKick );
	}

	protected float ItsBlastRadius
	{
		get => Part.BlastRadius;
		set => Part.BlastRadius = FiresShells ? value.Clamp( SmallestBlast, LargestBlast ) : 0;
	}

	protected float ItsShellSpeed
	{
		get => Part.ShellSpeed / VehicleGun.InchesPerMeter;
		set => Part.ShellSpeed = value.Clamp( SlowestShell, FastestShell ) * VehicleGun.InchesPerMeter;
	}

	protected float ItsArmorDamage
	{
		get => Part.Piercing;
		set => Part.Piercing = value.Clamp( 0, MostPiercing );
	}

	protected float ItsTurnSpeed
	{
		get => Part.Turret.TurnSpeed;
		set => Part.Turret.TurnSpeed = value.Clamp( SlowestTurn, FastestTurn );
	}

	protected float ItsTiltSpeed
	{
		get => Part.Turret.TiltSpeed;
		set => Part.Turret.TiltSpeed = value.Clamp( SlowestTurn, FastestTurn );
	}

	/// <summary>
	/// Adds the settings of each gun to a vehicle that has just been put together, in the order that its seats have them. A vehicle with
	/// more than three guns shares the last type among the rest.
	/// </summary>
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
			settings.Part = guns[i];
			settings.TurnsByItself = guns[i].Turret.Guns[0] == guns[i];
			settings.FiresShells = guns[i].BlastRadius > 0;
		}
	}
}
