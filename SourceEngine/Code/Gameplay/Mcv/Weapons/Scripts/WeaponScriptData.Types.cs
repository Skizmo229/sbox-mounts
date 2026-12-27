namespace Source1.Mcv;

/// <summary>Values that go together in a weapon's script.</summary>
public sealed partial class WeaponScriptData
{
	/// <summary>How a shot shakes the view.</summary>
	/// <param name="Amplitude">0 for a weapon that doesn't.</param>
	/// <param name="Frequency">Shakes per second.</param>
	/// <param name="Duration">In seconds.</param>
	public readonly record struct ViewShake( float Amplitude, float Frequency, float Duration )
	{
		/// <summary>Sets the shake of a weapon's next shots, unless the script has none.</summary>
		internal void ApplyTo( Weapon weapon )
		{
			if ( Amplitude > 0 ) (weapon.ShakeAmplitude, weapon.ShakeFrequency, weapon.ShakeDuration) = this;
		}
	}

	/// <summary>How a gun overheats. Heat goes from 0 to 1.</summary>
	/// <param name="HeatPerShot">0 for a gun that doesn't.</param>
	/// <param name="Duration">Seconds for which the gun can't fire once its heat has reached 1.</param>
	/// <param name="CoolingPerSecond">While the gun doesn't fire.</param>
	public readonly record struct OverheatSettings( float HeatPerShot, float Duration, float CoolingPerSecond );

	/// <summary>The materials that scripts have penetration values for. Their names are part of the script's keys.</summary>
	public enum Materials { Metal, Glass, Concrete, Wood, Other }

	/// <summary>How a gun's bullets go through a material.</summary>
	/// <param name="MaxThickness">In inches.</param>
	/// <param name="DamageDivisor">What a bullet's damage is divided by on the way through.</param>
	public readonly record struct MaterialPenetration( float MaxThickness, float DamageDivisor );
}
