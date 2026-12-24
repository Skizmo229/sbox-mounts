using System;

namespace Source1.Mcv;

/// <summary>Makes a new zombie climb out of the ground.</summary>
[Hide]
public sealed class ZombieRise : ZombieBehaviour
{
	/// <summary>Whether the zombie has already climbed out, so that a saved one doesn't do it again.</summary>
	[Property] public bool Up { get; set; }
	/// <summary>Whether the zombie is climbing out now.</summary>
	[Sync( SyncFlags.FromHost )] bool Rising { get; set; }
	// The clip of climbing out, and its length in seconds.
	string _clip;
	float _length;
	TimeSince _began;

	internal override bool CanStagger => !Rising;
	internal override bool HoldsArms => Rising;
	public override string Animation => Rising ? _clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_clip, false)];

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = sequences.FindActivity( "ACT_SPAWN" );
		_length = Duration( _clip, 0 );
	}

	public override bool Think( GameObject target )
	{
		if ( !Up )
		{
			Up = true;
			Rising = _clip is not null;
			_began = 0;
		}
		else if ( Rising && _began >= _length ) Rising = false;
		if ( Rising ) Zombie.Halt();
		return Rising;
	}
}
