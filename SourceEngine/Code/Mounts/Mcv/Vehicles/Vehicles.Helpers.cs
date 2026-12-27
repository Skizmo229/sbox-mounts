using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The folder of the game's vehicle models.</summary>
	const string VehicleModels = "models/props_vehicles";
	/// <summary>The folder of the models that this mount puts together from them.</summary>
	const string DrivableModels = $"{VehicleModels}/drivable";

	/// <summary>
	/// The base of trailers, towed guns and whatever only stands where it is put. It has no engine and no driver, so what only those need
	/// is zero or does nothing. Name, title, shape and center of mass are for the definition to fill in.
	/// </summary>
	static VehicleDefinition Unpowered => new()
	{
		Name = null,
		Title = null,
		Shape = null,

		MassCenter = default,
		Horsepower = 0,
		MaxRpm = 1,
		ShiftRpm = 1,

		TopSpeedMph = 1,
		ReverseSpeedMph = 1,
		TurningCircleFeet = 1,
		DragArea = 0,

		Driver = default,
		Headlight = default
	};

	// Model files

	/// <summary>
	/// The pieces of a vehicle whose model files all start with the same name. Shots go through its windows and its canvas.
	/// </summary>
	/// <param name="prefix">What the names of the files start with.</param>
	/// <param name="solidSuffixes">How the names of the solid parts end.</param>
	/// <param name="windowCount">How many windows there are, numbered from 1.</param>
	/// <param name="windowSuffix">How the name of a window ends, before its number.</param>
	/// <param name="canvasSuffix">How the name of the canvas ends, or null for a vehicle without any.</param>
	static VehicleShape.Piece[] ModelPieces(
		string prefix, string[] solidSuffixes, int windowCount = 0, string windowSuffix = "_glass_", string canvasSuffix = null )
	{
		var nonSolidSuffixes = Enumerable.Range( 1, windowCount ).Select( i => $"{windowSuffix}{i}" );
		if ( canvasSuffix is not null ) nonSolidSuffixes = nonSolidSuffixes.Append( canvasSuffix );
		return
		[
			.. solidSuffixes.Select( suffix => new VehicleShape.Piece( $"{VehicleModels}/{prefix}{suffix}.mdl" ) ),
			.. nonSolidSuffixes.Select( suffix => new VehicleShape.Piece( $"{VehicleModels}/{prefix}{suffix}.mdl", IsSolid: false ) )
		];
	}

	/// <summary>The wreck of a vehicle that the game has burnt parts for, numbered from 1. They share the whole vehicle's origin.</summary>
	/// <param name="format">How the number is written in the file's name.</param>
	static VehicleShape.Fragment[] GibWreck( string prefix, int count, string format = "0" ) =>
		[.. Enumerable.Range( 1, count ).Select( i => new VehicleShape.Fragment( $"{VehicleModels}/{prefix}{i.ToString( format )}.mdl" ) )];

	/// <summary>The wreck of a vehicle without burnt parts: its own body, blackened, without its tires and windows.</summary>
	static VehicleShape.Fragment[] CharredWreck( string modelName ) => [new( $"{VehicleModels}/{modelName}.mdl", NeedsCharring: true )];

	// Positions

	/// <summary>A box, from its lowest corner to its highest.</summary>
	static BBox Box( Vector3 mins, Vector3 maxs ) => new( mins, maxs );

	/// <summary>Boxes on the left, followed by their mirror images on the right.</summary>
	static BBox[] MirrorBoxes( params BBox[] left ) => [.. left, .. left.Select( Boxes.Mirror )];

	/// <summary>The centers of a tracked vehicle's road wheels on the left, from the front to the back.</summary>
	static Vector3[] WheelRow( float y, float z, float[] x ) => [.. x.Select( ahead => new Vector3( ahead, y, z ) )];

	/// <summary>
	/// For a driver who steers with levers that nobody can see. A steering wheel with this direction and radius only places their hands.
	/// </summary>
	static readonly Vector3 HiddenLeverColumn = new( 0.8f, 0, -0.6f );
	const float HiddenLeverRadius = 7;

	/// <summary>A seat on the left, and its mirror image on the right.</summary>
	static IEnumerable<Seat> SeatPair( Seat left ) => Seat.Rows( 1, 0, left );

	/// <summary>
	/// A place to stand on an open deck. Riders who face to a side point their own guns that way, and those who face ahead past the bow.
	/// </summary>
	static Seat StandingSeat( float x, float y, float deckHeight, float yaw = 0 ) =>
		Seat.InHatch( x, y, deckHeight ) with { Yaw = yaw, IsOutside = yaw != 0 };
}
