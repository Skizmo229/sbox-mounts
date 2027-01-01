using System;

namespace Source1;

/// <summary>
/// Mixes the light around an effect into the color of its particles, so that smoke is dark by night. Does nothing until <see cref="Apply"/>
/// gets the light, which a map knows for the effects that it places.
/// </summary>
public sealed class SourceParticleWorldTint : Component
{
	/// <summary>What a particle's color turns into, in the order of Source's numbers.</summary>
	public enum BlendMode
	{
		/// <summary>The light's own color.</summary>
		Replace,
		Overlay,
		/// <summary>The darker of both, for each channel.</summary>
		Darken,
		/// <summary>The brighter of both, for each channel.</summary>
		Lighten,
		Multiply
	}

	/// <summary>How far the color moves toward the blended one, from 0 to 1.</summary>
	[Property] public float Amount { get; set; }
	[Property] public BlendMode Mode { get; set; }
	/// <summary>The darkest that the light counts as.</summary>
	[Property] public Color Minimum { get; set; } = Color.Black;
	/// <summary>The brightest that the light counts as.</summary>
	[Property] public Color Maximum { get; set; } = Color.White;
	/// <summary>Makes the light brighter, after the two limits.</summary>
	[Property] public float Amplification { get; set; } = 1;
	/// <summary>Whether the effect's colors have gone through <see cref="SourceParticleMath.SpriteCardTint"/>.</summary>
	[Property] public bool IsConverted { get; set; }

	bool _isApplied;

	/// <summary>Colors all particles that are emitted from now on. Only works once.</summary>
	/// <param name="light">Up to 1, and not converted for the screen.</param>
	public void Apply( Color light )
	{
		if ( _isApplied || GetComponent<ParticleEffect>( true ) is not { } effect ) return;
		_isApplied = true;
		var gradient = effect.Gradient;
		gradient.ConstantValue = Tint( gradient.ConstantValue, light );
		gradient.ConstantA = Tint( gradient.ConstantA, light );
		gradient.ConstantB = Tint( gradient.ConstantB, light );
		if ( gradient.Type == ParticleGradient.ValueType.Gradient )
			gradient.GradientA = gradient.GradientA.WithFrames( [.. gradient.GradientA.Colors.Select( frame =>
				new Gradient.ColorFrame( frame.Time, Tint( frame.Value, light ) ) )] );
		effect.Gradient = gradient;
	}

	Color Tint( Color color, Color light )
	{
		// Source mixes the two before it converts the color
		const float undo = 1 / 2.2f;
		if ( IsConverted )
			color = new Color( MathF.Pow( color.r, undo ), MathF.Pow( color.g, undo ), MathF.Pow( color.b, undo ), color.a );
		var tinted = new Color( Channel( color.r, light.r, Minimum.r, Maximum.r ), Channel( color.g, light.g, Minimum.g, Maximum.g ),
			Channel( color.b, light.b, Minimum.b, Maximum.b ), color.a );
		return IsConverted ? SourceParticleMath.SpriteCardTint( tinted ) : tinted;
	}

	float Channel( float color, float light, float minimum, float maximum )
	{
		light = Math.Max( minimum, Math.Min( light, maximum ) ) * Amplification;
		var blended = Mode switch
		{
			BlendMode.Overlay => light < 0.5f ? 2 * color * light : 1 - 2 * (1 - color) * (1 - light),
			BlendMode.Darken => Math.Min( color, light ),
			BlendMode.Lighten => Math.Max( color, light ),
			BlendMode.Multiply => color * light,
			_ => light
		};
		return Math.Min( color + (blended - color) * Amount, 1 );
	}
}
