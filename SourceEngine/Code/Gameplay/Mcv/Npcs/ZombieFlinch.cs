using System;

namespace Source1.Mcv;

/// <summary>Makes a zombie twitch where it was hit, on top of whatever it is doing.</summary>
[Hide]
public sealed class ZombieFlinch : ZombieBehaviour
{
	/// <summary>The names of the model's flinch clips.</summary>
	string[] _clips = [];
	TimeUntil _next;

	public override IEnumerable<string> GestureChoices => _clips;

	protected override void OnConfigure( Model model, ModelSequences sequences ) =>
		_clips = sequences.All.Where( s => s.Delta && s.Name.StartsWith( "flinch_", StringComparison.OrdinalIgnoreCase )
			&& model.AnimationClips().ContainsKey( s.Name ) ).Select( s => s.Name ).ToArray();

	/// <summary>Plays the twitch for a hit, at most four times a second.</summary>
	internal void Flinch( Component.IDamageable.DamageEvent damage )
	{
		if ( _next > 0 ) return;
		var part = Characters.HitPart( damage.DamageInfo );
		var clip = $"flinch_{part}";
		// The head, the chest and the stomach have a clip for each side that they can be hit from.
		if ( !part.Contains( '_' ) && damage.Instigator is { IsValid: true } attacker )
		{
			var from = WorldRotation.Inverse * (attacker.WorldPosition - WorldPosition).WithZ( 0 ).Normal;
			var side = from.x > 0.7f ? ""
				: from.x < -0.7f ? "_rear"
				: from.y > 0 ? "_left"
				: "_right";
			clip += side;
		}
		if ( !_clips.Contains( clip, StringComparer.OrdinalIgnoreCase ) ) return;
		_next = 0.25f;
		PlayGesture( _clips.First( name => name.Equals( clip, StringComparison.OrdinalIgnoreCase ) ) );
	}
}
