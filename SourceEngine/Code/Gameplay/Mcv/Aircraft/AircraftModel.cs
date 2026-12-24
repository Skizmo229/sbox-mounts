using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Builds the models of aircraft, and of the parts that they come apart into.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Builds a whole aircraft, with a bone for each of its rotors.</summary>
	internal static Model BuildAircraft( SourceGameMount mount, AircraftShape aircraft, string name )
	{
		var shape = aircraft.Whole;
		var meshes = new List<VehicleMesh>();
		var hulls = new List<Vector3[]>();
		string surface = null;
		foreach ( var piece in shape.Pieces )
		{
			var (source, place, read) = ReadPiece( mount, shape, piece );
			SkinAircraft( aircraft, piece, read );
			meshes.AddRange( read );
			if ( !piece.Solid || source.Source.Physics?.Solids.FirstOrDefault() is not { } solid ) continue;
			surface ??= solid.SurfaceProperty;
			hulls.AddRange( solid.Convexes.Select( convex => convex.Select( point => place.PointToWorld( point ) ).ToArray() ) );
		}
		if ( meshes.Count == 0 ) throw new System.IO.InvalidDataException( $"{name}: none of the aircraft's pieces has anything to show." );

		var builder = Model.Builder.WithName( name );
		AddBones( builder, aircraft.Bones, meshes, [VehicleShape.Body, .. aircraft.Rotors.Select( rotor => rotor.Bone )] );
		foreach ( var (_, vertices, indices) in meshes )
			builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
		Draw( builder, meshes, BoundsOf( aircraft, meshes ) );
		// Without anything solid, the model is only something to look at.
		if ( hulls.Count == 0 ) return builder.Create();

		var body = builder.AddBody( shape.Mass, mount.GetSurface( surface, name ) );
		// A turning rotor is nowhere near where it is in the model, so it isn't solid.
		foreach ( var hull in hulls )
		{
			var box = BBox.FromPoints( hull );
			if ( !aircraft.Rotors.Any( rotor => rotor.Boxes.Any( part => part.Contains( box.Center ) ) ) ) AddConvex( body, hull );
		}
		builder.WithMass( shape.Mass );
		return builder.Create();
	}

	/// <summary>
	/// Ties what a piece shows to the bones. What the rotors turn is in the first piece. The other pieces go with the body.
	/// </summary>
	static void SkinAircraft( AircraftShape aircraft, VehicleShape.Piece piece, List<VehicleMesh> meshes )
	{
		if ( piece == aircraft.Whole.Pieces[0] )
		{
			SkinPatches( meshes, aircraft.BoneOf );
			return;
		}
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ ) vertices[v].blendIndices = default;
	}

	/// <summary>
	/// The space that an aircraft takes up, wherever its rotors have turned to. It doesn't reach into the ground, as whatever puts the
	/// aircraft down holds it up by as much as its box reaches below that.
	/// </summary>
	static BBox BoundsOf( AircraftShape aircraft, List<VehicleMesh> meshes )
	{
		var bounds = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		foreach ( var rotor in aircraft.Rotors )
		{
			var reach = rotor.Boxes.SelectMany( box => box.Corners ).Max( corner => corner.Distance( rotor.Hub ) );
			bounds = bounds.AddBBox( new BBox( rotor.Hub - reach, rotor.Hub + reach ) );
		}
		if ( aircraft.Rotors.Length > 0 ) bounds.Mins.z = 0;
		return bounds;
	}

	// The parts of an aircraft are asked for one after another, and reading the aircraft takes much longer than cutting a part out of it.
	// So the last one that was read is kept.
	static readonly object _cutting = new();
	static readonly WeakReference<Whole> _lastCut = new( null );

	/// <summary>An aircraft that has been read, to cut parts out of.</summary>
	sealed record Whole( SourceGameMount Mount, string Path, List<VehicleMesh> Meshes, string Surface );

	static Whole ReadWhole( SourceGameMount mount, AircraftShape aircraft )
	{
		lock ( _cutting )
		{
			var shape = aircraft.Whole;
			if ( _lastCut.TryGetTarget( out var last ) && last.Mount == mount && last.Path == shape.Path ) return last;
			var meshes = new List<VehicleMesh>();
			string surface = null;
			foreach ( var piece in shape.Pieces )
			{
				var (source, _, read) = ReadPiece( mount, shape, piece );
				SkinAircraft( aircraft, piece, read );
				meshes.AddRange( read );
				surface ??= source.Source.Physics?.Solids.FirstOrDefault()?.SurfaceProperty;
			}
			last = new( mount, shape.Path, meshes, surface );
			_lastCut.SetTarget( last );
			return last;
		}
	}

	/// <summary>Builds one of the parts that an aircraft comes apart into. The part has the bones of the whole aircraft.</summary>
	internal static Model BuildAircraftPart( SourceGameMount mount, AircraftShape aircraft, string part, string name )
	{
		var whole = ReadWhole( mount, aircraft );
		var bones = aircraft.Bones;
		var meshes = whole.Meshes.Select( mesh => Cut( mesh, aircraft.Parts, part, index => bones[index].Name ) )
			.Where( mesh => mesh.Indices.Length > 0 ).ToList();
		if ( meshes.Count == 0 ) throw new System.IO.InvalidDataException( $"{name}: there is nothing in this part." );

		var builder = Model.Builder.WithName( name );
		// All of the parts are drawn with the bones of the whole aircraft, so they have the same ones.
		AddBones( builder, bones, whole.Meshes, [VehicleShape.Body, .. aircraft.Rotors.Select( rotor => rotor.Bone )] );
		foreach ( var (_, vertices, indices) in meshes )
			builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
		var points = meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ).ToArray();
		// The part is drawn wherever its bone has turned it to.
		var bounds = BBox.FromPoints( points );
		bool IsTurnedBy( int rotor ) => meshes.Any( mesh => mesh.Vertices.Any( vertex => vertex.blendIndices.r == rotor + 1 ) );
		foreach ( var rotor in aircraft.Rotors.Where( ( _, i ) => IsTurnedBy( i ) ) )
		{
			var reach = points.Max( point => point.Distance( rotor.Hub ) );
			bounds = bounds.AddBBox( new BBox( rotor.Hub - reach, rotor.Hub + reach ) );
		}
		Draw( builder, meshes, bounds );

		var mass = aircraft.Whole.Mass * ShareOfMass( part, points, whole );
		AddConvex( builder.AddBody( mass, mount.GetSurface( whole.Surface, name ) ), Outermost( points ) );
		builder.WithMass( mass );
		return builder.Create();
	}

	/// <summary>
	/// The share of the aircraft's weight that a part has, by its size. Whoever flies the aircraft knows better what each part weighs. But
	/// until that is set, right after the aircraft breaks, a blast can already push the part.
	/// </summary>
	static float ShareOfMass( string part, Vector3[] points, Whole whole )
	{
		const float RestShare = 0.65f, LeastShare = 0.004f;
		var size = BBox.FromPoints( points ).Size.Length
			/ BBox.FromPoints( whole.Meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) ).Size.Length;
		return part == AircraftShape.Rest ? RestShare : MathF.Max( size * size * size, LeastShare );
	}

	/// <summary>What one of the parts has of a mesh. The triangles that lie across the edge of a box are cut through there.</summary>
	/// <param name="parts">All of the parts, in the order that they are cut out in.</param>
	/// <param name="wanted">The name of the part.</param>
	/// <param name="boneOf">The name of a bone by its number.</param>
	static VehicleMesh Cut( VehicleMesh mesh, AircraftShape.Part[] parts, string wanted, Func<int, string> boneOf )
	{
		var vertices = new List<SkinnedVertex>( mesh.Vertices );
		var indices = new List<int>();
		// The flat shapes that no part has yet, each with the number of the first part that can still have it.
		var shapes = new Queue<(int[] Corners, int Part)>( mesh.Indices.Chunk( 3 ).Select( corners => (corners, 0) ) );
		while ( shapes.TryDequeue( out var shape ) )
		{
			var (corners, i) = shape;
			var bone = boneOf( vertices[corners[0]].blendIndices.r );
			while ( i < parts.Length && !CanHave( parts[i], bone, corners, vertices ) ) i++;
			if ( i < parts.Length && parts[i].Box is { } box ) corners = CutToBox( box, corners, i + 1, vertices, shapes );
			if ( corners.Length < 3 || (i < parts.Length ? parts[i].Name : AircraftShape.Rest) != wanted ) continue;
			for ( var corner = 2; corner < corners.Length; corner++ )
				indices.AddRange( [corners[0], corners[corner - 1], corners[corner]] );
		}
		return (mesh with { Vertices = [.. vertices], Indices = [.. indices] }).Only( _ => true );
	}

	/// <summary>Whether a flat shape that goes with a bone can lie in a part.</summary>
	static bool CanHave( AircraftShape.Part part, string bone, int[] corners, List<SkinnedVertex> vertices )
	{
		if ( (part.Bone ?? VehicleShape.Body) != bone ) return false;
		return part.Box is not { } space || space.Overlaps( BBox.FromPoints( corners.Select( corner => vertices[corner].position ) ) );
	}

	/// <summary>
	/// What of a flat shape lies in a box. One side of the box after the other takes off what is beyond it, and that is queued for the
	/// parts from the next one on.
	/// </summary>
	static int[] CutToBox( BBox box, int[] corners, int next, List<SkinnedVertex> vertices, Queue<(int[] Corners, int Part)> shapes )
	{
		for ( var side = 0; side < 6 && corners.Length > 2; side++ )
		{
			var (axis, isHigh) = (side / 2, side % 2 == 1);
			float Depth( int corner ) =>
				isHigh ? box.Maxs[axis] - vertices[corner].position[axis] : vertices[corner].position[axis] - box.Mins[axis];
			var (within, beyond) = Split( corners, Depth, vertices );
			if ( beyond.Length > 2 ) shapes.Enqueue( (beyond, next) );
			corners = within;
		}
		return corners;
	}

	/// <summary>Cuts a flat shape in two along where the depth of its corners is zero.</summary>
	static (int[] Within, int[] Beyond) Split( int[] corners, Func<int, float> depthOf, List<SkinnedVertex> vertices )
	{
		// A corner that is this close to the edge isn't worth a cut.
		const float Close = 0.05f;
		var depths = corners.Select( depthOf ).ToArray();
		if ( depths.All( depth => depth > -Close ) ) return (corners, []);
		if ( depths.All( depth => depth < Close ) ) return ([], corners);
		var (within, beyond) = (new List<int>(), new List<int>());
		for ( var i = 0; i < corners.Length; i++ )
		{
			var next = (i + 1) % corners.Length;
			(depths[i] >= 0 ? within : beyond).Add( corners[i] );
			if ( depths[i] >= 0 == depths[next] >= 0 ) continue;
			var (start, end) = (vertices[corners[i]], vertices[corners[next]]);
			var share = depths[i] / (depths[i] - depths[next]);
			vertices.Add( start with
			{
				position = Vector3.Lerp( start.position, end.position, share ),
				normal = Vector3.Lerp( start.normal, end.normal, share ).Normal,
				texcoord = Vector2.Lerp( start.texcoord, end.texcoord, share )
			} );
			within.Add( vertices.Count - 1 );
			beyond.Add( vertices.Count - 1 );
		}
		return ([.. within], [.. beyond]);
	}

	/// <summary>
	/// The points that stick out the furthest, each in one of many directions. A hull round these is as good as one round all of the
	/// points.
	/// </summary>
	static Vector3[] Outermost( Vector3[] points )
	{
		const int Directions = 60;
		var found = new HashSet<Vector3>();
		for ( var i = 0; i < Directions; i++ )
		{
			// The directions are spread evenly over a ball.
			var z = 1 - (2 * i + 1f) / Directions;
			var around = i * MathF.PI * (3 - MathF.Sqrt( 5 ));
			var flat = MathF.Sqrt( 1 - z * z );
			var way = new Vector3( MathF.Cos( around ) * flat, MathF.Sin( around ) * flat, z );
			found.Add( points.MaxBy( point => point.Dot( way ) ) );
		}
		return [.. found];
	}
}
