using System;

namespace Source1.Mcv;

/// <summary>Plays flinches for the part of the body that was hit, on top of whatever the zombie is doing.</summary>
[Hide]
public sealed class ZombieFlinch : ZombieBehaviour
{
	string[] _clips = [];
	TimeUntil _nextFlinch;

	public override IEnumerable<string> GestureChoices => _clips;

	protected override void OnConfigure( Model model, ModelSequences sequences ) =>
		_clips = sequences.All.Where( s => s.Delta && s.Name.StartsWith( "flinch_", StringComparison.OrdinalIgnoreCase )
			&& model.AnimationClips().ContainsKey( s.Name ) ).Select( s => s.Name ).ToArray();

	/// <summary>At most four times per second.</summary>
	internal void PlayFlinch( Component.IDamageable.DamageEvent damage )
	{
		if ( _nextFlinch > 0 ) return;
		var region = Characters.GetFlinchRegion( damage.DamageInfo );
		var clip = $"flinch_{region}";
		// Head, chest and stomach have a clip for each side that they can be hit from.
		if ( !region.Contains( '_' ) && damage.Instigator is { IsValid: true } attacker )
		{
			var from = WorldRotation.Inverse * (attacker.WorldPosition - WorldPosition).WithZ( 0 ).Normal;
			var side = from.x > 0.7f ? ""
				: from.x < -0.7f ? "_rear"
				: from.y > 0 ? "_left"
				: "_right";
			clip += side;
		}
		if ( !_clips.Contains( clip, StringComparer.OrdinalIgnoreCase ) ) return;
		_nextFlinch = 0.25f;
		PlayGesture( _clips.First( name => name.Equals( clip, StringComparison.OrdinalIgnoreCase ) ) );
	}
}
