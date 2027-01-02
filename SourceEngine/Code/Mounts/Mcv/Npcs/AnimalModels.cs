using System;

namespace Source1.Mcv;

// What the game's files of the animals lack. The rooster and the buffalo are only props in the game, and its rats burst.
public sealed partial class MilitaryConflictVietnam
{
	partial void CorrectAnimalSequences( string modelPath, SourceModelSequenceData[] sequences )
	{
		SourceModelSequenceData Find( string name ) => sequences.FirstOrDefault( sequence => sequence.Name == name );
		switch ( System.IO.Path.GetFileName( modelPath )?.ToLowerInvariant() )
		{
			// It starts and ends in the same pose, but isn't marked as one that goes on.
			case "buffalo.mdl":
				if ( Find( "idle" ) is { } idle ) idle.Looping = true;
				break;
			// It moves like the chicken, but its file doesn't say how far each step goes. These are the chicken's, in inches per second.
			case "rooster.mdl":
				if ( Find( "walk01" ) is { } walk ) walk.GroundSpeed = 11.4f;
				if ( Find( "run01" ) is { } run ) run.GroundSpeed = 112.5f;
				break;
		}
	}

	/// <summary>A part of the rat's body that moves by itself: a capsule from one bone to another.</summary>
	/// <param name="Bone">The bone that moves with the part.</param>
	/// <param name="End">The bone where the capsule ends.</param>
	/// <param name="Radius">In inches.</param>
	/// <param name="Mass">In kilograms. They are more than a rat's, because the engine is unsteady with very light things.</param>
	/// <param name="Parent">The bone of the part that it hangs on. Null for the first one.</param>
	/// <param name="Swing">How far it swings from its usual direction, in degrees.</param>
	readonly record struct RatPart( string Bone, string End, float Radius, float Mass, string Parent = null, float Swing = 30 );

	static readonly RatPart[] RatParts =
	[
		new( "pelvis", "spine.001", 1.5f, 1.2f ),
		new( "spine.002", "neck", 1.3f, 1, "pelvis", 25 ),
		new( "head", "neck.001", 0.9f, 0.5f, "spine.002", 35 ),
		new( "backleg.L", "backleg.L.003", 0.5f, 0.25f, "pelvis", 45 ),
		new( "backleg.R", "backleg.R.003", 0.5f, 0.25f, "pelvis", 45 ),
		new( "frontLeg.L.001", "frontLeg.L.004", 0.45f, 0.25f, "spine.002", 45 ),
		new( "frontLeg.R.001", "frontLeg.R.004", 0.45f, 0.25f, "spine.002", 45 ),
		new( "tail.001", "tail.003", 0.4f, 0.2f, "pelvis", 40 ),
		new( "tail.004", "tail.005", 0.4f, 0.15f, "tail.001", 50 )
	];

	partial void AddRatRagdoll( ModelBuilder builder, string modelPath, string[] boneNames, Transform[] bones )
	{
		if ( System.IO.Path.GetFileName( modelPath )?.ToLowerInvariant() is not ("rat.mdl" or "zombie_rat.mdl") ) return;
		Transform PlaceOf( string bone ) => bones[Array.IndexOf( boneNames, bone )];
		if ( RatParts.Any( part => !boneNames.Contains( part.Bone ) || !boneNames.Contains( part.End ) ) ) return;
		var surface = GetSurface( "flesh", modelPath );
		for ( var i = 0; i < RatParts.Length; i++ )
		{
			var part = RatParts[i];
			var place = PlaceOf( part.Bone );
			var end = place.PointToLocal( PlaceOf( part.End ).Position );
			builder.AddBody( part.Mass, surface, part.Bone ).SetBindPose( place ).SetDamping( 0.2f, 3 )
				.AddCapsule( new Capsule( Vector3.Zero, end, part.Radius ) );
			if ( part.Parent is null ) continue;
			var parent = Array.FindIndex( RatParts, other => other.Bone == part.Parent );
			// The cone that a joint swings in is around the frame's x axis, so that points along the part.
			var frame = new Transform( Vector3.Zero, Rotation.LookAt( end.Normal ) );
			builder.AddBallJoint( i, parent, frame, PlaceOf( part.Parent ).ToLocal( place.ToWorld( frame ) ), false )
				.WithSwingLimit( part.Swing ).WithTwistLimit( -20, 20 );
		}
		builder.WithMass( RatParts.Sum( part => part.Mass ) );
	}
}
