using System.Globalization;

namespace Source1;

/// <summary>
/// Draws the sun's shadows only so far from the viewer. The engine goes on for 20000 units, over a whole map and all that stands on it, where
/// the light that was baked with the map has them already. The engine has one setting for that, so it's put back once no map needs it.
/// </summary>
[Title( "Source Map Shadow Range" ), Category( "Source Engine" )]
public sealed class MapShadowRange : Component
{
	const string Setting = "r.shadows.csm.distance";

	[Property] public float Distance { get; set; } = 6000;

	static readonly HashSet<MapShadowRange> _maps = [];
	static string _before, _ours;

	protected override void OnEnabled()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		_maps.RemoveWhere( map => !map.IsValid() );
		_maps.Add( this );
		// A player may have set less.
		if ( _before is not null || !float.TryParse( ConsoleSystem.GetValue( Setting ), NumberStyles.Float, CultureInfo.InvariantCulture, out var distance ) || distance <= Distance ) return;
		_before = ConsoleSystem.GetValue( Setting );
		ConsoleSystem.SetValue( Setting, Distance );
		_ours = ConsoleSystem.GetValue( Setting );
	}

	protected override void OnDisabled()
	{
		if ( !_maps.Remove( this ) || _maps.Count > 0 || _before is null ) return;
		// Someone who changed it since keeps what they chose.
		if ( ConsoleSystem.GetValue( Setting ) == _ours ) ConsoleSystem.SetValue( Setting, _before );
		_before = _ours = null;
	}
}
