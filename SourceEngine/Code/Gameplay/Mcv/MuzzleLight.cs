using System;

namespace Source1.Mcv;

/// <summary>The light a gun's flash throws on whatever it points at: a picture of one, projected from the muzzle.</summary>
sealed class MuzzleLight
{
	/// <summary>Brightness and field of view are ranges, picked from anew by each flash. Times are in seconds.</summary>
	public sealed record Settings
	{
		public string Texture { get; init; }
		public Vector2 Brightness { get; init; }
		public Vector2 FieldOfView { get; init; }
		public float FadeIn { get; init; }
		public float Duration { get; init; }
		public float FadeOut { get; init; }
		public float Distance { get; init; }
	}

	SpotLight _light;
	float _brightness;
	TimeSince _lit;
	TimeUntil _ends;

	/// <summary>Lights up, or stays lit for another shot.</summary>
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
			if ( Sandbox.Mounting.Directory.Get( mount ) is SourceGameMount source && source.GetByPath( $"mount://{mount}/materials/{settings.Texture}.vtf.vtex" ) is not null )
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
