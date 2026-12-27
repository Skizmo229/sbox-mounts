namespace Source1.Mcv;

/// <summary>The stake at the far end of a mine's wire.</summary>
[Hide]
public sealed class MineStake : Projectile
{
	/// <summary>Height of the stake's origin above the ground. Its model extends upward, so it is placed upside down.</summary>
	internal const float Height = 6;
	internal Vector3 WireAnchor =>
		(Renderer.IsValid() ? Renderer.GetAttachment( "wire_start" )?.Position : null) ?? WorldPosition + Vector3.Down * 1.25f;
	/// <summary>The model whose parts have been set. It is the same as the mine's, with the mine hidden.</summary>
	Model _dressedModel;

	protected override void OnStart()
	{
		base.OnStart();
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( "Mine.PutStick", MountName ) is { } sound ) Sound.Play( sound, WorldPosition );
	}

	protected override Vector3 VisualLaunchOrigin() => WorldPosition;
	protected override void OnFixedUpdate() { }

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model || model == _dressedModel ) return;
		_dressedModel = model;
		Renderer.SetBodyGroup( "mine", 2 );
		Renderer.SetBodyGroup( "stick", 0 );
	}
}
