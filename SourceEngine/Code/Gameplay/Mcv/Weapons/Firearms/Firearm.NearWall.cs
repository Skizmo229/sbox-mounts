namespace Source1.Mcv;

/// <summary>Drawing the gun in when a wall is close in front of it.</summary>
public partial class Firearm
{
	/// <summary>Whether the gun is drawn in, so that it doesn't poke through a wall in front of the holder.</summary>
	bool _nearWall;
	TimeUntil _nextWallCheck;

	void UpdateNearWall( WeaponScriptData script )
	{
		if ( _nextWallCheck > 0 ) return;
		_nextWallCheck = 0.1f;
		var nearWall = false;
		if ( script.NearWallDistance > 0 && AimFraction <= 0 && !BipodDown && !IsReloading && !IsDeploying && !IsBusy
			&& Owner.Mode is Sandbox.Movement.MoveModeWalk && FindClip( "ACT_VM_NEARWALL" ) is not null )
		{
			var ahead = Scene.Trace.Ray( Owner.EyeTransform.ForwardRay, script.NearWallDistance )
				.IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( TraceTags.NonGround ).Run();
			nearWall = ahead.Hit && !Npcs.IsCharacter( ahead.GameObject );
		}
		if ( nearWall == _nearWall ) return;
		_nearWall = nearWall;
		_nextWallCheck = 0.2f;
		if ( IsReloading || IsBusy ) return;
		if ( FindClip( nearWall ? "ACT_VM_IDLETONEARWALL" : "ACT_VM_NEARWALLTOIDLE" ) is { } clip )
			(WeaponModel as ViewModel)?.OnThrow( clip );
	}
}
