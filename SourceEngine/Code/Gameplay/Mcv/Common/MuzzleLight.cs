using System;

namespace Source1.Mcv;

/// <summary>The light that a gun's muzzle flash throws on whatever the gun points at: a picture projected from the muzzle.</summary>
sealed class MuzzleLight
{
	/// <summary>How a weapon's script describes its light.</summary>
	public sealed record Settings
	{
		/// <summary>Path of the picture that is projected.</summary>
		public string Texture { get; init; }
		/// <summary>The range of brightness. Each flash picks one at random.</summary>
		public Vector2 Brightness { get; init; }
		/// <summary>The range of the light's full angle, in degrees. Each flash picks one at random.</summary>
		public Vector2 FieldOfView { get; init; }
		/// <summary>Seconds until the light has its full brightness.</summary>
		public float FadeIn { get; init; }
		/// <summary>Seconds that it keeps that brightness.</summary>
		public float Duration { get; init; }
		/// <summary>Seconds that it takes to go out.</summary>
		public float FadeOut { get; init; }
		/// <summary>How far the light reaches, in inches.</summary>
		public float Distance { get; init; }
	}

	SpotLight _light;
	/// <summary>The full brightness of the current flash.</summary>
	float _brightness;
	/// <summary>How long the light has been lit without a break.</summary>
	TimeSince _lit;
	/// <summary>When the light starts to go out.</summary>
	TimeUntil _ends;

	/// <summary>Lights up for a shot, or stays lit if the light of the last shot is still there.</summary>
	public void Flash( Scene scene, Settings settings, string mount, Transform muzzle )
	{
		if ( settings is null || Application.IsDedicatedServer ) return;
		if ( !_light.IsValid() )
		{
			var go = new GameObject( scene, true, "MCV muzzle light" ) { NetworkMode = NetworkMode.Never };
			go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_light = go.AddComponent<SpotLight>();
			_light.Attenuation = 0;
			_light.Shadows = false;
			_light.FogMode = Light.FogInfluence.Disabled;
			_light.Radius = settings.Distance;
			if ( Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount source
				&& source.GetByPath( $"mount://{mount}/materials/{settings.Texture}.vtf.vtex" ) is not null )
				_light.Cookie = source.GetSourceTexture( settings.Texture ).GetFrame( 0 );
		}
		var burning = _light.Enabled && _ends > 0;
		if ( !burning ) _lit = 0;
		_ends = settings.FadeIn + settings.Duration;
		_brightness = Game.Random.Float( settings.Brightness.x, settings.Brightness.y );
		_light.ConeOuter = Game.Random.Float( settings.FieldOfView.x, settings.FieldOfView.y ) * 0.5f;
		_light.ConeInner = _light.ConeOuter * 0.8f;
		_light.WorldRotation = muzzle.Rotation * Rotation.FromRoll( Game.Random.Float( 0, 360 ) );
		_light.Enabled = true;
		Update( settings, muzzle );
	}

	/// <summary>Fades the light and keeps it at the muzzle. Called every frame.</summary>
	public void Update( Settings settings, Transform muzzle )
	{
		if ( !_light.IsValid() || !_light.Enabled ) return;
		var strength = settings.FadeIn > 0 ? (_lit / settings.FadeIn).Clamp( 0, 1 ) : 1;
		if ( _ends <= 0 ) strength *= settings.FadeOut > 0 ? (1 + _ends / settings.FadeOut).Clamp( 0, 1 ) : 0;
		_light.Enabled = strength > 0 || _ends > 0;
		_light.LightColor = Color.White * (_brightness * strength);
		_light.WorldPosition = muzzle.Position;
	}

	public void Remove()
	{
		if ( _light.IsValid() ) _light.DestroyGameObject();
		_light = null;
	}
}
