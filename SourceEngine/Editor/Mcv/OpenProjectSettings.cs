using Editor;
using Sandbox;
using System.Collections.Generic;
using System.Reflection;

namespace Source1.Mcv;

/// <summary>
/// Makes the mount's settings work while it is the project that's open in the editor. The engine gives its console the settings of the mounts
/// in its own folder but leaves out the open one's, and the settings page then shows them without being able to change them.
/// </summary>
static class OpenProjectSettings
{
	const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
	static RealTimeUntil _next;
	static bool _failed;

	[EditorEvent.Frame]
	static void Register()
	{
		if ( _failed || !_next ) return;
		_next = 1;
		// They go away with every change to the code, which makes it a new assembly.
		if ( Sandbox.ConsoleSystem.GetValue( "mcv_objective_flags", null ) is not null || Sandbox.Mounting.Directory.Get( "mcv" ) is not { IsMounted: true } mount ) return;

		var directory = typeof( Sandbox.Mounting.Directory );
		if ( directory.GetField( "_standaloneAssemblies", Hidden )?.GetValue( null ) is HashSet<Assembly> known && directory.GetMethod( "UpdateConsoleMembers", Hidden ) is { } update
			&& known.Add( mount.GetType().Assembly ) )
			update.Invoke( null, [mount.GetType().Assembly] );
		else
		{
			_failed = true;
			Log.Warning( "The settings of the open mount can't be changed in this version of s&box." );
		}
	}
}
