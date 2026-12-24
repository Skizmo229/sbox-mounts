using Editor;
using Sandbox;
using System.Collections.Generic;
using System.Reflection;

namespace Source1.Mcv;

/// <summary>
/// Makes the mount's console settings work while this project is open in the editor. The engine only registers the settings of mounts that
/// are installed in its own folder. Without this, the settings page shows the open project's settings but can't change them.
/// </summary>
static class OpenProjectSettings
{
	const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
	static RealTimeUntil _nextCheck;
	static bool _failed;

	[EditorEvent.Frame]
	static void Register()
	{
		if ( _failed || !_nextCheck ) return;
		_nextCheck = 1;
		// Every change to the code makes a new assembly, and the settings of the old one go away. So this keeps checking for one of them.
		var isRegistered = Sandbox.ConsoleSystem.GetValue( "mcv_objective_flags", null ) is not null;
		if ( isRegistered || Sandbox.Mounting.Directory.Get( "mcv" ) is not { IsMounted: true } mount ) return;

		var directory = typeof( Sandbox.Mounting.Directory );
		var assembly = mount.GetType().Assembly;
		if ( directory.GetField( "_standaloneAssemblies", Hidden )?.GetValue( null ) is HashSet<Assembly> known
			&& directory.GetMethod( "UpdateConsoleMembers", Hidden ) is { } update
			&& known.Add( assembly ) )
			update.Invoke( null, [assembly] );
		else
		{
			_failed = true;
			Log.Warning( "The settings of the open mount can't be changed in this version of s&box." );
		}
	}
}
