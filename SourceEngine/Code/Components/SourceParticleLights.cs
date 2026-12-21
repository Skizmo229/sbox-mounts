using System;

namespace Source1;

/// <summary>
/// CS:GO's branch's "Render lights": a dynamic light at each particle, its color picked per channel between two colors, as bright as
/// 2 to the exponent, its radius between two sizes. Each light outlives its particle by its lifetime. Read from MCV's client.dll.
/// </summary>
[Title( "Source Particle Lights" )]
[Category( "Source 1" )]
public sealed class SourceParticleLights : Component
{
	const int Most = 4;
	[Property] public Color Primary { get; set; } = Color.White;
	[Property] public Color Secondary { get; set; } = Color.White;
	[Property] public int Exponent { get; set; }
	[Property] public Vector2 Radius { get; set; } = new( 100, 100 );
	[Property] public float Lifetime { get; set; }
	/// <summary>Light per unit of Source's light value: 2 to the 5th gives the 4 of the mount's other blasts.</summary>
	[Property] public float Scale { get; set; } = 1 / 8f;
	readonly PointLight[] _lights = new PointLight[Most];
	readonly Color[] _colors = new Color[Most];
	readonly bool[] _held = new bool[Most];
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
		// No particle holds these any more: they last out their lifetime, fading.
		for ( ; i < Most; i++ )
		{
			if ( !_lights[i].IsValid() || !_lights[i].Enabled ) continue;
			if ( _held[i] ) (_held[i], _released[i]) = (false, 0);
			var left = Lifetime > 0 ? 1 - _released[i] / Lifetime : 0;
			_lights[i].Enabled = left > 0;
			_lights[i].LightColor = _colors[i] * Math.Max( left, 0 );
		}
	}

	PointLight Light( int index )
	{
		if ( _lights[index].IsValid() ) return _lights[index];
		var go = new GameObject( GameObject, true, "Light" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var light = go.AddComponent<PointLight>();
		light.Shadows = false;
		return _lights[index] = light;
	}

	void Pick( int index, Particle particle )
	{
		float Channel( float a, float b, int seed ) => float.Lerp( MathF.Min( a, b ), MathF.Max( a, b ), particle.Rand( 7100 + seed ) );
		var color = new Color( Channel( Primary.r, Secondary.r, 0 ), Channel( Primary.g, Secondary.g, 1 ), Channel( Primary.b, Secondary.b, 2 ) );
		_colors[index] = color * (MathF.Pow( 2, Exponent ) * Scale);
		_lights[index].Radius = float.Lerp( Radius.x, Radius.y, particle.Rand( 7103 ) );
	}
}
