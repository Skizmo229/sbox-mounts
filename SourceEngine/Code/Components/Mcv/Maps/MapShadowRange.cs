using System.Globalization;

namespace Source1;

/// <summary>
/// Limits how far from the viewer the sun's live shadows are drawn. The engine draws them up to 20000 inches away, where the map's baked
/// light has them too. The engine's setting for it is global, so the player's own value is put back once no map needs the limit.
/// </summary>
[Title( "Source Map Shadow Range" ), Category( "Source Engine" )]
public sealed class MapShadowRange : Component
{
	const string DistanceSetting = "r.shadows.csm.distance";

	/// <summary>How far from the viewer the sun's live shadows are drawn, in inches.</summary>
	[Property] public float Distance { get; set; } = 6000;

	static readonly HashSet<MapShadowRange> _active = [];
	/// <summary>The player's value, or null while the setting isn't limited.</summary>
	static string _originalValue;
	/// <summary>To notice whether the player has changed the setting since.</summary>
	static string _appliedValue;

	protected override void OnEnabled()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		_active.RemoveWhere( map => !map.IsValid() );
		_active.Add( this );
		if ( _originalValue is not null ) return;
		var value = ConsoleSystem.GetValue( DistanceSetting );
		// A shorter distance that the player has set stays
		if ( !float.TryParse( value, NumberStyles.Float, CultureInfo.InvariantCulture, out var distance ) || distance <= Distance ) return;
		_originalValue = value;
		ConsoleSystem.SetValue( DistanceSetting, Distance );
		_appliedValue = ConsoleSystem.GetValue( DistanceSetting );
	}

	protected override void OnDisabled()
	{
		if ( !_active.Remove( this ) || _active.Count > 0 || _originalValue is null ) return;
		if ( ConsoleSystem.GetValue( DistanceSetting ) == _appliedValue ) ConsoleSystem.SetValue( DistanceSetting, _originalValue );
		_originalValue = _appliedValue = null;
	}
}
