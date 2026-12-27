namespace Source1.Mcv;

/// <summary>Base of everything that <see cref="GrenadeWeapon"/> throws, except for the Molotov.</summary>
public abstract class ThrownGrenade : Css.Grenade
{
	/// <summary>Seconds from the throw until it goes off.</summary>
	internal float Fuse { get; set; } = 4;
	/// <summary>The number of the model's skin. Smoke grenades have one for each color.</summary>
	[Sync( SyncFlags.FromHost )] public int Skin { get; set; }
	protected override float Lifetime => Fuse;
	protected override string BounceSound => "HEGrenade.Bounce";
	Model _dressedModel;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Attach( GameObject, Weapon );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model || model == _dressedModel ) return;
		_dressedModel = model;
		WeaponScriptData.ApplySkin( Renderer, Skin );
	}
}
