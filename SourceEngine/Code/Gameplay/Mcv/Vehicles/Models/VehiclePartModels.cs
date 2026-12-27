using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Builds the models of the smaller moving parts of vehicles.</summary>
internal sealed partial class SourceModelBuilder
{
	internal static Model BuildSpade( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ExtractMovingParts( mount, shape, shape.Spade.FindBoneIndex, $"{name}: there is no spade where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Spade.Bones, meshes, SpadeShape.BladeBone );
		// The bounds fit the blade both raised and lowered.
		var rest = ComputeBounds( meshes );
		var reach = rest.Corners.Max( corner => (corner - shape.Spade.Hinge).WithY( 0 ).Length );
		var hinge = shape.Spade.Hinge;
		AddDrawnMeshes( builder, meshes, new(
			new Vector3( hinge.x - reach, rest.Mins.y, hinge.z - reach ),
			new Vector3( hinge.x + reach, rest.Maxs.y, hinge.z + reach ) ) );
		return builder.Create();
	}

	/// <summary>A forklift's forks and inner mast.</summary>
	internal static Model BuildLift( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ExtractMovingParts( mount, shape, shape.Lift.FindBoneIndex, $"{name}: there are no forks where they should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Lift.Bones, meshes, LiftShape.ForkBone, LiftShape.MastBone );
		// The bounds reach as far up as the forks go.
		var rest = ComputeBounds( meshes );
		AddDrawnMeshes( builder, meshes, rest.AddPoint( rest.Maxs + Vector3.Up * shape.Lift.MaxHeight ) );
		return builder.Create();
	}

	internal static Model BuildCyclo( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ExtractMovingParts( mount, shape, shape.Cyclo.FindBoneIndex, $"{name}: there is no frame where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Cyclo.Bones, meshes, CycloShape.FrameBone, CycloShape.WheelBone );
		// The bounds fit this half wherever it swings to.
		var rest = ComputeBounds( meshes );
		var reach = shape.Cyclo.Pivot.x - rest.Mins.x;
		AddDrawnMeshes( builder, meshes, new( rest.Mins.WithY( -reach ), rest.Maxs.WithY( reach ) ) );
		return builder.Create();
	}

	/// <summary>The folding legs of a towed gun.</summary>
	internal static Model BuildLegs( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ExtractMovingParts( mount, shape, shape.Trailer.FindLegBoneIndex, $"{name}: there are no legs where they should be." );
		var builder = Model.Builder.WithName( name );
		var legs = shape.Trailer.Legs.Select( ( _, i ) => TrailerShape.LegBone( i ) );
		AddBones( builder, shape.Trailer.LegBones, meshes, [.. legs] );
		// The bounds have room for the folded legs. They end at the ground, because a tool that places the gun lifts it by as much as its
		// bounds reach below that.
		var room = ComputeBounds( meshes ).Grow( 60 );
		AddDrawnMeshes( builder, meshes, new( room.Mins.WithZ( 0 ), room.Maxs ) );
		return builder.Create();
	}

	internal static Model BuildDrawbar( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ExtractMovingParts(
			mount, shape, shape.Trailer.FindDrawbarBoneIndex, $"{name}: there is no drawbar where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Trailer.DrawbarBones, meshes, TrailerShape.DrawbarBone );
		var (pivot, reach) = (shape.Trailer.DrawbarPivot, shape.Trailer.TowEye.Distance( shape.Trailer.DrawbarPivot ) + 10);
		AddDrawnMeshes( builder, meshes, new( pivot - reach, pivot + reach ) );
		return builder.Create();
	}

	const string OarBone = "oar";

	/// <summary>An oar made of a pole and a plank that also stay on the vehicle. It lies along x, with its pivot at the origin.</summary>
	internal static Model BuildOar( SourceGameMount mount, VehicleShape shape, string name )
	{
		var oar = shape.Oars;
		byte BoneOf( BBox part )
		{
			if ( oar.Shaft.Contains( part ) ) return 1;
			return oar.Blade.Contains( part ) ? (byte)2 : (byte)0;
		}
		var meshes = ExtractMovingParts( mount, shape, BoneOf, $"{name}: there is nothing to make an oar of." );

		// These points of the vehicle's model go to the origin.
		var shaft = oar.Shaft.Center.WithX( oar.Shaft.Mins.x + oar.PivotToHandleEnd );
		var blade = oar.Blade.Center.WithX( oar.Blade.Center.x - oar.PivotToBlade );
		// A quarter turn about x.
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
		AddBones( builder, [new( OarBone, null, Transform.Zero )], meshes, OarBone );
		AddDrawnMeshes( builder, meshes, ComputeBounds( meshes ) );
		return builder.Create();
	}

	/// <summary>A long-tail motor around its pivot, or its propeller around its center, with its axis along x.</summary>
	internal static Model BuildLongTailMotor( SourceGameMount mount, VehicleShape shape, bool isPropeller, string name )
	{
		var motor = shape.LongTailMotor;
		var pieces = isPropeller ? new[] { motor.Propeller } : motor.Pieces;
		var meshes = pieces.SelectMany( piece => ReadPiece( mount, shape, piece ).Meshes ).ToList();
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is nothing to make a motor of." );
		var place = isPropeller
			? new Transform( motor.PropellerCenter, Rotation.LookAt( motor.ShaftDirection ) )
			: new Transform( motor.Pivot );
		var back = place.Rotation.Inverse;
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				vertices[v].position = place.PointToLocal( vertices[v].position );
				vertices[v].normal = back * vertices[v].normal;
				vertices[v].tangent = RotateTangent( back, vertices[v].tangent );
				vertices[v].blendIndices = new Color32( 0, 0, 0, 0 );
			}
		var builder = Model.Builder.WithName( name );
		var bone = isPropeller ? "propeller" : "motor";
		AddBones( builder, [new( bone, null, Transform.Zero )], meshes, bone );
		AddDrawnMeshes( builder, meshes, ComputeBounds( meshes ) );
		return builder.Create();
	}
}
