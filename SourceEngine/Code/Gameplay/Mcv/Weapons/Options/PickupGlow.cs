namespace Source1.Mcv;

/// <summary>The glow on the ground below a floating weapon, made of a flat sprite and a light. Only on this machine.</summary>
sealed class PickupGlow
{
	/// <summary>A warm light, like the lamps on the game's maps.</summary>
	static readonly Color GlowColor = new( 1, 0.85f, 0.55f );

	GameObject _object;
	SpriteRenderer _sprite;
	PointLight _light;

	/// <param name="strength">Brightness, from 0 to 1.</param>
	internal void Show( Vector3 ground, float strength )
	{
		if ( !_object.IsValid() ) Create();
		if ( !_object.IsValid() ) return;
		_object.WorldPosition = ground + Vector3.Up * 0.5f;
		if ( _sprite.IsValid() ) _sprite.Color = (GlowColor * 1.5f).WithAlpha( strength );
		if ( _light.IsValid() ) _light.LightColor = GlowColor * (1.5f * strength);
	}

	internal void Remove()
	{
		if ( _object.IsValid() ) _object.Destroy();
		_object = null;
	}

	void Create()
	{
		_object = new GameObject( true, "MCV pickup glow" ) { NetworkMode = NetworkMode.Never };
		_object.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		_object.WorldRotation = Rotation.LookAt( Vector3.Up );
		_sprite = MountedEffects.AddSprite( _object, "sprites/light_glow02_add", McvMount.Ident, useViewModelLayer: false );
		if ( _sprite.IsValid() )
		{
			_sprite.Billboard = SpriteRenderer.BillboardMode.None;
			_sprite.Size = 48;
		}
		var light = new GameObject( _object, true, "light" ) { NetworkMode = NetworkMode.Never, LocalPosition = Vector3.Up * 6 };
		_light = light.AddComponent<PointLight>();
		_light.Radius = 80;
		_light.Shadows = false;
	}
}
