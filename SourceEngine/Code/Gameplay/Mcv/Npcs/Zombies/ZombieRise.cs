using System;

namespace Source1.Mcv;

/// <summary>Makes a new zombie climb out of the ground.</summary>
[Hide]
public sealed class ZombieRise : ZombieBehaviour
{
	/// <summary>Whether the zombie has already climbed out. Stored so that a saved zombie doesn't do it again.</summary>
	[Property] public bool HasRisen { get; set; }
	[Sync( SyncFlags.FromHost )] bool IsRising { get; set; }
	string _clip;
	float _clipDuration;
	TimeSince _sinceStart;

	internal override bool CanStagger => !IsRising;
	internal override bool KeepsArmsBusy => IsRising;
	public override string Animation => IsRising ? _clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_clip, false)];

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = sequences.FindActivity( "ACT_SPAWN" );
		_clipDuration = Duration( _clip, 0 );
	}

	public override bool Think( GameObject target )
	{
		if ( !HasRisen )
		{
			HasRisen = true;
			IsRising = _clip is not null;
			_sinceStart = 0;
		}
		else if ( IsRising && _sinceStart >= _clipDuration ) IsRising = false;
		if ( IsRising ) Zombie.Halt();
		return IsRising;
	}
}
