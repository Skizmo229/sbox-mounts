namespace Source1.Mcv;

// How the game's view models are read.
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The walking and the running layer both hold the hands with IK. If the two holds add up, the hands turn twice as far in every draw
	/// and reload, and all the time on a revolver.
	/// </summary>
	internal override bool HasPlainLayers => true;
}
