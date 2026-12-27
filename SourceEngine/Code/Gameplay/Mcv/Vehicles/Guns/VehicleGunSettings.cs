using System;
using System.Text.Json.Serialization;

namespace Source1.Mcv;

/// <summary>
/// The settings of a vehicle's gun that players can change, in the editor's inspector or in the Sandbox game's menu on the vehicle (hold C
/// and click it). That menu merges all components of one type and edits them together, so each gun gets a type of its own:
/// <see cref="VehicleFirstGunSettings"/>, <see cref="VehicleSecondGunSettings"/> and <see cref="VehicleThirdGunSettings"/>. The menu also
/// groups the rows of all types by [Group], which is why the properties can't be declared here once for all three.
/// </summary>
public abstract class VehicleGunSettings : Component
{
	// Limits of the settings. The host applies them too, as anybody who may use the menu can send it any number.

	protected const float MaxDamage = 1000;
	protected const float MaxSpreadDegrees = 10;
	/// <summary>Seconds.</summary>
	protected const float MaxReloadTime = 60;
	protected const float MinRoundsPerMinute = 10;
	protected const float MaxRoundsPerMinute = 1500;
	/// <summary>Newton-seconds.</summary>
	protected const float MaxRecoilImpulse = 50000;
	protected const float MaxArmorDamage = 5000;
	/// <summary>Inches.</summary>
	protected const float MinBlastRadius = 10;
	protected const float MaxBlastRadius = 1500;
	/// <summary>Meters per second.</summary>
	protected const float MinShellSpeed = 20;
	protected const float MaxShellSpeed = 1500;
	/// <summary>Degrees per second, for elevation as well.</summary>
	protected const float MinTraverseSpeed = 1;
	protected const float MaxTraverseSpeed = 180;
	protected const int MaxCapacity = 5000;
	protected const int MaxRoundsPerLoad = 500;

	[Property, Hide] public VehicleGun TargetGun { get; set; }
	/// <summary>Whether the turret is for this gun, and not for the one that it is mounted beside.</summary>
	[Property, Hide] public bool IsMainGun { get; set; }
	[Property, Hide] public bool FiresShells { get; set; }
	/// <summary>Whether several rounds go into the gun at a time.</summary>
	[Property, Hide, JsonIgnore] public bool HasBelt => TargetGun.IsValid() && TargetGun.RoundsPerLoad > 1;

	protected string GunTitle => TargetGun.IsValid() ? TargetGun.Title : "";

	protected float DamageSetting
	{
		get => TargetGun.Damage;
		set => TargetGun.Damage = value.Clamp( 0, MaxDamage );
	}

	protected float FireRateSetting
	{
		get => TargetGun.FireRate * 60;
		set => TargetGun.FireRate = value.Clamp( MinRoundsPerMinute, MaxRoundsPerMinute ) / 60;
	}

	protected float SpreadSetting
	{
		get => MathF.Atan( TargetGun.Spread ).RadianToDegree();
		set => TargetGun.Spread = MathF.Tan( value.Clamp( 0, MaxSpreadDegrees ).DegreeToRadian() );
	}

	protected int CapacitySetting
	{
		get => TargetGun.Capacity;
		set => TargetGun.SetCapacity( value.Clamp( 1, MaxCapacity ), TargetGun.RoundsPerLoad );
	}

	protected int RoundsPerLoadSetting
	{
		get => TargetGun.RoundsPerLoad;
		set => TargetGun.SetCapacity( TargetGun.Capacity, value.Clamp( 1, MaxRoundsPerLoad ) );
	}

	protected float ReloadTimeSetting
	{
		get => TargetGun.ReloadTime;
		set => TargetGun.ReloadTime = value.Clamp( 0, MaxReloadTime );
	}

	protected float RecoilImpulseSetting
	{
		get => TargetGun.RecoilImpulse;
		set => TargetGun.RecoilImpulse = value.Clamp( 0, MaxRecoilImpulse );
	}

	protected float BlastRadiusSetting
	{
		get => TargetGun.BlastRadius;
		set => TargetGun.BlastRadius = FiresShells ? value.Clamp( MinBlastRadius, MaxBlastRadius ) : 0;
	}

	protected float ShellSpeedSetting
	{
		get => TargetGun.ShellSpeed / Units.InchesPerMeter;
		set => TargetGun.ShellSpeed = value.Clamp( MinShellSpeed, MaxShellSpeed ) * Units.InchesPerMeter;
	}

	protected float ArmorDamageSetting
	{
		get => TargetGun.PiercingDamage;
		set => TargetGun.PiercingDamage = value.Clamp( 0, MaxArmorDamage );
	}

	protected float TraverseSpeedSetting
	{
		get => TargetGun.Turret.TraverseSpeed;
		set => TargetGun.Turret.TraverseSpeed = value.Clamp( MinTraverseSpeed, MaxTraverseSpeed );
	}

	protected float ElevationSpeedSetting
	{
		get => TargetGun.Turret.ElevationSpeed;
		set => TargetGun.Turret.ElevationSpeed = value.Clamp( MinTraverseSpeed, MaxTraverseSpeed );
	}

	/// <summary>
	/// Adds the settings of each gun to a vehicle that has just been built, in the order of the guns' seats. From the fourth gun on, the
	/// guns share the third type.
	/// </summary>
	internal static void AddTo( GameObject root )
	{
		var guns = root.Components.GetAll<VehicleGun>( FindMode.EverythingInSelf ).ToArray();
		for ( var i = 0; i < guns.Length; i++ )
		{
			VehicleGunSettings settings = i switch
			{
				0 => root.AddComponent<VehicleFirstGunSettings>(),
				1 => root.AddComponent<VehicleSecondGunSettings>(),
				_ => root.AddComponent<VehicleThirdGunSettings>()
			};
			settings.TargetGun = guns[i];
			settings.IsMainGun = guns[i].Turret.Guns[0] == guns[i];
			settings.FiresShells = guns[i].BlastRadius > 0;
		}
	}
}
