using System;

namespace Source1.Mcv;

/// <summary>The wheels and belts of a tracked vehicle. Their places are those on its left. The right side mirrors them.</summary>
internal sealed record TrackShape
{
	/// <summary>Path of the finished model of the tracks in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>
	/// The game's model that the tracks are in. Without one they are in the vehicle's first piece, and are cut out of it.
	/// </summary>
	public VehicleShape.Piece? Piece { get; init; }
	/// <summary>The game's model of the right belt, if each belt has a model of its own.</summary>
	public VehicleShape.Piece? OtherPiece { get; init; }
	/// <summary>
	/// Whether <see cref="Piece"/> only has the belts. The wheels are then in the vehicle's first piece, and are cut out of it.
	/// </summary>
	public bool WheelsInBody { get; init; }
	/// <summary>
	/// How many triangles each pin and each plate of a belt has. For belts in the vehicle's first piece, these numbers tell the links from
	/// the body. For belts in a model of their own, the pin's number tells pins from plates that are as short as the pins.
	/// </summary>
	public (int Pin, int Plate) Link { get; init; }
	/// <summary>How many triangles the second plate of a link has, such as a pad in its middle, if there is one.</summary>
	public int OtherPlate { get; init; }
	/// <summary>
	/// For belts in the vehicle's first piece that are bands of rubber with bars across them: how many triangles a band has, or each piece
	/// of a band between two bars. The bars are then the pins of <see cref="Link"/>.
	/// </summary>
	public int Band { get; init; }
	/// <summary>Centers of the road wheels, which carry the vehicle, from the front to the back.</summary>
	public required Vector3[] RoadWheels { get; init; }
	/// <summary>Radius of a road wheel in inches, without the belt that runs under it.</summary>
	public required float RoadWheelRadius { get; init; }
	/// <summary>
	/// Width of a road wheel in inches, if it is narrower than the belt. Without it, the arm behind the wheel would turn with the wheel.
	/// </summary>
	public float RoadWheelWidth { get => _roadWheelWidth > 0 ? _roadWheelWidth : BeltWidth; init => _roadWheelWidth = value; }
	readonly float _roadWheelWidth;
	/// <summary>
	/// Whether each road wheel is one connected piece with the arm that holds it. Only what is in the wheel's space turns then.
	/// </summary>
	public bool WheelsOnArms { get; init; }
	/// <summary>Center of the sprocket, the toothed wheel that pulls the belt.</summary>
	public required Vector3 Sprocket { get; init; }
	/// <summary>How far the teeth of the sprocket reach from its center, in inches.</summary>
	public required float SprocketRadius { get; init; }
	/// <summary>How many teeth the sprocket has.</summary>
	public required int SprocketTeeth { get; init; }
	/// <summary>
	/// Center of the idler, the wheel at the other end that keeps the belt tight. Without one, the belt goes around the last road wheel.
	/// </summary>
	public Vector3? Idler { get; init; }
	/// <summary>Radius of the idler in inches.</summary>
	public float IdlerRadius { get; init; }
	/// <summary>Width of a belt in inches.</summary>
	public required float BeltWidth { get; init; }

	/// <summary>
	/// How steeply the bottom of the body rises past the first and last road wheels, as height over length, to stay clear of what the belts
	/// climb.
	/// </summary>
	public const float Rise = 0.5f;

	/// <summary>The wheels of one side: the names of their bones, their centers, and their sizes in inches.</summary>
	/// <param name="side">1 for the left side, or -1 for the right one.</param>
	public IEnumerable<(string Name, Vector3 Center, float Radius, float Width)> Wheels( int side )
	{
		Vector3 Place( Vector3 left ) => left.WithY( left.y * side );
		for ( var i = 0; i < RoadWheels.Length; i++ )
			yield return (VehicleTracks.RoadWheelBone( side, i ), Place( RoadWheels[i] ), RoadWheelRadius, RoadWheelWidth);
		yield return (VehicleTracks.SprocketBone( side ), Place( Sprocket ), SprocketRadius, BeltWidth);
		if ( Idler is { } idler ) yield return (VehicleTracks.IdlerBone( side ), Place( idler ), IdlerRadius, BeltWidth);
	}

	/// <summary>The spaces that the wheels of both sides turn in.</summary>
	public IEnumerable<VehicleShape.Round> Rounds => new[] { 1, -1 }.SelectMany( Wheels )
		.Select( wheel => new VehicleShape.Round( wheel.Name, wheel.Center, Vector3.Left, wheel.Radius * 1.03f, wheel.Width / 2 ) );
}
