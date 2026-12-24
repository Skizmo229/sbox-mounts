namespace Source1.Mcv;

/// <summary>A grenade that has left the hand, with the fuse and the skin that its script gives it.</summary>
public abstract class Thrown : Css.Grenade
{
	/// <summary>Seconds from the throw until it goes off.</summary>
	internal float Fuse { get; set; } = 4;
	[Sync( SyncFlags.FromHost )] public int Skin { get; set; }
	protected override float Lifetime => Fuse;
	protected override string BounceSound => "HEGrenade.Bounce";
	/// <summary>The model that has been given its skin.</summary>
	Model _dressed;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Give( GameObject, Weapon );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model || model == _dressed ) return;
		_dressed = model;
		ScriptWeapon.DressSkin( Renderer, Skin );
	}
}
