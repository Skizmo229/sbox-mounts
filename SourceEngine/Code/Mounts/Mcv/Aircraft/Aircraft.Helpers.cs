namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The base of an aircraft's shape. It has no wheels to drive on and no steering wheel: either the aircraft has none, or they are up to
	/// whoever makes it fly. Path, pieces and mass are for the definition to fill in.
	/// </summary>
	static VehicleShape BareAirframe => new()
	{
		Path = null,
		Pieces = null,

		Mass = 0,
		Health = 1000,

		GroundClearance = 0,
		FrontWheel = default,
		RearWheel = default,
		WheelRadius = 0.1f,
		WheelWidth = 0.1f,

		SteeringWheel = default
	};

	/// <summary>The glass of an aircraft, which shots go through.</summary>
	static VehicleShape.Piece GlassPiece( string modelName ) => new( $"{VehicleModels}/{modelName}.mdl", IsSolid: false );

	/// <summary>A wheel, which turns with a bone of its own.</summary>
	static AircraftShape.SpinningPart SpinningWheel( string bone, Vector3 center, float radius, float halfWidth )
	{
		// How far bolts and treads reach past the radius, in inches.
		const float Margin = 0.4f;
		return new( bone, center, Box(
			new( center.x - radius - Margin, center.y - halfWidth, center.z - radius - Margin ),
			new( center.x + radius + Margin, center.y + halfWidth, center.z + radius + Margin ) ) );
	}

	// Breakaway parts. Those of a rotor are what its bone turns within a box, seen from above.

	/// <summary>A height above every rotor, in inches.</summary>
	const float RotorCeiling = 300;

	static AircraftShape.BreakawayPart HubPart( string name, string bone, float x, float y, float halfLength, float halfWidth ) =>
		new( name, bone, Box( new( x - halfLength, y - halfWidth, 0 ), new( x + halfLength, y + halfWidth, RotorCeiling ) ) );

	static AircraftShape.BreakawayPart BladePart( int number, float x1, float y1, float x2, float y2, string bone = "rotor_main" ) =>
		new( $"blade_{number}", bone, Box( new( x1, y1, 0 ), new( x2, y2, RotorCeiling ) ) );

	/// <summary>What of the body lies in a box.</summary>
	static AircraftShape.BreakawayPart BodyPart( string name, Vector3 mins, Vector3 maxs ) => new( name, null, Box( mins, maxs ) );

	/// <summary>A part on the left of the body, and its mirror image on the right.</summary>
	static AircraftShape.BreakawayPart[] BodyPartPair( string name, Vector3 mins, Vector3 maxs ) =>
		[new( $"{name}_l", null, Box( mins, maxs ) ), new( $"{name}_r", null, Boxes.Mirror( Box( mins, maxs ) ) )];
}
