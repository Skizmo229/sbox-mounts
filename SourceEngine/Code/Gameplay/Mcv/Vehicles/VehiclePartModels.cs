using System;
using Source1.Mcv;

namespace Source1;

/// <summary>
/// Builds the smaller parts of vehicles that move by themselves: spades, forks, the rear half of a cyclo, legs, drawbars, oars and motors.
/// </summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Builds the model of a vehicle's spade, with the cylinders that move it.</summary>
	internal static Model BuildSpade( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = CutOut( mount, shape, shape.Spade.BoneOf, $"{name}: there is no spade where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Spade.Bones, meshes, SpadeShape.Blade );
		// The bounds have room for the blade raised and lowered.
		var rest = BoundsOf( meshes );
		var reach = rest.Corners.Max( corner => (corner - shape.Spade.Hinge).WithY( 0 ).Length );
		var hinge = shape.Spade.Hinge;
		Draw( builder, meshes, new(
			new Vector3( hinge.x - reach, rest.Mins.y, hinge.z - reach ),
			new Vector3( hinge.x + reach, rest.Maxs.y, hinge.z + reach ) ) );
		return builder.Create();
	}

	/// <summary>Builds the model of a forklift's forks and inner mast.</summary>
	internal static Model BuildLift( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = CutOut( mount, shape, shape.Lift.BoneOf, $"{name}: there are no forks where they should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Lift.Bones, meshes, LiftShape.ForkBone, LiftShape.MastBone );
		// The bounds reach as far up as the forks go.
		var rest = BoundsOf( meshes );
		Draw( builder, meshes, rest.AddPoint( rest.Maxs + Vector3.Up * shape.Lift.Most ) );
		return builder.Create();
	}

	/// <summary>Builds the model of the half of a cyclo that its rider sits on.</summary>
	internal static Model BuildCycle( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = CutOut( mount, shape, shape.Cycle.BoneOf, $"{name}: there is no frame where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Cycle.Bones, meshes, CycleShape.Frame, CycleShape.Wheel );
		// The bounds have room for this half wherever it swings to.
		var rest = BoundsOf( meshes );
		var reach = shape.Cycle.Pivot.x - rest.Mins.x;
		Draw( builder, meshes, new( rest.Mins.WithY( -reach ), rest.Maxs.WithY( reach ) ) );
		return builder.Create();
	}

	/// <summary>Builds the model of a towed gun's legs.</summary>
	internal static Model BuildFolds( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = CutOut( mount, shape, shape.Trailer.FoldOf, $"{name}: there are no legs where they should be." );
		var builder = Model.Builder.WithName( name );
		var legs = shape.Trailer.Folds.Select( ( _, i ) => TrailerShape.FoldBone( i ) );
		AddBones( builder, shape.Trailer.FoldBones, meshes, [.. legs] );
		// The bounds have room for the folded legs. They don't go into the ground, because whatever puts the gun down holds it up by as
		// much as its box reaches below that.
		var room = BoundsOf( meshes ).Grow( 60 );
		Draw( builder, meshes, new( room.Mins.WithZ( 0 ), room.Maxs ) );
		return builder.Create();
	}

	/// <summary>Builds the model of a cart's drawbar.</summary>
	internal static Model BuildDrawbar( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = CutOut( mount, shape, shape.Trailer.BoneOf, $"{name}: there is no drawbar where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Trailer.Bones, meshes, TrailerShape.DrawbarBone );
		var (pivot, reach) = (shape.Trailer.Pivot, shape.Trailer.Eye.Distance( shape.Trailer.Pivot ) + 10);
		Draw( builder, meshes, new( pivot - reach, pivot + reach ) );
		return builder.Create();
	}

	/// <summary>Name of the only bone of an oar.</summary>
	const string Oar = "oar";

	/// <summary>
	/// Builds the model of an oar from a pole and a plank of the vehicle's model, which also stay where they are on the vehicle. The oar
	/// lies along x, with the point where it turns at the origin, and its blade on edge at the end.
	/// </summary>
	internal static Model BuildOar( SourceGameMount mount, VehicleShape shape, string name )
	{
		var oar = shape.Oars;
		byte BoneOf( BBox part )
		{
			if ( oar.Shaft.Contains( part ) ) return 1;
			return oar.Blade.Contains( part ) ? (byte)2 : (byte)0;
		}
		var meshes = CutOut( mount, shape, BoneOf, $"{name}: there is nothing to make an oar of." );

		// What is at these points of the vehicle's model comes to the origin.
		var shaft = oar.Shaft.Center.WithX( oar.Shaft.Mins.x + oar.Back );
		var blade = oar.Blade.Center.WithX( oar.Blade.Center.x - oar.Reach );
		// A quarter turn along the blade stands it on edge.
		static Vector3 OnEdge( Vector3 v ) => new( v.x, -v.z, v.y );
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				var isBlade = vertices[v].blendIndices.r == 2;
				vertices[v].blendIndices = new Color32( 0, 0, 0, 0 );
				if ( !isBlade )
				{
					vertices[v].position -= shaft;
					continue;
				}
				vertices[v].position = OnEdge( vertices[v].position - blade );
				vertices[v].normal = OnEdge( vertices[v].normal );
				var tangent = vertices[v].tangent;
				vertices[v].tangent = new Vector4( OnEdge( new Vector3( tangent.x, tangent.y, tangent.z ) ), tangent.w );
			}
		var builder = Model.Builder.WithName( name );
		AddBones( builder, [new( Oar, null, Transform.Zero )], meshes, Oar );
		Draw( builder, meshes, BoundsOf( meshes ) );
		return builder.Create();
	}

	/// <summary>
	/// Builds the model of a boat's motor, seen from the point where it turns on its post, or of its propeller, seen from its center and
	/// with the shaft that it spins on along x.
	/// </summary>
	internal static Model BuildMotor( SourceGameMount mount, VehicleShape shape, bool isPropeller, string name )
	{
		var motor = shape.Motor;
		var pieces = isPropeller ? new[] { motor.Propeller } : motor.Pieces;
		var meshes = pieces.SelectMany( piece => ReadPiece( mount, shape, piece ).Meshes ).ToList();
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is nothing to make a motor of." );
		var place = isPropeller ? new Transform( motor.Hub, Rotation.LookAt( motor.Shaft ) ) : new Transform( motor.Pivot );
		var back = place.Rotation.Inverse;
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				vertices[v].position = place.PointToLocal( vertices[v].position );
				vertices[v].normal = back * vertices[v].normal;
				vertices[v].tangent = TurnTangent( back, vertices[v].tangent );
				vertices[v].blendIndices = new Color32( 0, 0, 0, 0 );
			}
		var builder = Model.Builder.WithName( name );
		var bone = isPropeller ? "propeller" : "motor";
		AddBones( builder, [new( bone, null, Transform.Zero )], meshes, bone );
		Draw( builder, meshes, BoundsOf( meshes ) );
		return builder.Create();
	}
}
