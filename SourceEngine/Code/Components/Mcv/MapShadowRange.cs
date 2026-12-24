using System.Globalization;

namespace Source1;

/// <summary>
/// Limits how far from the viewer the sun's live shadows are drawn. The engine draws them up to 20000 inches away, over a whole map and
/// everything on it, although the map's baked light already has the shadows out there. The engine has a single console setting for the
/// distance, so the player's own value is put back once no map needs the limit.
/// </summary>
[Title( "Source Map Shadow Range" ), Category( "Source Engine" )]
public sealed class MapShadowRange : Component
{
	const string Setting = "r.shadows.csm.distance";

	/// <summary>How far from the viewer the sun's shadows are drawn, in inches.</summary>
	[Property] public float Distance { get; set; } = 6000;

	/// <summary>The enabled components of this type, which all share the one setting.</summary>
	static readonly HashSet<MapShadowRange> _active = [];
	/// <summary>The setting's value before the first of them changed it, or null while it is unchanged.</summary>
	static string _playersValue;
	/// <summary>The value that the first of them gave the setting.</summary>
	static string _ourValue;

	protected override void OnEnabled()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		_active.RemoveWhere( map => !map.IsValid() );
		_active.Add( this );
		// A player who has set a shorter distance keeps it.
		if ( _playersValue is not null
			|| !float.TryParse( ConsoleSystem.GetValue( Setting ), NumberStyles.Float, CultureInfo.InvariantCulture, out var distance )
			|| distance <= Distance ) return;
		_playersValue = ConsoleSystem.GetValue( Setting );
		ConsoleSystem.SetValue( Setting, Distance );
		_ourValue = ConsoleSystem.GetValue( Setting );
	}

	protected override void OnDisabled()
	{
		if ( !_active.Remove( this ) || _active.Count > 0 || _playersValue is null ) return;
		// A player who has changed the setting since keeps what they chose.
		if ( ConsoleSystem.GetValue( Setting ) == _ourValue ) ConsoleSystem.SetValue( Setting, _playersValue );
		_playersValue = _ourValue = null;
	}
}
