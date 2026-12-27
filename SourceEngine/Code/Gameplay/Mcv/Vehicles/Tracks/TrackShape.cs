using System;

namespace Source1.Mcv;

/// <summary>The wheels and belts of a tracked vehicle, in inches. Positions are those on the left. The right side mirrors them.</summary>
internal sealed record TrackShape
{
	/// <summary>Mount path of the finished tracks.</summary>
	public required string Path { get; init; }
	/// <summary>The game's model that has the tracks. Null if they are cut out of the vehicle's first piece.</summary>
	public VehicleShape.Piece? Piece { get; init; }
	/// <summary>The game's model of the right belt, if each belt has its own.</summary>
	public VehicleShape.Piece? RightBeltPiece { get; init; }
	/// <summary>Whether <see cref="Piece"/> only has the belts, and the wheels are cut out of the vehicle's first piece.</summary>
	public bool WheelsInBody { get; init; }
	/// <summary>
	/// Number of triangles in each pin and plate, which tells them from the body. If the belts have a model of their own, only the pins'
	/// counts, and only where plates are as short as pins.
	/// </summary>
	public (int Pin, int Plate) LinkTriangles { get; init; }
	/// <summary>Number of triangles in a link's second plate, such as a pad in its middle, or 0 without one.</summary>
	public int SecondPlateTriangles { get; init; }
	/// <summary>
	/// For rubber bands with bars across them in the vehicle's first piece: triangles in a band, or in each piece between two bars. The
	/// bars are the pins.
	/// </summary>
	public int BandTriangles { get; init; }
	/// <summary>Centers of the road wheels, which carry the vehicle, from front to back.</summary>
	public required Vector3[] RoadWheels { get; init; }
	/// <summary>Without the belt.</summary>
	public required float RoadWheelRadius { get; init; }
	/// <summary>Defaults to the belt's width. Has to be set where the arm behind the wheel would turn with it.</summary>
	public float RoadWheelWidth { get => _roadWheelWidth > 0 ? _roadWheelWidth : BeltWidth; init => _roadWheelWidth = value; }
	readonly float _roadWheelWidth;
	/// <summary>Whether the model has each road wheel in one piece with its arm. Then only what lies in the wheel's space turns.</summary>
	public bool AreWheelsFusedToArms { get; init; }
	public required Vector3 Sprocket { get; init; }
	/// <summary>To the tips of the teeth.</summary>
	public required float SprocketRadius { get; init; }
	public required int SprocketTeeth { get; init; }
	/// <summary>Center of the idler. Null if the belt goes around the last road wheel.</summary>
	public Vector3? Idler { get; init; }
	public float IdlerRadius { get; init; }
	public required float BeltWidth { get; init; }

	/// <summary>Slope of the body's collision past the first and last road wheels, so that the belts meet a wall before the body.</summary>
	public const float UndersideSlope = 0.5f;

	/// <summary>The spaces that the wheels of both sides turn in.</summary>
	public IEnumerable<VehicleShape.Disc> WheelDiscs => new[] { 1, -1 }.SelectMany( GetWheelDiscs );

	/// <param name="side">1 for left, or -1 for right.</param>
	IEnumerable<VehicleShape.Disc> GetWheelDiscs( int side )
	{
		VehicleShape.Disc CreateDisc( string bone, Vector3 left, float radius, float width ) =>
			new( bone, left.WithY( left.y * side ), Vector3.Left, radius * 1.03f, width / 2 );
		for ( var i = 0; i < RoadWheels.Length; i++ )
			yield return CreateDisc( VehicleTracks.RoadWheelBone( side, i ), RoadWheels[i], RoadWheelRadius, RoadWheelWidth );
		yield return CreateDisc( VehicleTracks.SprocketBone( side ), Sprocket, SprocketRadius, BeltWidth );
		if ( Idler is { } idler ) yield return CreateDisc( VehicleTracks.IdlerBone( side ), idler, IdlerRadius, BeltWidth );
	}
}
