using System;
using Source1.Mcv;

namespace Source1;

/// <summary>
/// Builds the wheels and belts of a tracked vehicle. Each link of a belt is a pin and the plate from there to the next pin, and each of
/// these is a patch of triangles by itself.
/// </summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// Builds the model of a vehicle's tracks. Every link gets a bone at its pin that points at the next pin. The links are numbered the
	/// way that the belt runs when the vehicle drives ahead.
	/// </summary>
	internal static Model BuildTracks( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ReadPiece( mount, shape, shape.Tracks.Piece ?? shape.Pieces[0] ).Meshes;
		if ( shape.Tracks.OtherPiece is { } other ) meshes.AddRange( ReadPiece( mount, shape, other ).Meshes );
		var bones = SkinTracks( shape.Tracks, meshes, name );
		if ( shape.Tracks.Piece is null ) meshes = WithoutBody( meshes );
		// Wheels from the body are only added now. Otherwise, what stays behind of a wheel that is one piece with its arm would be taken
		// for a part of the belt.
		if ( shape.Tracks.WheelsInBody )
		{
			var wheels = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
			SkinWheels( shape.Tracks, wheels );
			meshes = [.. meshes, .. WithoutBody( wheels )];
		}

		var builder = Model.Builder.WithName( name );
		builder.AddBones( bones.ToArray() );
		// The wheels go up and down by up to 10 inches.
		Draw( builder, meshes, BoundsOf( meshes ).Grow( 10 ) );
		return builder.Create();
	}

	/// <summary>Marks the wheels of tracks in a model that has the body too, so that they can be taken out of it.</summary>
	private static void SkinWheels( TrackShape tracks, List<VehicleMesh> meshes )
	{
		var rounds = tracks.Rounds.Select( ( round, i ) => (round, checked((byte)(i + 1))) ).ToArray();
		SkinRounds( meshes, new( meshes ), rounds, WheelsOnArms( tracks ) );
	}

	/// <summary>Names of the bones of the road wheels if each is one piece with its arm, and null otherwise.</summary>
	private static HashSet<string> WheelsOnArms( TrackShape tracks )
	{
		if ( !tracks.WheelsOnArms ) return null;
		return new[] { 1, -1 }
			.SelectMany( side => tracks.RoadWheels.Select( ( _, i ) => VehicleTracks.RoadWheelBone( side, i ) ) )
			.ToHashSet();
	}

	/// <summary>A pin or a plate of a belt, or a longer strip of it.</summary>
	/// <param name="Patch">Number of its patch.</param>
	/// <param name="Center">Center of the box around it.</param>
	/// <param name="Length">Size of that box, not counting its width, in inches.</param>
	private readonly record struct BeltPart( int Patch, Vector3 Center, float Length );

	/// <summary>Which bone each part of the belts goes with.</summary>
	private sealed class BeltSkin
	{
		/// <summary>The bone of every patch that goes with a single link.</summary>
		public readonly Dictionary<int, byte> BoneOf = [];
		/// <summary>For every patch that is a strip along many links, the links of its side: the middle of each and its bone.</summary>
		public readonly Dictionary<int, (Vector3 Middle, byte Bone)[]> Strips = [];
	}

	/// <summary>Gives every wheel and link its bone. What is in the same model and part of neither stays with the first bone.</summary>
	/// <returns>The bones, the body's first.</returns>
	private static List<ModelBuilder.Bone> SkinTracks( TrackShape tracks, List<VehicleMesh> meshes, string name )
	{
		var patches = new Patches( meshes );
		var links = tracks.Piece is null ? FindLinks( tracks, meshes, patches ) : null;
		var bones = new List<ModelBuilder.Bone> { new( VehicleShape.Body, null, Vector3.Zero, Rotation.Identity ) };
		var rounds = tracks.Rounds
			.Select( round => (round, AddTrackBone( bones, round.Bone, round.Center, Rotation.Identity )) )
			.ToArray();
		// Wheels from the body are marked already. What goes around them is all belt, even where it is nearer to a wheel's middle than the
		// teeth of the wheel reach.
		if ( !tracks.WheelsInBody ) SkinRounds( meshes, patches, rounds, WheelsOnArms( tracks ) );

		// Where the belt goes around a wheel, some of it lies in the space of that wheel. That part was given to the wheel above, and is
		// taken back here if the links are known.
		var belts = links ?? patches.Bounds( meshes, vertex => vertex.blendIndices.r == 0 );
		var triangles = patches.Triangles( meshes );
		// Without a number of triangles for the pins, the shorter parts of a belt are its pins.
		var arePinsShorter = links is null && tracks.Link.Pin == 0;
		var skin = new BeltSkin();
		foreach ( var side in new[] { 1, -1 } )
		{
			var parts = belts
				.Where( part => part.Value.Center.y * side > 0 )
				.Select( part => new BeltPart( part.Key, part.Value.Center, part.Value.Size.WithY( 0 ).Length ) )
				.ToArray();
			if ( parts.Length == 0 ) throw new InvalidDataException( $"{name}: one side has no belt." );
			var between = (parts.Min( part => part.Length ) + parts.Max( part => part.Length )) / 2;
			AddLinks( side, parts, part => arePinsShorter ? part.Length < between : triangles[part.Patch] == tracks.Link.Pin, bones, skin );
		}
		SkinLinks( meshes, patches, skin );
		return bones;
	}

	/// <summary>Adds a bone of the tracks.</summary>
	/// <returns>The number of the bone.</returns>
	private static byte AddTrackBone( List<ModelBuilder.Bone> bones, string bone, Vector3 position, Rotation rotation )
	{
		bones.Add( new( bone, VehicleShape.Body, position, rotation ) );
		return checked((byte)(bones.Count - 1));
	}

	/// <summary>
	/// Adds a bone for every link on one side, and finds out which of them each part of that side's belt goes with. A plate goes with the
	/// link whose middle is the nearest.
	/// </summary>
	/// <param name="side">1 for the left side, or -1 for the right one.</param>
	/// <param name="parts">The parts of that side's belt.</param>
	/// <param name="isPin">Says whether a part is a pin.</param>
	/// <param name="bones">The bones, to which the links' are added.</param>
	/// <param name="skin">Which bone each part goes with, to which that side's are added.</param>
	private static void AddLinks(
		int side, BeltPart[] parts, Func<BeltPart, bool> isPin, List<ModelBuilder.Bone> bones, BeltSkin skin )
	{
		var pins = InOrder( AcrossBelt( parts.Where( isPin ).Select( part => (part.Patch, part.Center) ) ) );
		Vector3 After( int pin ) => pins[(pin + 1) % pins.Count].Center;
		for ( var i = 0; i < pins.Count; i++ )
		{
			var bone = AddTrackBone(
				bones, VehicleTracks.LinkBone( side, i ), pins[i].Center, VehicleTracks.Facing( After( i ) - pins[i].Center ) );
			foreach ( var patch in pins[i].Patches ) skin.BoneOf[patch] = bone;
		}

		var links = Enumerable.Range( 0, pins.Count )
			.Select( i => (Middle: (pins[i].Center + After( i )) / 2, Bone: skin.BoneOf[pins[i].Patches[0]]) )
			.ToArray();
		var pitch = Enumerable.Range( 0, pins.Count ).Average( i => pins[i].Center.Distance( After( i ) ) );
		foreach ( var plate in parts.Where( part => !isPin( part ) ) )
		{
			if ( plate.Length > pitch * 6 ) skin.Strips[plate.Patch] = links;
			else skin.BoneOf[plate.Patch] = links.MinBy( link => link.Middle.Distance( plate.Center ) ).Bone;
		}
	}

	/// <summary>
	/// Gives the vertices of the belts their bones. A belt that is one strip, with its links only as teeth on it, goes around with
	/// whichever link each part of it is nearest to.
	/// </summary>
	private static void SkinLinks( List<VehicleMesh> meshes, Patches patches, BeltSkin skin )
	{
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
			{
				ref var vertex = ref meshes[i].Vertices[v];
				var patch = patches.Of( i, v );
				if ( skin.BoneOf.TryGetValue( patch, out var bone ) ) vertex.blendIndices = new Color32( bone, 0, 0, 0 );
				else if ( skin.Strips.TryGetValue( patch, out var links ) )
				{
					var position = vertex.position;
					var nearest = links.MinBy( link => (link.Middle - position).WithY( 0 ).LengthSquared );
					vertex.blendIndices = new Color32( nearest.Bone, 0, 0, 0 );
				}
			}
	}

	/// <summary>
	/// Finds the pins and plates of belts that are in the same model as the body, by how many triangles they have and where they are.
	/// </summary>
	/// <returns>The box around each of their patches.</returns>
	private static Dictionary<int, BBox> FindLinks( TrackShape tracks, List<VehicleMesh> meshes, Patches patches )
	{
		var triangles = patches.Triangles( meshes );
		var near = patches.Bounds( meshes, _ => true )
			.Where( part => MathF.Abs( MathF.Abs( part.Value.Center.y ) - tracks.RoadWheels[0].y ) < tracks.BeltWidth / 2 )
			.ToArray();
		if ( tracks.Band > 0 ) return near.Where( IsOfBand ).ToDictionary( part => part.Key, part => part.Value );

		var plates = near.Where( IsPlate ).ToArray();
		var pins = near.Where( IsPin );
		return plates.Concat( pins ).ToDictionary( part => part.Key, part => part.Value );

		// A bar, or a piece of the band between two bars, goes across most of the belt. A whole band is much longer than the belt is wide.
		bool IsOfBand( KeyValuePair<int, BBox> part )
		{
			var (count, size) = (triangles[part.Key], part.Value.Size);
			return (count == tracks.Link.Pin || count == tracks.Band) && size.y > tracks.BeltWidth * 0.75f
				|| count == tracks.Band && size.x > tracks.BeltWidth * 3;
		}

		// Two plates at most make up the width of a belt.
		bool IsPlate( KeyValuePair<int, BBox> part )
		{
			var count = triangles[part.Key];
			return (count == tracks.Link.Plate || count == tracks.OtherPlate) && part.Value.Size.y > tracks.BeltWidth / 4;
		}

		bool IsPin( KeyValuePair<int, BBox> part ) => triangles[part.Key] == tracks.Link.Pin && plates.Any( plate =>
			(plate.Value.Center - part.Value.Center).WithY( 0 ).Length < plate.Value.Size.WithY( 0 ).Length * 0.75f );
	}

	/// <summary>Puts pins together that are next to each other across the belt, as some belts have several of them.</summary>
	private static List<(int[] Patches, Vector3 Center)> AcrossBelt( IEnumerable<(int Patch, Vector3 Center)> pins )
	{
		// Pins that are no further apart than this along the belt, in inches, belong together.
		const float Same = 2.5f;
		var rows = new List<List<(int Patch, Vector3 Center)>>();
		foreach ( var pin in pins )
		{
			if ( rows.Find( row => (row[0].Center - pin.Center).WithY( 0 ).Length < Same ) is { } row ) row.Add( pin );
			else rows.Add( [pin] );
		}
		return [.. rows.Select( row => (
			row.Select( pin => pin.Patch ).ToArray(),
			row.Aggregate( Vector3.Zero, ( sum, pin ) => sum + pin.Center ) / row.Count) )];
	}

	/// <summary>
	/// Puts pins in the order that the belt goes, from each to the nearest of the rest. It starts at the lowest one and goes along the
	/// ground towards the back.
	/// </summary>
	private static List<(int[] Patches, Vector3 Center)> InOrder( List<(int[] Patches, Vector3 Center)> pins )
	{
		var belt = new List<(int[] Patches, Vector3 Center)> { pins.MinBy( pin => pin.Center.z ) };
		pins.Remove( belt[0] );
		while ( pins.Count > 0 )
		{
			var next = pins.MinBy( pin => pin.Center.Distance( belt[^1].Center ) );
			pins.Remove( next );
			belt.Add( next );
		}
		// The area that the belt goes around is positive in one direction and negative in the other.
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
