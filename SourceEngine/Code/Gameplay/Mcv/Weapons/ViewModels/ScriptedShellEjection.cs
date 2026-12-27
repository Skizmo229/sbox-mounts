namespace Source1.Mcv;

/// <summary>A casing that a gun ejects, with the bounce, trail and smoke that the gun's script names.</summary>
sealed record ScriptedShellEjection( WeaponScriptData Script, string Attachment ) : ShellEjection( Script.Shell, Attachment )
{
	public override void Eject( GameObject port, Rotation eye, Vector3 inherited, string mount, ViewModel view = null )
	{
		var position = view?.DrawnPosition( port ) ?? port.WorldPosition;
		var forward = port.WorldRotation.Forward;
		var direction = view?.DrawnDirection( forward ) ?? forward;
		var shell = WeaponEffects.EjectScriptedBrass( Model, position, direction, eye, mount, Script.ShellBounce );
		if ( Script.ShellTrail is not null ) MountedEffects.Attach( Script.ShellTrail, shell, mount );
		if ( Script.ShellSmoke is not null ) MountedEffects.Attach( Script.ShellSmoke, view?.EffectAnchor( port ) ?? port, mount );
	}
}
