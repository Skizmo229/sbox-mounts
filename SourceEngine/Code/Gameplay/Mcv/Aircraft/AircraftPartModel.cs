using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Builds the models of the parts that an aircraft comes apart into.</summary>
internal sealed partial class SourceModelBuilder
{
	// An aircraft's parts are loaded one after another, and reading the aircraft takes much longer than cutting a part out of it. So the
	// last one that was read is kept.
	static readonly object _lastAircraftLock = new();
	static readonly WeakReference<AircraftMeshes> _lastAircraft = new( null );

	/// <summary>An aircraft that has been read, to cut parts out of.</summary>
	sealed record AircraftMeshes( SourceGameMount Mount, string Path, List<VehicleMesh> Meshes, string SurfaceName );

	/// <summary>Three or more corners in one plane, as numbers of vertices.</summary>
	/// <param name="FirstPart">Number of the first breakaway part that can still have it.</param>
	readonly record struct UnassignedPolygon( int[] Corners, int FirstPart );

	/// <summary>Builds one breakaway part, with the bones of the whole aircraft.</summary>
	internal static Model BuildAircraftPart( SourceGameMount mount, AircraftShape aircraft, string partName, string name )
	{
		var whole = ReadAircraft( mount, aircraft );
		var meshes = whole.Meshes.Select( mesh => ExtractPart( mesh, aircraft, partName ) )
			.Where( mesh => mesh.Indices.Length > 0 ).ToList();
		if ( meshes.Count == 0 ) throw new System.IO.InvalidDataException( $"{name}: there is nothing in this part." );

		var builder = Model.Builder.WithName( name );
		AddAircraftBones( builder, aircraft, whole.Meshes );
		AddTraceMeshes( builder, meshes );
		var points = meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ).ToArray();
		var bounds = BBox.FromPoints( points );
		bool IsTurnedBy( int spinning ) => meshes.Any( mesh => mesh.Vertices.Any( vertex => vertex.blendIndices.r == spinning + 1 ) );
		foreach ( var spinning in aircraft.SpinningParts.Where( ( _, i ) => IsTurnedBy( i ) ) )
			bounds = AddSweep( bounds, spinning.Hub, points );
		AddDrawnMeshes( builder, meshes, bounds );

		var mass = aircraft.Airframe.Mass * EstimateMassFraction( partName, points, whole );
		AddConvexHull( builder.AddBody( mass, mount.GetSurface( whole.SurfaceName, name ) ), FindExtremePoints( points ) );
		builder.WithMass( mass );
		return builder.Create();
	}

	static AircraftMeshes ReadAircraft( SourceGameMount mount, AircraftShape aircraft )
	{
		lock ( _lastAircraftLock )
		{
			var shape = aircraft.Airframe;
			if ( _lastAircraft.TryGetTarget( out var last ) && last.Mount == mount && last.Path == shape.Path ) return last;
			var meshes = new List<VehicleMesh>();
			string surfaceName = null;
			foreach ( var piece in shape.Pieces )
			{
				var (source, _, pieceMeshes) = ReadPiece( mount, shape, piece );
				SkinAircraft( aircraft, piece, pieceMeshes );
				meshes.AddRange( pieceMeshes );
				surfaceName ??= source.Source.Physics?.Solids.FirstOrDefault()?.SurfaceProperty;
			}
			last = new( mount, shape.Path, meshes, surfaceName );
			_lastAircraft.SetTarget( last );
			return last;
		}
	}

	/// <summary>
	/// The share of the aircraft's mass that a part has, by its size. An addon knows better what each part weighs. This is for the blast
	/// that can push a part before the addon has set that, right after the aircraft breaks.
	/// </summary>
	static float EstimateMassFraction( string partName, Vector3[] points, AircraftMeshes whole )
	{
		const float RemainderFraction = 0.65f;
		const float MinFraction = 0.004f;
		if ( partName == AircraftShape.RemainderPart ) return RemainderFraction;
		var relativeSize = BBox.FromPoints( points ).Size.Length / ComputeBounds( whole.Meshes ).Size.Length;
		return MathF.Max( relativeSize * relativeSize * relativeSize, MinFraction );
	}

	/// <summary>What a breakaway part has of a mesh. Triangles across the edge of a box are cut there.</summary>
	static VehicleMesh ExtractPart( VehicleMesh mesh, AircraftShape aircraft, string partName )
	{
		var (parts, bones) = (aircraft.BreakawayParts, aircraft.Bones);
		var vertices = new List<SkinnedVertex>( mesh.Vertices );
		var clipper = new PolygonClipper( vertices );
		var indices = new List<int>();
		var polygons = new Queue<UnassignedPolygon>( mesh.Indices.Chunk( 3 ).Select( corners => new UnassignedPolygon( corners, 0 ) ) );
		while ( polygons.TryDequeue( out var polygon ) )
		{
			var (corners, partIndex) = polygon;
			var bone = bones[vertices[corners[0]].blendIndices.r].Name;
			while ( partIndex < parts.Length && !CanContain( parts[partIndex], bone, corners, vertices ) ) partIndex++;
			if ( partIndex < parts.Length && parts[partIndex].Box is { } box )
			{
				(corners, var outside) = clipper.ClipToBox( corners, box );
				foreach ( var rest in outside ) polygons.Enqueue( new( rest, partIndex + 1 ) );
			}
			var owner = partIndex < parts.Length ? parts[partIndex].Name : AircraftShape.RemainderPart;
			if ( corners.Length < 3 || owner != partName ) continue;
			for ( var corner = 2; corner < corners.Length; corner++ )
				indices.AddRange( [corners[0], corners[corner - 1], corners[corner]] );
		}
		// The filter leaves out the vertices that no triangle uses.
		return (mesh with { Vertices = [.. vertices], Indices = [.. indices] }).Filter( _ => true );
	}

	/// <summary>Whether some of a polygon that goes with a bone can lie in a part.</summary>
	static bool CanContain( AircraftShape.BreakawayPart part, string bone, int[] corners, List<SkinnedVertex> vertices )
	{
		if ( (part.Bone ?? VehicleShape.BodyBone) != bone ) return false;
		return part.Box is not { } box || box.Overlaps( BBox.FromPoints( corners.Select( corner => vertices[corner].position ) ) );
	}

	/// <summary>The outermost point in each of 60 directions. A hull around these is as good as one around all points.</summary>
	static Vector3[] FindExtremePoints( Vector3[] points )
	{
		const int Directions = 60;
		var extremes = new HashSet<Vector3>();
		for ( var i = 0; i < Directions; i++ )
		{
			// A Fibonacci sphere, which spreads the directions evenly.
			var z = 1 - (2 * i + 1f) / Directions;
			var azimuth = i * MathF.PI * (3 - MathF.Sqrt( 5 ));
			var horizontal = MathF.Sqrt( 1 - z * z );
			var direction = new Vector3( MathF.Cos( azimuth ) * horizontal, MathF.Sin( azimuth ) * horizontal, z );
			extremes.Add( points.MaxBy( point => point.Dot( direction ) ) );
		}
		return [.. extremes];
	}
}
