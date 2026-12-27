using Source1.Mcv;

namespace Source1;

/// <summary>Builds the models of whole aircraft.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Builds a whole aircraft, with a bone for each of its rotors, propellers and wheels.</summary>
	internal static Model BuildAircraft( SourceGameMount mount, AircraftShape aircraft, string name )
	{
		var shape = aircraft.Airframe;
		var meshes = new List<VehicleMesh>();
		var hulls = new List<Vector3[]>();
		string surfaceName = null;
		foreach ( var piece in shape.Pieces )
		{
			var (source, transform, pieceMeshes) = ReadPiece( mount, shape, piece );
			SkinAircraft( aircraft, piece, pieceMeshes );
			meshes.AddRange( pieceMeshes );
			if ( !piece.IsSolid || source.Source.Physics?.Solids.FirstOrDefault() is not { } solid ) continue;
			surfaceName ??= solid.SurfaceProperty;
			hulls.AddRange( solid.Convexes.Select( convex => convex.Select( point => transform.PointToWorld( point ) ).ToArray() ) );
		}
		if ( meshes.Count == 0 ) throw new System.IO.InvalidDataException( $"{name}: none of the aircraft's pieces has anything to show." );

		var builder = Model.Builder.WithName( name );
		AddAircraftBones( builder, aircraft, meshes );
		AddTraceMeshes( builder, meshes );
		AddDrawnMeshes( builder, meshes, ComputeBounds( aircraft, meshes ) );
		// Without anything solid, the model is only something to look at.
		if ( hulls.Count == 0 ) return builder.Create();

		var body = builder.AddBody( shape.Mass, mount.GetSurface( surfaceName, name ) );
		// A turning rotor is nowhere near where it is in the model, so it isn't solid.
		foreach ( var hull in hulls )
		{
			var center = BBox.FromPoints( hull ).Center;
			if ( aircraft.SpinningParts.Any( spinning => spinning.Boxes.Any( box => box.Contains( center ) ) ) ) continue;
			AddConvexHull( body, hull );
		}
		builder.WithMass( shape.Mass );
		return builder.Create();
	}

	/// <summary>Ties a piece's vertices to bones. All that spins is in the first piece, and the other pieces go with the body.</summary>
	static void SkinAircraft( AircraftShape aircraft, VehicleShape.Piece piece, List<VehicleMesh> meshes )
	{
		if ( piece == aircraft.Airframe.Pieces[0] )
		{
			SkinIslands( meshes, aircraft.FindBoneIndex );
			return;
		}
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ ) vertices[v].blendIndices = default;
	}

	static void AddAircraftBones( ModelBuilder builder, AircraftShape aircraft, List<VehicleMesh> meshes )
	{
		var bones = aircraft.Bones;
		AddBones( builder, bones, meshes, [.. bones.Select( bone => bone.Name )] );
	}

	/// <summary>
	/// The bounds of an aircraft wherever its rotors have turned to. They don't reach into the ground, because whatever puts the aircraft
	/// down holds it up by as much as its bounds reach below that.
	/// </summary>
	static BBox ComputeBounds( AircraftShape aircraft, List<VehicleMesh> meshes )
	{
		var bounds = ComputeBounds( meshes );
		foreach ( var part in aircraft.SpinningParts ) bounds = AddSweep( bounds, part.Hub, part.Boxes.SelectMany( box => box.Corners ) );
		if ( aircraft.SpinningParts.Length > 0 ) bounds.Mins.z = 0;
		return bounds;
	}

	/// <summary>Bounds with the room that some points take up as they turn about a hub, in any direction.</summary>
	static BBox AddSweep( BBox bounds, Vector3 hub, IEnumerable<Vector3> points )
	{
		var radius = points.Max( point => point.Distance( hub ) );
		return bounds.AddBBox( new BBox( hub - radius, hub + radius ) );
	}
}
