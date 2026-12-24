namespace Source1.Mcv;

/// <summary>The stake at the far end of a mine's wire.</summary>
[Hide]
public sealed class MineStake : Projectile
{
	/// <summary>
	/// How far the stake's origin is above the ground, in units. The model points up from its origin, so the stake is planted upside down.
	/// </summary>
	internal const float Height = 6;
	/// <summary>Where the wire is tied to the stake: at the attachment that the model has for it.</summary>
	internal Vector3 Knot =>
		(Renderer.IsValid() ? Renderer.GetAttachment( "wire_start" )?.Position : null) ?? WorldPosition + Vector3.Down * 1.25f;
	/// <summary>The model that has been set to show only the stake. It has the mine in it as well.</summary>
	Model _dressed;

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
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model || model == _dressed ) return;
		_dressed = model;
		Renderer.SetBodyGroup( "mine", 2 );
		Renderer.SetBodyGroup( "stick", 0 );
	}
}
