using System;
using Source1.Mcv;

namespace Source1;

/// <summary>
/// Builds the model of a vehicle's wheels and belts. A link is a pin and the plate from it to the next pin, each a mesh island of its own.
/// </summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Every link gets a bone at its pin that points at the next pin. Links are numbered as the belt runs ahead.</summary>
	internal static Model BuildTracks( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ReadPiece( mount, shape, shape.Tracks.Piece ?? shape.Pieces[0] ).Meshes;
		if ( shape.Tracks.RightBeltPiece is { } other ) meshes.AddRange( ReadPiece( mount, shape, other ).Meshes );
		var bones = SkinTracks( shape.Tracks, meshes, name );
		if ( shape.Tracks.Piece is null ) meshes = RemoveBody( meshes );
		// Only now, or what is left behind of a wheel that is fused to its arm would be taken for a part of the belt.
		if ( shape.Tracks.WheelsInBody )
		{
			var wheels = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
			SkinWheels( shape.Tracks, wheels );
			meshes = [.. meshes, .. RemoveBody( wheels )];
		}

		var builder = Model.Builder.WithName( name );
		builder.AddBones( bones.ToArray() );
		// 10 inches are more than the travel of the wheels.
		AddDrawnMeshes( builder, meshes, ComputeBounds( meshes ).Grow( 10 ) );
		return builder.Create();
	}

	/// <summary>Assigns the wheels in a model that has the body too, so that they can be cut out of it.</summary>
	private static void SkinWheels( TrackShape tracks, List<VehicleMesh> meshes )
	{
		var discs = tracks.WheelDiscs.Select( ( disc, i ) => (disc, checked((byte)(i + 1))) ).ToArray();
		SkinDiscs( meshes, new( meshes ), discs, FindFusedWheels( tracks ) );
	}

	/// <summary>Bones of the road wheels that are in one piece with their arms, or null if none are.</summary>
	private static HashSet<string> FindFusedWheels( TrackShape tracks )
	{
		if ( !tracks.AreWheelsFusedToArms ) return null;
		return new[] { 1, -1 }
			.SelectMany( side => tracks.RoadWheels.Select( ( _, i ) => VehicleTracks.RoadWheelBone( side, i ) ) )
			.ToHashSet();
	}

	/// <summary>A pin, a plate or a longer strip of a belt.</summary>
	/// <param name="Island">Index of its mesh island.</param>
	/// <param name="Length">Diagonal of its bounds seen from the side, in inches.</param>
	private readonly record struct BeltPart( int Island, Vector3 Center, float Length );

	/// <summary>Pins that lie in a row across a belt. Most belts have only one in a row.</summary>
	private readonly record struct PinRow( int[] Islands, Vector3 Center );

	/// <param name="Center">Halfway between the link's pin and the next one.</param>
	private readonly record struct BeltLink( Vector3 Center, byte Bone );

	/// <summary>The bones that the parts of the belts go with.</summary>
	private sealed class BeltSkin
	{
		/// <summary>For islands that belong to a single link.</summary>
		public readonly Dictionary<int, byte> IslandBones = [];
		/// <summary>For islands that run along many links: every link on that side.</summary>
		public readonly Dictionary<int, BeltLink[]> Strips = [];
	}

	/// <summary>Assigns every wheel and link to its bone. Anything else in the model stays with the body's.</summary>
	/// <returns>The bones, the body's first.</returns>
	private static List<ModelBuilder.Bone> SkinTracks( TrackShape tracks, List<VehicleMesh> meshes, string name )
	{
		var islands = new MeshIslands( meshes );
		var links = tracks.Piece is null ? FindLinks( tracks, meshes, islands ) : null;
		var bones = new List<ModelBuilder.Bone> { new( VehicleShape.BodyBone, null, Vector3.Zero, Rotation.Identity ) };
		var discs = tracks.WheelDiscs
			.Select( disc => (disc, AddTrackBone( bones, disc.Bone, disc.Center, Rotation.Identity )) )
			.ToArray();
		// Without wheels in this model, everything is belt, even what lies between the teeth of a sprocket.
		if ( !tracks.WheelsInBody ) SkinDiscs( meshes, islands, discs, FindFusedWheels( tracks ) );

		// Parts of the belt that lie in a wheel's space were just assigned to that wheel. If the links are known, this takes them back.
		var belts = links ?? islands.ComputeBounds( meshes, vertex => vertex.blendIndices.r == 0 );
		var triangles = islands.CountTriangles( meshes );
		var arePinsShorter = links is null && tracks.LinkTriangles.Pin == 0;
		var skin = new BeltSkin();
		foreach ( var side in new[] { 1, -1 } )
		{
			var parts = belts
				.Where( part => part.Value.Center.y * side > 0 )
				.Select( part => new BeltPart( part.Key, part.Value.Center, part.Value.Size.WithY( 0 ).Length ) )
				.ToArray();
			if ( parts.Length == 0 ) throw new InvalidDataException( $"{name}: one side has no belt." );
			var pinLengthLimit = (parts.Min( part => part.Length ) + parts.Max( part => part.Length )) / 2;
			AddLinks(
				side,
				parts,
				part => arePinsShorter ? part.Length < pinLengthLimit : triangles[part.Island] == tracks.LinkTriangles.Pin,
				bones,
				skin );
		}
		SkinLinks( meshes, islands, skin );
		return bones;
	}

	/// <returns>The index of the bone.</returns>
	private static byte AddTrackBone( List<ModelBuilder.Bone> bones, string bone, Vector3 position, Rotation rotation )
	{
		bones.Add( new( bone, VehicleShape.BodyBone, position, rotation ) );
		return checked((byte)(bones.Count - 1));
	}

	/// <summary>Adds a bone for every link on one side. Each plate goes with the link whose center is the nearest.</summary>
	/// <param name="side">1 for left, or -1 for right.</param>
	private static void AddLinks(
		int side, BeltPart[] parts, Func<BeltPart, bool> isPin, List<ModelBuilder.Bone> bones, BeltSkin skin )
	{
		var pins = SortAlongBelt( MergePinRows( parts.Where( isPin ) ) );
		Vector3 NextCenter( int pin ) => pins[(pin + 1) % pins.Count].Center;
		for ( var i = 0; i < pins.Count; i++ )
		{
			var bone = AddTrackBone(
				bones, VehicleTracks.LinkBone( side, i ), pins[i].Center, VehicleTracks.PitchToward( NextCenter( i ) - pins[i].Center ) );
			foreach ( var island in pins[i].Islands ) skin.IslandBones[island] = bone;
		}

		var links = Enumerable.Range( 0, pins.Count )
			.Select( i => new BeltLink( (pins[i].Center + NextCenter( i )) / 2, skin.IslandBones[pins[i].Islands[0]] ) )
			.ToArray();
		var pitch = Enumerable.Range( 0, pins.Count ).Average( i => pins[i].Center.Distance( NextCenter( i ) ) );
		foreach ( var plate in parts.Where( part => !isPin( part ) ) )
		{
			if ( plate.Length > pitch * 6 ) skin.Strips[plate.Island] = links;
			else skin.IslandBones[plate.Island] = links.MinBy( link => link.Center.Distance( plate.Center ) ).Bone;
		}
	}

	/// <summary>Assigns the vertices of the belts to their bones. Each part of a continuous strip goes with the nearest link.</summary>
	private static void SkinLinks( List<VehicleMesh> meshes, MeshIslands islands, BeltSkin skin )
	{
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
			{
				ref var vertex = ref meshes[i].Vertices[v];
				var island = islands.GetIsland( i, v );
				if ( skin.IslandBones.TryGetValue( island, out var bone ) ) vertex.blendIndices = new Color32( bone, 0, 0, 0 );
				else if ( skin.Strips.TryGetValue( island, out var links ) )
				{
					var position = vertex.position;
					var nearest = links.MinBy( link => (link.Center - position).WithY( 0 ).LengthSquared );
					vertex.blendIndices = new Color32( nearest.Bone, 0, 0, 0 );
				}
			}
	}

	/// <summary>Finds the links in a model that has the body too, by the number of triangles and the position of their islands.</summary>
	/// <returns>The bounds of the islands.</returns>
	private static Dictionary<int, BBox> FindLinks( TrackShape tracks, List<VehicleMesh> meshes, MeshIslands islands )
	{
		var triangles = islands.CountTriangles( meshes );
		var near = islands.ComputeBounds( meshes, _ => true )
			.Where( part => MathF.Abs( MathF.Abs( part.Value.Center.y ) - tracks.RoadWheels[0].y ) < tracks.BeltWidth / 2 )
			.ToArray();
		if ( tracks.BandTriangles > 0 ) return near.Where( IsOfBand ).ToDictionary( part => part.Key, part => part.Value );

		var plates = near.Where( IsPlate ).ToArray();
		var pins = near.Where( IsPin );
		return plates.Concat( pins ).ToDictionary( part => part.Key, part => part.Value );

		// A bar, or a piece of the band between two bars, is almost as wide as the belt. A whole band is much longer than wide.
		bool IsOfBand( KeyValuePair<int, BBox> part )
		{
			var (count, size) = (triangles[part.Key], part.Value.Size);
			return (count == tracks.LinkTriangles.Pin || count == tracks.BandTriangles) && size.y > tracks.BeltWidth * 0.75f
				|| count == tracks.BandTriangles && size.x > tracks.BeltWidth * 3;
		}

		// A belt is at most two plates wide.
		bool IsPlate( KeyValuePair<int, BBox> part )
		{
			var count = triangles[part.Key];
			return (count == tracks.LinkTriangles.Plate || count == tracks.SecondPlateTriangles)
				&& part.Value.Size.y > tracks.BeltWidth / 4;
		}

		bool IsPin( KeyValuePair<int, BBox> part ) => triangles[part.Key] == tracks.LinkTriangles.Pin && plates.Any( plate =>
			(plate.Value.Center - part.Value.Center).WithY( 0 ).Length < plate.Value.Size.WithY( 0 ).Length * 0.75f );
	}

	/// <summary>Merges pins that lie next to each other across the belt, as some belts have several of them.</summary>
	private static List<PinRow> MergePinRows( IEnumerable<BeltPart> pins )
	{
		// Largest distance along the belt between pins of one row, in inches.
		const float RowTolerance = 2.5f;
		var rows = new List<List<BeltPart>>();
		foreach ( var pin in pins )
		{
			if ( rows.Find( row => (row[0].Center - pin.Center).WithY( 0 ).Length < RowTolerance ) is { } row ) row.Add( pin );
			else rows.Add( [pin] );
		}
		return [.. rows.Select( row => new PinRow(
			row.Select( pin => pin.Island ).ToArray(),
			row.Aggregate( Vector3.Zero, ( sum, pin ) => sum + pin.Center ) / row.Count ) )];
	}

	/// <summary>Sorts pins from each to the nearest of the rest. Starts at the lowest one and goes along the ground to the rear.</summary>
	private static List<PinRow> SortAlongBelt( List<PinRow> pins )
	{
		var belt = new List<PinRow> { pins.MinBy( pin => pin.Center.z ) };
		pins.Remove( belt[0] );
		while ( pins.Count > 0 )
		{
			var next = pins.MinBy( pin => pin.Center.Distance( belt[^1].Center ) );
			pins.Remove( next );
			belt.Add( next );
		}
		// The sign of the enclosed area tells the direction.
		var area = 0f;
		for ( var i = 0; i < belt.Count; i++ )
		{
			var (from, to) = (belt[i].Center, belt[(i + 1) % belt.Count].Center);
			area += from.x * to.z - to.x * from.z;
		}
		if ( area > 0 ) belt.Reverse();
		return belt;
	}
}
