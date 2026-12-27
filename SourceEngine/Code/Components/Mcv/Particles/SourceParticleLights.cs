using System;

namespace Source1;

/// <summary>
/// "Render lights" of CS:GO's branch of Source: a dynamic light at each particle, with a color and a radius from two ranges. When the
/// particle ends, its light fades out.
/// </summary>
[Title( "Source Particle Lights" )]
[Category( "Source 1" )]
public sealed class SourceParticleLights : Component
{
	const int MaxLights = 4;

	/// <summary>One end of the range of colors. Each channel is picked by itself.</summary>
	[Property] public Color PrimaryColor { get; set; } = Color.White;
	/// <summary>The other end of the range of colors.</summary>
	[Property] public Color SecondaryColor { get; set; } = Color.White;
	/// <summary>The brightness is 2 to this power.</summary>
	[Property] public int Exponent { get; set; }
	/// <summary>Smallest and largest radius, in inches.</summary>
	[Property] public Vector2 Radius { get; set; } = new( 100, 100 );
	/// <summary>In seconds, after the particle has ended.</summary>
	[Property] public float FadeOutDuration { get; set; }
	/// <summary>Engine brightness per unit of Source's. At 1/8 an exponent of 5 is as bright as this mount's other explosions.</summary>
	[Property] public float BrightnessScale { get; set; } = 1 / 8f;

	struct LightSlot
	{
		internal PointLight Light;
		internal Color Color;
		/// <summary>Whether a particle holds the light.</summary>
		internal bool IsInUse;
		internal TimeSince SinceReleased;
	}

	readonly LightSlot[] _slots = new LightSlot[MaxLights];
	ParticleEffect _effect;

	protected override void OnEnabled() => _effect = GetComponent<ParticleEffect>();

	protected override void OnDisabled()
	{
		foreach ( ref var slot in _slots.AsSpan() )
		{
			if ( slot.Light.IsValid() ) slot.Light.DestroyGameObject();
			(slot.Light, slot.IsInUse) = (null, false);
		}
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || !_effect.IsValid() ) return;
		var i = 0;
		foreach ( var particle in _effect.Particles )
		{
			if ( i >= MaxLights ) break;
			ref var slot = ref _slots[i++];
			if ( !slot.Light.IsValid() ) slot.Light = CreateLight();
			if ( !slot.IsInUse ) PickColorAndRadius( ref slot, particle );
			slot.IsInUse = true;
			slot.Light.Enabled = true;
			slot.Light.WorldPosition = particle.Position;
			slot.Light.LightColor = slot.Color;
		}
		// The rest of the lights have lost their particle, so they fade
		for ( ; i < MaxLights; i++ )
		{
			ref var slot = ref _slots[i];
			if ( !slot.Light.IsValid() || !slot.Light.Enabled ) continue;
			if ( slot.IsInUse ) (slot.IsInUse, slot.SinceReleased) = (false, 0);
			var remaining = FadeOutDuration > 0 ? 1 - slot.SinceReleased / FadeOutDuration : 0;
			slot.Light.Enabled = remaining > 0;
			slot.Light.LightColor = slot.Color * Math.Max( remaining, 0 );
		}
	}

	PointLight CreateLight()
	{
		var go = new GameObject( GameObject, true, "Light" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var light = go.AddComponent<PointLight>();
		light.Shadows = false;
		return light;
	}

	void PickColorAndRadius( ref LightSlot slot, Particle particle )
	{
		float Channel( float a, float b, int seed ) =>
			float.Lerp( MathF.Min( a, b ), MathF.Max( a, b ), particle.Rand( 7100 + seed ) );
		var color = new Color(
			Channel( PrimaryColor.r, SecondaryColor.r, 0 ),
			Channel( PrimaryColor.g, SecondaryColor.g, 1 ),
			Channel( PrimaryColor.b, SecondaryColor.b, 2 ) );
		slot.Color = color * (MathF.Pow( 2, Exponent ) * BrightnessScale);
		slot.Light.Radius = float.Lerp( Radius.x, Radius.y, particle.Rand( 7103 ) );
	}
}
