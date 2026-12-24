using System;

namespace Source1;

/// <summary>
/// "Render lights" of CS:GO's branch of Source: a dynamic light at each particle. A light's color is picked for each channel between two
/// colors, its brightness is 2 to the exponent, and its radius is picked between two sizes. After its particle ends, the light fades out
/// over <see cref="Lifetime"/>.
/// </summary>
[Title( "Source Particle Lights" )]
[Category( "Source 1" )]
public sealed class SourceParticleLights : Component
{
	/// <summary>The most lights that one effect has.</summary>
	const int Most = 4;
	/// <summary>One end of the range that a light's color is picked from.</summary>
	[Property] public Color Primary { get; set; } = Color.White;
	/// <summary>The other end of the range that a light's color is picked from.</summary>
	[Property] public Color Secondary { get; set; } = Color.White;
	/// <summary>The power of two that gives a light's brightness.</summary>
	[Property] public int Exponent { get; set; }
	/// <summary>The smallest and the largest radius of a light, in inches.</summary>
	[Property] public Vector2 Radius { get; set; } = new( 100, 100 );
	/// <summary>How long a light takes to fade out after its particle has ended, in seconds.</summary>
	[Property] public float Lifetime { get; set; }
	/// <summary>
	/// The engine's brightness for each unit of Source's. At an eighth, an exponent of 5 gives a brightness of 4, as the mount's other
	/// explosions have.
	/// </summary>
	[Property] public float Scale { get; set; } = 1 / 8f;
	readonly PointLight[] _lights = new PointLight[Most];
	readonly Color[] _colors = new Color[Most];
	/// <summary>Whether a particle holds each light. The others are fading, or off.</summary>
	readonly bool[] _held = new bool[Most];
	/// <summary>How long each light has been without a particle.</summary>
	readonly TimeSince[] _released = new TimeSince[Most];
	ParticleEffect _effect;

	protected override void OnEnabled() => _effect = GetComponent<ParticleEffect>();

	protected override void OnDisabled()
	{
		for ( var i = 0; i < Most; i++ )
		{
			if ( _lights[i].IsValid() ) _lights[i].DestroyGameObject();
			(_lights[i], _held[i]) = (null, false);
		}
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || !_effect.IsValid() ) return;
		var i = 0;
		foreach ( var particle in _effect.Particles )
		{
			if ( i >= Most ) break;
			var light = Light( i );
			if ( !_held[i] ) Pick( i, particle );
			_held[i] = true;
			light.Enabled = true;
			light.WorldPosition = particle.Position;
			light.LightColor = _colors[i];
			i++;
		}
		// No particle holds the rest of the lights, so they fade.
		for ( ; i < Most; i++ )
		{
			if ( !_lights[i].IsValid() || !_lights[i].Enabled ) continue;
			if ( _held[i] ) (_held[i], _released[i]) = (false, 0);
			var left = Lifetime > 0 ? 1 - _released[i] / Lifetime : 0;
			_lights[i].Enabled = left > 0;
			_lights[i].LightColor = _colors[i] * Math.Max( left, 0 );
		}
	}

	/// <summary>One of the lights, which is made the first time.</summary>
	PointLight Light( int index )
	{
		if ( _lights[index].IsValid() ) return _lights[index];
		var go = new GameObject( GameObject, true, "Light" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var light = go.AddComponent<PointLight>();
		light.Shadows = false;
		return _lights[index] = light;
	}

	/// <summary>Picks a light's color and radius for a particle.</summary>
	void Pick( int index, Particle particle )
	{
		float Channel( float a, float b, int seed ) =>
			float.Lerp( MathF.Min( a, b ), MathF.Max( a, b ), particle.Rand( 7100 + seed ) );
		var color = new Color(
			Channel( Primary.r, Secondary.r, 0 ),
			Channel( Primary.g, Secondary.g, 1 ),
			Channel( Primary.b, Secondary.b, 2 ) );
		_colors[index] = color * (MathF.Pow( 2, Exponent ) * Scale);
		_lights[index].Radius = float.Lerp( Radius.x, Radius.y, particle.Rand( 7103 ) );
	}
}
