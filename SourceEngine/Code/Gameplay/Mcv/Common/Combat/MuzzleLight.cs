using System;

namespace Source1.Mcv;

/// <summary>The light that a gun's muzzle flash throws on what it points at: a texture projected from the muzzle.</summary>
sealed class MuzzleLight
{
	/// <summary>The light by a weapon's script. Times are in seconds.</summary>
	public sealed record Settings
	{
		public string TexturePath { get; init; }
		/// <summary>Each flash picks one at random.</summary>
		public Vector2 BrightnessRange { get; init; }
		/// <summary>The light's full angle, in degrees. Each flash picks one at random.</summary>
		public Vector2 FieldOfViewRange { get; init; }
		public float FadeInTime { get; init; }
		/// <summary>At full brightness.</summary>
		public float HoldTime { get; init; }
		public float FadeOutTime { get; init; }
		/// <summary>In inches.</summary>
		public float Distance { get; init; }
	}

	SpotLight _light;
	/// <summary>Of the current flash, before it fades.</summary>
	float _brightness;
	/// <summary>Shots that follow each other keep the light on.</summary>
	TimeSince _sinceLit;
	TimeUntil _fadeOutStarts;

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
				&& source.GetByPath( $"mount://{mount}/materials/{settings.TexturePath}.vtf.vtex" ) is not null )
				_light.Cookie = source.GetSourceTexture( settings.TexturePath ).GetFrame( 0 );
		}
		var isLit = _light.Enabled && _fadeOutStarts > 0;
		if ( !isLit ) _sinceLit = 0;
		_fadeOutStarts = settings.FadeInTime + settings.HoldTime;
		_brightness = Game.Random.Float( settings.BrightnessRange.x, settings.BrightnessRange.y );
		_light.ConeOuter = Game.Random.Float( settings.FieldOfViewRange.x, settings.FieldOfViewRange.y ) * 0.5f;
		_light.ConeInner = _light.ConeOuter * 0.8f;
		_light.WorldRotation = muzzle.Rotation * Rotation.FromRoll( Game.Random.Float( 0, 360 ) );
		_light.Enabled = true;
		Update( settings, muzzle );
	}

	/// <summary>Fades the light and keeps it at the muzzle. Runs every frame.</summary>
	public void Update( Settings settings, Transform muzzle )
	{
		if ( !_light.IsValid() || !_light.Enabled ) return;
		var strength = settings.FadeInTime > 0 ? (_sinceLit / settings.FadeInTime).Clamp( 0, 1 ) : 1;
		if ( _fadeOutStarts <= 0 ) strength *= settings.FadeOutTime > 0 ? (1 + _fadeOutStarts / settings.FadeOutTime).Clamp( 0, 1 ) : 0;
		_light.Enabled = strength > 0 || _fadeOutStarts > 0;
		_light.LightColor = Color.White * (_brightness * strength);
		_light.WorldPosition = muzzle.Position;
	}

	public void Remove()
	{
		if ( _light.IsValid() ) _light.DestroyGameObject();
		_light = null;
	}
}
