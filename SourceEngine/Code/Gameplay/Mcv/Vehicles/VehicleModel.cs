using System;
using Sandbox.ModelEditor.Nodes;
using Source1.Mcv;

namespace Source1;

/// <summary>Puts a vehicle's pieces together as one model that can be driven.</summary>
internal sealed class VehicleModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildVehicle( Host, shape, Path );
}

/// <summary>The same for what a tracked one runs on.</summary>
internal sealed class VehicleTrackModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildTracks( Host, shape, Path );
}

/// <summary>The same for its turret.</summary>
internal sealed class VehicleTurretModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildTurret( Host, shape, Path );
}

/// <summary>The same for one of its guns out in the open.</summary>
internal sealed class VehicleMountModelLoader( VehicleShape shape, MountShape gun ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildMount( Host, shape, gun, Path );
}

/// <summary>The same for a missile out of a launcher.</summary>
internal sealed class VehicleMissileModelLoader( VehicleShape shape, MountShape launcher ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildMissile( Host, shape, launcher, Path );
}

/// <summary>The same for its spade.</summary>
internal sealed class VehicleSpadeModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildSpade( Host, shape, Path );
}

/// <summary>The same for the mast of a forklift.</summary>
internal sealed class VehicleLiftModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildLift( Host, shape, Path );
}

/// <summary>The same for the rear half of a cyclo.</summary>
internal sealed class VehicleCycleModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildCycle( Host, shape, Path );
}

/// <summary>The same for the legs of a gun that fold.</summary>
internal sealed class VehicleFoldsModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildFolds( Host, shape, Path );
}

/// <summary>The same for a drawbar that swings.</summary>
internal sealed class VehicleDrawbarModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildDrawbar( Host, shape, Path );
}

/// <summary>The same for the motor on its stern, or its propeller.</summary>
internal sealed class VehicleMotorModelLoader( VehicleShape shape, bool isPropeller ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildMotor( Host, shape, isPropeller, Path );
}

/// <summary>The same for one of its oars.</summary>
internal sealed class VehicleOarModelLoader( VehicleShape shape ) : ResourceLoader<SourceGameMount>
{
	protected override object Load() => SourceModelBuilder.BuildOar( Host, shape, Path );
}

internal sealed partial class SourceModelBuilder
{
	private sealed record VehicleMesh( Material Material, SkinnedVertex[] Vertices, int[] Indices )
	{
		/// <summary>The triangles of it whose first corner is wanted, which is all of a patch or nothing of it.</summary>
		public VehicleMesh Only( Func<SkinnedVertex, bool> wanted )
		{
			var place = new Dictionary<int, int>();
			var kept = new List<int>();
			for ( var corner = 0; corner < Indices.Length; corner += 3 )
			{
				if ( !wanted( Vertices[Indices[corner]] ) ) continue;
				for ( var i = corner; i < corner + 3; i++ )
				{
					if ( !place.TryGetValue( Indices[i], out var at ) ) place.Add( Indices[i], at = place.Count );
					kept.Add( at );
				}
			}
			var vertices = new SkinnedVertex[place.Count];
			foreach ( var (from, to) in place ) vertices[to] = Vertices[from];
			return this with { Vertices = vertices, Indices = kept.ToArray() };
		}
	}

	/// <summary>
	/// The game's vehicles only ever stand there, so their models have no bones. But a wheel touches nothing else, so each is a patch
	/// of triangles by itself, and what lies wholly in the space of a wheel is what turns with it.
	/// </summary>
	internal static Model BuildVehicle( SourceGameMount mount, VehicleShape shape, string name )
	{
		if ( shape.Bike is not null ) return BuildBike( mount, shape, name );
		var builder = Model.Builder.WithName( name );
		var bones = shape.Bones;
		var rounds = shape.Rounds.Select( round => (Round: round, Bone: (byte)Array.FindIndex( bones, bone => bone.Name == round.Bone )) ).ToArray();

		var meshes = new List<VehicleMesh>();
		// With the tracks, the turret and the guns, which are drawn by models of their own. Clicking those in the editor should pick this one.
		var all = new List<VehicleMesh>();
		var hulls = new List<Vector3[]>();
		string surface = null;
		void AddHulls( SourceModel source, Transform place, BBox[] only = null )
		{
			if ( source.Source.Physics?.Solids.FirstOrDefault() is not { } solid ) return;
			surface ??= solid.SurfaceProperty;
			hulls.AddRange( solid.Convexes.Select( convex => convex.Select( point => place.PointToWorld( point ) ).ToArray() )
				.Where( hull => only?.Any( box => box.Contains( BBox.FromPoints( hull ) ) ) != false ) );
		}
		foreach ( var piece in shape.Pieces )
		{
			var (source, place, read) = ReadPiece( mount, shape, piece );
			all.AddRange( read );
			foreach ( var gun in shape.Mounts.Where( gun => gun.Piece is null && piece == shape.Pieces[0] ) )
			{
				SkinGun( read, gun );
				read = OfBody( read, true );
			}
			if ( shape.Spade is { } spade && piece == shape.Pieces[0] )
			{
				SkinPatches( read, spade.BoneOf );
				read = OfBody( read, true );
			}
			if ( shape.Cycle is { } cycle && piece == shape.Pieces[0] )
			{
				SkinPatches( read, cycle.BoneOf );
				read = OfBody( read, true );
			}
			if ( shape.Trailer is { Path: not null } trailer && piece == shape.Pieces[0] )
			{
				SkinPatches( read, trailer.BoneOf );
				read = OfBody( read, true );
			}
			if ( shape.Trailer is { FoldsPath: not null } legs && piece == shape.Pieces[0] )
			{
				SkinPatches( read, legs.FoldOf );
				read = OfBody( read, true );
			}
			if ( shape.Lift is { } lift && piece == shape.Pieces[0] )
			{
				SkinPatches( read, lift.BoneOf );
				read = OfBody( read, true );
			}
			if ( shape.Tracks is { Piece: null } && piece == shape.Pieces[0] )
			{
				SkinTracks( shape.Tracks, read, name );
				read = OfBody( read, true );
				if ( rounds.Length > 0 ) SkinRounds( read, new( read ), rounds );
			}
			else if ( shape.Tracks is { WheelsInBody: true } && piece == shape.Pieces[0] )
			{
				SkinWheels( shape.Tracks, read );
				read = OfBody( read, true );
			}
			else SkinRounds( read, new( read ), rounds );
			meshes.AddRange( read );
			if ( piece.Solid ) AddHulls( source, place );
		}
		foreach ( var own in shape.Mounts.Select( gun => gun.Piece ).OfType<VehicleShape.Piece>() )
		{
			var (source, place, read) = ReadPiece( mount, shape, own );
			all.AddRange( read );
			AddHulls( source, place, own.Only );
		}
		foreach ( var added in shape.Mounts.SelectMany( gun => gun.Added.Concat( gun.AddedTurning ) ).Concat( shape.Turret?.Top?.Added ?? [] ) )
			all.AddRange( ReadPiece( mount, shape, added ).Meshes );
		hulls.RemoveAll( hull => shape.IsLoose( BBox.FromPoints( hull ) ) );
		if ( meshes.Count == 0 )
			throw new InvalidDataException( $"{name}: none of the vehicle's pieces has anything to show." );

		var bounds = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		// The wheels hang lower than this when it is off the ground.
		bounds.Mins.z -= shape.WheelRadius;
		// Those of a trailer hardly do, and the spades of a gun are in the ground.
		if ( shape.Trailer is not null ) bounds.Mins.z = -3;
		foreach ( var belts in new[] { shape.Tracks?.Piece, shape.Tracks?.OtherPiece }.OfType<VehicleShape.Piece>() ) all.AddRange( ReadPiece( mount, shape, belts ).Meshes );
		foreach ( var piece in shape.Turret?.Pieces ?? [] ) all.AddRange( ReadPiece( mount, shape, piece ).Meshes );
		if ( shape.Paint is { Panels.Length: > 0 } paint ) meshes = ApartPanels( meshes, paint );
		AddBones( builder, bones, meshes, VehicleShape.Body );
		foreach ( var (_, vertices, indices) in all ) builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
		Draw( builder, meshes, bounds );

		// The wheels hold it up by themselves. What else is near the ground would catch on every bump.
		var body = builder.AddBody( shape.Mass, mount.GetSurface( surface, name ) );
		foreach ( var hull in hulls.Where( hull => !shape.Rounds.Any( round => round.Contains( BBox.FromPoints( hull ).Center ) ) ) )
		{
			var raised = hull.Select( point => point.WithZ( MathF.Max( point.z, shape.FloorAt( point.x ) ) ) ).ToArray();
			// Nothing is left of one that was all below that.
			if ( shape.Tracks is null || BBox.FromPoints( raised ).Size.z > 8 ) AddConvex( body, raised );
		}
		if ( shape.Tracks is not null ) AddConvex( body, Belly( shape, hulls ) );
		// It is as good as round, so it needn't turn with what can be seen of it.
		if ( shape.Turret is { } turret )
			foreach ( var part in turret.Solids ) AddConvex( body, part );
		builder.WithMass( shape.Mass );
		AddEnd( builder, mount, shape );
		return builder.Create();
	}

	private static (SourceModel Source, Transform Place, List<VehicleMesh> Meshes) ReadPiece( SourceGameMount mount, VehicleShape shape, VehicleShape.Piece piece )
	{
		var source = mount.ReadSourceModel( piece.Path );
		// Where one with a place of its own goes was measured in its file, which the loader turns ahead for whoever uses it as it is.
		var place = piece.At is { } at ? new Transform( at, piece.Turn?.ToRotation() ?? Rotation.FromYaw( piece.Yaw ), piece.Scale ?? Vector3.One )
			: new Transform( shape.Offset, Rotation.FromYaw( shape.Yaw + piece.Yaw ) ).ToWorld( GetPose( source ) );
		var meshes = new SourceModelBuilder( mount, piece.Path ).ReadVehicleMeshes( source, place, piece );
		var omitted = piece == shape.Pieces[0] ? [.. shape.Omitted, .. piece.Omitted ?? []] : piece.Omitted ?? [];
		if ( omitted.Length > 0 || piece.Only is not null )
		{
			SkinPatches( meshes, part => omitted.Any( box => box.Contains( part ) ) || piece.Only?.Any( box => box.Contains( part ) ) == false ? (byte)1 : (byte)0 );
			meshes = OfBody( meshes, true );
		}
		return (source, place, meshes);
	}

	/// <summary>Gives painted panels a material of their own, so that they can take on a colour without the rest.</summary>
	private static List<VehicleMesh> ApartPanels( List<VehicleMesh> meshes, PaintShape paint )
	{
		var patches = new Patches( meshes );
		var sizes = patches.Bounds( meshes, _ => true );
		var apart = new List<VehicleMesh>();
		Material panels = null;
		for ( var i = 0; i < meshes.Count; i++ )
		{
			var mesh = meshes[i];
			if ( !System.IO.Path.GetFileNameWithoutExtension( mesh.Material.Name ).Equals( paint.Material, StringComparison.OrdinalIgnoreCase ) )
			{
				apart.Add( mesh );
				continue;
			}
			bool IsPanel( int corner )
			{
				var (a, b, c) = (mesh.Indices[corner], mesh.Indices[corner + 1], mesh.Indices[corner + 2]);
				var middle = (mesh.Vertices[a].texcoord + mesh.Vertices[b].texcoord + mesh.Vertices[c].texcoord) / 3;
				var (x, y) = (middle.x - MathF.Floor( middle.x ), middle.y - MathF.Floor( middle.y ));
				var size = sizes.TryGetValue( patches.Of( i, a ), out var box ) ? MathF.Max( box.Size.x, MathF.Max( box.Size.y, box.Size.z ) ) : 0;
				bool IsIn( Vector4 area ) => x >= area.x && y >= area.y && x <= area.z && y <= area.w;
				return !paint.Bare.Any( IsIn ) && paint.Panels.Any( panel => size >= panel.Size && IsIn( panel.Area ) );
			}
			var corners = Enumerable.Range( 0, mesh.Indices.Length / 3 ).Select( triangle => triangle * 3 ).ToLookup( IsPanel );
			VehicleMesh Of( bool isPanel ) => mesh with { Indices = [.. corners[isPanel].SelectMany( corner => mesh.Indices.Skip( corner ).Take( 3 ) )] };
			if ( corners[false].Any() ) apart.Add( Of( false ).Only( _ => true ) );
			if ( !corners[true].Any() ) continue;
			panels ??= mesh.Material.CreateCopy( mesh.Material.Name.Replace( paint.Material, $"{paint.Material}{VehiclePaint.PanelSuffix}", StringComparison.OrdinalIgnoreCase ) );
			apart.Add( Of( true ).Only( _ => true ) with { Material = panels } );
		}
		return apart;
	}

	/// <summary>Models that go with one bone, all of them but the rounds on their belts, which have bones of their own.</summary>
	private static IEnumerable<VehicleMesh> ReadAdded( SourceGameMount mount, VehicleShape shape, VehicleShape.Piece[] pieces, byte bone, VehicleShape.Bone[] bones = null )
	{
		for ( var i = 0; i < pieces.Length; i++ )
		{
			var belt = pieces[i].Belt is null || bones is null ? 0 : Array.FindIndex( bones, other => other.Name == VehicleShape.BeltBone( i, 0 ) );
			if ( belt > 0 ) GunClip.Of( mount, pieces[i].Path, pieces[i].Belt );
			foreach ( var mesh in ReadPiece( mount, shape, pieces[i] ).Meshes )
				yield return mesh with { Vertices = [.. mesh.Vertices.Select( vertex => vertex with
				{
					blendIndices = new Color32( belt > 0 && vertex.blendIndices.g > 0 ? (byte)(belt + vertex.blendIndices.g - 1) : bone, 0, 0, 0 )
				} )] };
		}
	}

	/// <summary>Lets what goes with a bone be seen from behind too.</summary>
	private static VehicleMesh WithBack( VehicleMesh mesh, byte bone )
	{
		var back = mesh.Only( vertex => vertex.blendIndices.r == bone );
		if ( back.Indices.Length == 0 ) return mesh;
		var vertices = back.Vertices.Select( vertex => vertex with
		{
			normal = -vertex.normal,
			tangent = new Vector4( vertex.tangent.x, vertex.tangent.y, vertex.tangent.z, -vertex.tangent.w )
		} );
		// The other way round, starting after those that it has.
		var indices = back.Indices.Reverse().Select( index => index + mesh.Vertices.Length );
		return mesh with { Vertices = [.. mesh.Vertices, .. vertices], Indices = [.. mesh.Indices, .. indices] };
	}

	/// <summary>Gives each patch of touching triangles to the bone that goes with the space it takes up.</summary>
	private static void SkinPatches( List<VehicleMesh> meshes, Func<BBox, byte> boneOf )
	{
		var patches = new Patches( meshes );
		var bones = patches.Bounds( meshes, _ => true ).ToDictionary( part => part.Key, part => boneOf( part.Value ) );
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
				// Some vertices are in no triangle at all.
				meshes[i].Vertices[v].blendIndices = new Color32( bones.GetValueOrDefault( patches.Of( i, v ) ), 0, 0, 0 );
	}

	/// <summary>What goes with the first bone, which is the body's, or what doesn't.</summary>
	private static List<VehicleMesh> OfBody( List<VehicleMesh> meshes, bool isWanted ) =>
		[.. meshes.Select( mesh => mesh.Only( vertex => vertex.blendIndices.r == 0 == isWanted ) ).Where( mesh => mesh.Indices.Length > 0 ).Select( mesh => isWanted ? AllOfBody( mesh ) : mesh )];

	/// <summary>
	/// A triangle goes by its first corner, so one that is cut through at the edge of a wheel can keep corners that were given to the wheel. Those that
	/// stay with the body go with its bone, or they would follow whichever of the body's own bones has the wheel's number, and sweep through it.
	/// </summary>
	private static VehicleMesh AllOfBody( VehicleMesh mesh ) => mesh with { Vertices = [.. mesh.Vertices.Select( vertex => vertex with { blendIndices = default } )] };

	/// <summary>
	/// The engine takes a model to be no bigger than the space between its bones, and leaves out all of it when that isn't in view. So the large
	/// parts have one more at each corner of what goes with them.
	/// </summary>
	private static void AddBones( ModelBuilder builder, VehicleShape.Bone[] bones, List<VehicleMesh> meshes, params string[] large )
	{
		var all = bones.Select( bone => new ModelBuilder.Bone( bone.Name, bone.Parent, bone.Rest.Position, bone.Rest.Rotation ) ).ToList();
		foreach ( var part in large )
		{
			var index = Array.FindIndex( bones, bone => bone.Name == part );
			var points = meshes.SelectMany( mesh => mesh.Vertices ).Where( vertex => vertex.blendIndices.r == index ).Select( vertex => vertex.position ).ToArray();
			if ( points.Length > 0 )
				all.AddRange( BBox.FromPoints( points ).Corners.Select( ( corner, i ) => new ModelBuilder.Bone( $"{part}_corner_{i + 1}", part, corner, Rotation.Identity ) ) );
		}
		builder.AddBones( all.ToArray() );
	}

	/// <summary>How low the box of something that dips goes. Not into the ground, as whatever puts it down holds it up by as much as its box reaches below that.</summary>
	private static float Low( float lowest, float dip ) => MathF.Max( lowest - dip, MathF.Min( lowest, 0 ) );

	private static void Draw( ModelBuilder builder, List<VehicleMesh> meshes, BBox bounds )
	{
		foreach ( var (material, vertices, indices) in meshes )
		{
			var mesh = new Mesh( material ) { Bounds = bounds };
			mesh.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
			mesh.CreateIndexBuffer( indices.Length, indices );
			builder.AddMesh( mesh );
		}
		builder.WithViewBounds( bounds );
	}

	/// <summary>What is between the tracks, down to the clearance that the real one has.</summary>
	private static Vector3[] Belly( VehicleShape shape, List<Vector3[]> hulls )
	{
		var body = BBox.FromPoints( hulls.SelectMany( hull => hull ) );
		var half = shape.FrontWheel.y - shape.WheelWidth / 2;
		var top = shape.FloorAt( body.Maxs.x ) + 4;
		return [.. new[] { body.Mins.x, shape.RearWheel.x, shape.FrontWheel.x, body.Maxs.x }.SelectMany( x => new[] { half, -half }
			.SelectMany( y => new Vector3[] { new( x, y, shape.FloorAt( x ) ), new( x, y, top ) } ) )];
	}

	/// <summary>
	/// The wheels and belts of a tracked vehicle. Every link of a belt is a patch of triangles by itself as well: a pin, and the plate from there to the
	/// next pin. Each gets a bone at its pin that points at the next one, numbered the way that the belt runs when it drives ahead.
	/// </summary>
	internal static Model BuildTracks( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ReadPiece( mount, shape, shape.Tracks.Piece ?? shape.Pieces[0] ).Meshes;
		if ( shape.Tracks.OtherPiece is { } other ) meshes.AddRange( ReadPiece( mount, shape, other ).Meshes );
		var bones = SkinTracks( shape.Tracks, meshes, name );
		if ( shape.Tracks.Piece is null ) meshes = OfBody( meshes, false );
		// The wheels from the body come in only now, so that what stays behind of a wheel that is one piece with its arm isn't taken for belt.
		if ( shape.Tracks.WheelsInBody )
		{
			var wheels = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
			SkinWheels( shape.Tracks, wheels );
			meshes = [.. meshes, .. OfBody( wheels, false )];
		}

		var builder = Model.Builder.WithName( name );
		builder.AddBones( bones.ToArray() );
		// The wheels go up and down by this much.
		Draw( builder, meshes, BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) ).Grow( 10 ) );
		return builder.Create();
	}

	/// <summary>Marks the wheels of tracks in a model that has the body too, so that they can be taken out of it.</summary>
	private static void SkinWheels( TrackShape tracks, List<VehicleMesh> meshes ) =>
		SkinRounds( meshes, new( meshes ), tracks.Rounds.Select( ( round, i ) => (round, checked((byte)(i + 1))) ).ToArray(), OnArms( tracks ) );

	/// <summary>The bones of the road wheels, if each is one piece with its arm.</summary>
	private static HashSet<string> OnArms( TrackShape tracks ) => tracks.WheelsOnArms
		? new[] { 1, -1 }.SelectMany( side => tracks.RoadWheels.Select( ( _, i ) => VehicleTracks.RoadWheelBone( side, i ) ) ).ToHashSet() : null;

	/// <summary>
	/// Gives every wheel and link its bone. What is in the same model and part of neither stays with the first one. A belt that is one strip, with
	/// its links only as teeth on it, goes round with whichever link each part of it is nearest.
	/// </summary>
	private static List<ModelBuilder.Bone> SkinTracks( TrackShape tracks, List<VehicleMesh> meshes, string name )
	{
		var patches = new Patches( meshes );
		var links = tracks.Piece is null ? FindLinks( tracks, meshes, patches ) : null;
		var bones = new List<ModelBuilder.Bone> { new( VehicleShape.Body, null, Vector3.Zero, Rotation.Identity ) };
		byte AddBone( string bone, Vector3 position, Rotation rotation )
		{
			bones.Add( new( bone, VehicleShape.Body, position, rotation ) );
			return checked((byte)(bones.Count - 1));
		}

		var rounds = tracks.Rounds.Select( round => (round, AddBone( round.Bone, round.Center, Rotation.Identity )) ).ToArray();
		// Wheels from the body are marked already. What goes round them is all belt, even where it is nearer a wheel's middle than its teeth reach.
		if ( !tracks.WheelsInBody ) SkinRounds( meshes, patches, rounds, OnArms( tracks ) );

		var boneOf = new Dictionary<int, byte>();
		var strips = new Dictionary<int, (Vector3 Middle, byte Bone)[]>();
		// Where the belt goes round a wheel, some of it lies in the space of that wheel.
		var rest = links ?? patches.Bounds( meshes, vertex => vertex.blendIndices.r == 0 );
		var triangles = patches.Triangles( meshes );
		foreach ( var side in new[] { 1, -1 } )
		{
			var parts = rest.Where( part => part.Value.Center.y * side > 0 ).Select( part => (Patch: part.Key, part.Value.Center, Length: part.Value.Size.WithY( 0 ).Length) ).ToArray();
			if ( parts.Length == 0 ) throw new InvalidDataException( $"{name}: one side has no belt." );
			var between = (parts.Min( part => part.Length ) + parts.Max( part => part.Length )) / 2;
			bool IsPin( int patch, float length ) => links is null && tracks.Link.Pin == 0 ? length < between : triangles[patch] == tracks.Link.Pin;
			var pins = InOrder( AcrossBelt( parts.Where( part => IsPin( part.Patch, part.Length ) ).Select( part => (part.Patch, part.Center) ) ) );
			Vector3 After( int pin ) => pins[(pin + 1) % pins.Count].Center;
			for ( var i = 0; i < pins.Count; i++ )
			{
				var bone = AddBone( VehicleTracks.LinkBone( side, i ), pins[i].Center, VehicleTracks.Facing( After( i ) - pins[i].Center ) );
				foreach ( var patch in pins[i].Patches ) boneOf[patch] = bone;
			}
			var spans = Enumerable.Range( 0, pins.Count ).Select( i => (Middle: (pins[i].Center + After( i )) / 2, Bone: boneOf[pins[i].Patches[0]]) ).ToArray();
			var pitch = Enumerable.Range( 0, pins.Count ).Average( i => pins[i].Center.Distance( After( i ) ) );
			foreach ( var plate in parts.Where( part => !IsPin( part.Patch, part.Length ) ) )
			{
				if ( plate.Length > pitch * 6 ) strips[plate.Patch] = spans;
				else boneOf[plate.Patch] = spans.MinBy( span => span.Middle.Distance( plate.Center ) ).Bone;
			}
		}
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
				if ( boneOf.TryGetValue( patches.Of( i, v ), out var bone ) ) meshes[i].Vertices[v].blendIndices = new Color32( bone, 0, 0, 0 );
				else if ( strips.TryGetValue( patches.Of( i, v ), out var near ) )
				{
					var position = meshes[i].Vertices[v].position;
					meshes[i].Vertices[v].blendIndices = new Color32( near.MinBy( link => (link.Middle - position).WithY( 0 ).LengthSquared ).Bone, 0, 0, 0 );
				}
		return bones;
	}

	/// <summary>The pins and plates of belts that are in the same model as the body, by how many triangles they have and where they are.</summary>
	private static Dictionary<int, BBox> FindLinks( TrackShape tracks, List<VehicleMesh> meshes, Patches patches )
	{
		var triangles = patches.Triangles( meshes );
		var near = patches.Bounds( meshes, _ => true )
			.Where( part => MathF.Abs( MathF.Abs( part.Value.Center.y ) - tracks.RoadWheels[0].y ) < tracks.BeltWidth / 2 ).ToArray();
		if ( tracks.Band > 0 )
			return near.Where( part => (triangles[part.Key] == tracks.Link.Pin || triangles[part.Key] == tracks.Band) && part.Value.Size.y > tracks.BeltWidth * 0.75f
				|| triangles[part.Key] == tracks.Band && part.Value.Size.x > tracks.BeltWidth * 3 )
				.ToDictionary( part => part.Key, part => part.Value );
		// Two plates at most make up the width of a belt.
		var plates = near.Where( part => (triangles[part.Key] == tracks.Link.Plate || triangles[part.Key] == tracks.OtherPlate) && part.Value.Size.y > tracks.BeltWidth / 4 ).ToArray();
		var pins = near.Where( part => triangles[part.Key] == tracks.Link.Pin && plates.Any( plate =>
			(plate.Value.Center - part.Value.Center).WithY( 0 ).Length < plate.Value.Size.WithY( 0 ).Length * 0.75f ) );
		return plates.Concat( pins ).ToDictionary( part => part.Key, part => part.Value );
	}

	/// <summary>Some belts have several pins next to each other, which go together.</summary>
	private static List<(int[] Patches, Vector3 Center)> AcrossBelt( IEnumerable<(int Patch, Vector3 Center)> pins )
	{
		const float Same = 2.5f;
		var rows = new List<List<(int Patch, Vector3 Center)>>();
		foreach ( var pin in pins )
		{
			if ( rows.Find( row => (row[0].Center - pin.Center).WithY( 0 ).Length < Same ) is { } row ) row.Add( pin );
			else rows.Add( [pin] );
		}
		return [.. rows.Select( row => (row.Select( pin => pin.Patch ).ToArray(), row.Aggregate( Vector3.Zero, ( sum, pin ) => sum + pin.Center ) / row.Count) )];
	}

	/// <summary>
	/// A turret is a model by itself, in which the gun, the barrel and the gun on its roof are patches of triangles of their own. Each gets a bone at the
	/// point that it turns about. What hangs between the turret and the barrel goes along with the gun the more, the nearer to the barrel it is.
	/// </summary>
	internal static Model BuildTurret( SourceGameMount mount, VehicleShape shape, string name )
	{
		var turret = shape.Turret;
		var meshes = turret.Pieces.SelectMany( piece => ReadPiece( mount, shape, piece ).Meshes ).ToList();
		var bones = turret.Bones;
		byte Bone( string bone ) => (byte)Array.FindIndex( bones, other => other.Name == bone );
		var (turn, gun, barrel) = (Bone( TurretShape.Turn ), Bone( TurretShape.Gun ), Bone( TurretShape.Barrel ));
		var patches = new Patches( meshes );
		var beside = turret.Beside.Select( patches.Outside ).ToArray();
		var boxes = patches.Bounds( meshes, _ => true );
		var parts = boxes.ToDictionary( part => part.Key, part => BoneOf( part.Key, part.Value ) );

		byte BoneOf( int patch, BBox box )
		{
			if ( turret.Tray?.Contains( box ) == true ) return Bone( TurretShape.LoadingTray );
			if ( turret.IsInBoxes )
			{
				if ( Array.FindIndex( turret.Barrels, part => part.Contains( box ) ) is >= 0 and var sliding ) return Bone( sliding == 0 ? TurretShape.Barrel : TurretShape.OtherBarrel );
				if ( turret.Sliding.Any( part => part.Contains( box ) ) ) return barrel;
				if ( turret.Tilting.Any( part => part.Contains( box ) ) || turret.Strut?.Contains( box ) == true ) return gun;
			}
			else
			{
				if ( box.Mins.x > turret.Collar ) return barrel;
				if ( box.Maxs.x > turret.Collar || beside.Any( outside => !outside.Contains( patch ) ) ) return gun;
			}
			if ( turret.Top is not { } top ) return turn;
			if ( top.Gun.Contains( box ) ) return Bone( TurretShape.TopGun );
			var reach = new[] { box.Mins, box.Maxs, box.Mins.WithX( box.Maxs.x ), box.Maxs.WithX( box.Mins.x ) }.Max( corner => (corner - top.Hatch).WithZ( 0 ).Length );
			if ( box.Mins.z < top.Hatch.z || reach > top.Radius ) return turn;
			var isLid = box.Maxs.z <= top.LidTop && box.Mins.z >= top.LidBottom && (box.Center - top.Hatch).WithZ( 0 ).Length <= top.LidRadius;
			return Bone( isLid ? TurretShape.Lid : TurretShape.TopTurn );
		}

		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
			{
				ref var vertex = ref meshes[i].Vertices[v];
				// Some vertices are in no triangle at all.
				var bone = parts.GetValueOrDefault( patches.Of( i, v ), turn );
				vertex.blendIndices = new Color32( bone, turn, 0, 0 );
				if ( bone == gun && turret.Strut is { } strut && strut.Contains( vertex.position ) && boxes.TryGetValue( patches.Of( i, v ), out var whole ) && strut.Contains( whole ) )
				{
					var up = (byte)(((vertex.position.z - whole.Mins.z) / whole.Size.z).Clamp( 0, 1 ) * 255);
					vertex.blendWeights = new Color32( up, (byte)(255 - up), 0, 0 );
					continue;
				}
				if ( bone != gun || turret.IsInBoxes || beside.Any( outside => !outside.Contains( patches.Of( i, v ) ) ) ) continue;
				var share = (byte)(((vertex.position.x - turret.Trunnion.x) / (turret.Collar - turret.Trunnion.x)).Clamp( 0, 1 ) * 255);
				vertex.blendWeights = new Color32( share, (byte)(255 - share), 0, 0 );
			}

		if ( turret.Top is not null )
		{
			// The game's lids are always shut, so they have no inside.
			meshes = [.. meshes.Select( mesh => WithBack( mesh, Bone( TurretShape.Lid ) ) )];
			meshes.AddRange( ReadAdded( mount, shape, turret.Top.Added, Bone( TurretShape.TopGun ), bones ) );
		}

		// A gun that the model has up comes down level, with all that goes up and down with it.
		if ( turret.Raised != 0 )
		{
			var down = Rotation.FromPitch( turret.Raised );
			var raised = new[] { gun, barrel, Bone( TurretShape.OtherBarrel ) };
			foreach ( var (_, vertices, _) in meshes )
				for ( var v = 0; v < vertices.Length; v++ )
				{
					if ( !raised.Contains( vertices[v].blendIndices.r ) ) continue;
					vertices[v].position = turret.Trunnion + down * (vertices[v].position - turret.Trunnion);
					vertices[v].normal = down * vertices[v].normal;
					var tangent = vertices[v].tangent;
					vertices[v].tangent = new Vector4( down * new Vector3( tangent.x, tangent.y, tangent.z ), tangent.w );
				}
		}

		var builder = Model.Builder.WithName( name );
		AddBones( builder, bones, meshes, TurretShape.Turn, TurretShape.Gun, TurretShape.Barrel, TurretShape.OtherBarrel, TurretShape.TopGun );
		// Wherever it points.
		var rest = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		var reach = turret.Muzzle.x - turret.Ring.x + 10;
		Draw( builder, meshes, new( new Vector3( turret.Ring.x - reach, turret.Ring.y - reach, Low( rest.Mins.z, reach / 4 ) ), new Vector3( turret.Ring.x + reach, turret.Ring.y + reach, rest.Maxs.z + reach / 2 ) ) );
		return builder.Create();
	}

	/// <summary>Brings what goes up and down with a gun that the model has up down level.</summary>
	private static void Level( List<VehicleMesh> meshes, MountShape gun )
	{
		if ( gun.Raised == 0 ) return;
		var down = Rotation.FromPitch( gun.Raised );
		var rod = Array.FindIndex( gun.Bones, bone => bone.Name == MountShape.Rod );
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				if ( vertices[v].blendIndices.r < 2 || vertices[v].blendIndices.r == rod ) continue;
				vertices[v].position = gun.Levelled( vertices[v].position );
				vertices[v].normal = down * vertices[v].normal;
				var tangent = vertices[v].tangent;
				vertices[v].tangent = new Vector4( down * new Vector3( tangent.x, tangent.y, tangent.z ), tangent.w );
			}
	}

	/// <summary>The first of the missiles on a launcher, from its nose.</summary>
	internal static Model BuildMissile( SourceGameMount mount, VehicleShape shape, MountShape launcher, string name )
	{
		var meshes = ReadPiece( mount, shape, launcher.Piece ?? shape.Pieces[0] ).Meshes;
		SkinGun( meshes, launcher );
		Level( meshes, launcher );
		var (missiles, tip) = (launcher.Missiles, launcher.Missiles.Tips[0]);
		meshes = [.. meshes.Select( mesh => mesh.Only( vertex => vertex.blendIndices.r == MountShape.Missile && MathF.Abs( vertex.position.y - tip.y ) <= missiles.Box.Maxs.y ) ).Where( mesh => mesh.Indices.Length > 0 )];
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is no missile where it should be." );
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				vertices[v].position -= tip;
				vertices[v].blendIndices = default;
			}
		var builder = Model.Builder.WithName( name );
		AddBones( builder, [new( VehicleShape.Body, null, Transform.Zero )], meshes, VehicleShape.Body );
		Draw( builder, meshes, BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) ) );
		return builder.Create();
	}

	/// <summary>A gun out in the open, with what it stands on if that is in the same model.</summary>
	internal static Model BuildMount( SourceGameMount mount, VehicleShape shape, MountShape gun, string name )
	{
		var meshes = ReadPiece( mount, shape, gun.Piece ?? shape.Pieces[0] ).Meshes;
		SkinGun( meshes, gun );
		if ( gun.Piece is null ) meshes = OfBody( meshes, false );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is no gun where it should be." );
		meshes = [.. meshes.Select( mesh => mesh.Only( vertex => vertex.blendIndices.r != MountShape.Missile ) ).Where( mesh => mesh.Indices.Length > 0 )];
		Level( meshes, gun );
		// A strut goes along with the gun the more, the higher up it is.
		var strut = gun.Strut;
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				if ( strut.Size.z <= 0 || !strut.Contains( vertices[v].position ) ) continue;
				var share = (byte)((vertices[v].position.z - strut.Mins.z) / strut.Size.z * 255);
				vertices[v].blendIndices = new Color32( 2, 1, 0, 0 );
				vertices[v].blendWeights = new Color32( share, (byte)(255 - share), 0, 0 );
			}

		meshes.AddRange( ReadAdded( mount, shape, gun.Added, 2, gun.Bones ) );
		meshes.AddRange( ReadAdded( mount, shape, gun.AddedTurning, 1 ) );

		if ( gun.Facing != 0 )
		{
			var ahead = Rotation.FromYaw( -gun.Facing );
			foreach ( var (_, vertices, _) in meshes )
				for ( var v = 0; v < vertices.Length; v++ )
				{
					if ( vertices[v].blendIndices.r == 0 ) continue;
					vertices[v].position = gun.Axis + ahead * (vertices[v].position - gun.Axis);
					vertices[v].normal = ahead * vertices[v].normal;
					var tangent = vertices[v].tangent;
					vertices[v].tangent = new Vector4( ahead * new Vector3( tangent.x, tangent.y, tangent.z ), tangent.w );
				}
		}
		var builder = Model.Builder.WithName( name );
		AddBones( builder, gun.Bones, meshes, MountShape.Turn, MountShape.Tilt, MountShape.Barrel, MountShape.Rod );
		// Wherever it points.
		var rest = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		var reach = rest.Corners.Max( corner => (corner - gun.Axis).WithZ( 0 ).Length );
		Draw( builder, meshes, new( new Vector3( gun.Axis.x - reach, gun.Axis.y - reach, Low( rest.Mins.z, reach / 2 ) ), new Vector3( gun.Axis.x + reach, gun.Axis.y + reach, rest.Maxs.z + reach ) ) );
		return builder.Create();
	}

	/// <summary>The spade out of the vehicle's model, with the cylinders that move it.</summary>
	internal static Model BuildSpade( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
		SkinPatches( meshes, shape.Spade.BoneOf );
		meshes = OfBody( meshes, false );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is no spade where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Spade.Bones, meshes, SpadeShape.Blade );
		// Up or down.
		var rest = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		var reach = rest.Corners.Max( corner => (corner - shape.Spade.Hinge).WithY( 0 ).Length );
		var hinge = shape.Spade.Hinge;
		Draw( builder, meshes, new( new Vector3( hinge.x - reach, rest.Mins.y, hinge.z - reach ), new Vector3( hinge.x + reach, rest.Maxs.y, hinge.z + reach ) ) );
		return builder.Create();
	}

	/// <summary>The forks and the inner mast out of a forklift's model.</summary>
	internal static Model BuildLift( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
		SkinPatches( meshes, shape.Lift.BoneOf );
		meshes = OfBody( meshes, false );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there are no forks where they should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Lift.Bones, meshes, LiftShape.ForkBone, LiftShape.MastBone );
		// As far up as they go.
		var rest = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		Draw( builder, meshes, rest.AddPoint( rest.Maxs + Vector3.Up * shape.Lift.Most ) );
		return builder.Create();
	}

	/// <summary>The half of a cyclo that its rider sits on.</summary>
	internal static Model BuildCycle( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
		SkinPatches( meshes, shape.Cycle.BoneOf );
		meshes = OfBody( meshes, false );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is no frame where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Cycle.Bones, meshes, CycleShape.Frame, CycleShape.Wheel );
		// Wherever it swings to.
		var rest = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
		var reach = shape.Cycle.Pivot.x - rest.Mins.x;
		Draw( builder, meshes, new( rest.Mins.WithY( -reach ), rest.Maxs.WithY( reach ) ) );
		return builder.Create();
	}

	/// <summary>The same for the parts of a gun, where they are once it is level if the model has it up.</summary>
	private static void SkinGun( List<VehicleMesh> meshes, MountShape gun )
	{
		if ( gun.Raised == 0 )
		{
			SkinPatches( meshes, gun.BoneOf );
			return;
		}
		var patches = new Patches( meshes );
		var places = patches.Bounds( meshes, _ => true );
		var level = new Dictionary<int, BBox>();
		for ( var i = 0; i < meshes.Count; i++ )
			foreach ( var v in meshes[i].Indices )
			{
				var (patch, point) = (patches.Of( i, v ), gun.Levelled( meshes[i].Vertices[v].position ));
				level[patch] = level.TryGetValue( patch, out var box ) ? box.AddPoint( point ) : new( point, point );
			}
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
				meshes[i].Vertices[v].blendIndices = new Color32( places.TryGetValue( patches.Of( i, v ), out var place ) ? gun.BoneOf( place, level[patches.Of( i, v )] ) : (byte)0, 0, 0, 0 );
	}

	/// <summary>The legs out of a gun's model.</summary>
	internal static Model BuildFolds( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
		SkinPatches( meshes, shape.Trailer.FoldOf );
		meshes = OfBody( meshes, false );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there are no legs where they should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Trailer.FoldBones, meshes, [.. shape.Trailer.Folds.Select( ( _, i ) => TrailerShape.FoldBone( i ) )] );
		// Not into the ground, as whatever puts it down holds it up by as much as its box reaches below that.
		var room = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) ).Grow( 60 );
		Draw( builder, meshes, new( room.Mins.WithZ( 0 ), room.Maxs ) );
		return builder.Create();
	}

	/// <summary>The drawbar out of a cart's model.</summary>
	internal static Model BuildDrawbar( SourceGameMount mount, VehicleShape shape, string name )
	{
		var meshes = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
		SkinPatches( meshes, shape.Trailer.BoneOf );
		meshes = OfBody( meshes, false );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is no drawbar where it should be." );
		var builder = Model.Builder.WithName( name );
		AddBones( builder, shape.Trailer.Bones, meshes, TrailerShape.DrawbarBone );
		var (pivot, reach) = (shape.Trailer.Pivot, shape.Trailer.Eye.Distance( shape.Trailer.Pivot ) + 10);
		Draw( builder, meshes, new( pivot - reach, pivot + reach ) );
		return builder.Create();
	}

	/// <summary>
	/// An oar out of a pole and a plank of the vehicle's model, which stay where they are on it as well. It lies along x from where it turns, with its
	/// blade on edge at the end.
	/// </summary>
	internal static Model BuildOar( SourceGameMount mount, VehicleShape shape, string name )
	{
		var oar = shape.Oars;
		var meshes = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
		SkinPatches( meshes, part => oar.Shaft.Contains( part ) ? (byte)1 : oar.Blade.Contains( part ) ? (byte)2 : (byte)0 );
		meshes = OfBody( meshes, false );
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is nothing to make an oar of." );

		var (shaft, blade) = (oar.Shaft.Center.WithX( oar.Shaft.Mins.x + oar.Back ), oar.Blade.Center.WithX( oar.Blade.Center.x - oar.Reach ));
		// The blade is turned a quarter round along it, which stands it on edge.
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
		Draw( builder, meshes, BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) ) );
		return builder.Create();
	}

	const string Oar = "oar";

	/// <summary>The motor from where it turns on its post, or its propeller from its middle, with the shaft that that spins on along x.</summary>
	internal static Model BuildMotor( SourceGameMount mount, VehicleShape shape, bool isPropeller, string name )
	{
		var motor = shape.Motor;
		var meshes = (isPropeller ? new[] { motor.Propeller } : motor.Pieces).SelectMany( piece => ReadPiece( mount, shape, piece ).Meshes ).ToList();
		if ( meshes.Count == 0 ) throw new InvalidDataException( $"{name}: there is nothing to make a motor of." );
		var place = isPropeller ? new Transform( motor.Hub, Rotation.LookAt( motor.Shaft ) ) : new Transform( motor.Pivot );
		var back = place.Rotation.Inverse;
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
			{
				vertices[v].position = place.PointToLocal( vertices[v].position );
				vertices[v].normal = back * vertices[v].normal;
				var tangent = vertices[v].tangent;
				vertices[v].tangent = new Vector4( back * new Vector3( tangent.x, tangent.y, tangent.z ), tangent.w );
				vertices[v].blendIndices = new Color32( 0, 0, 0, 0 );
			}
		var builder = Model.Builder.WithName( name );
		var bone = isPropeller ? "propeller" : "motor";
		AddBones( builder, [new( bone, null, Transform.Zero )], meshes, bone );
		Draw( builder, meshes, BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) ) );
		return builder.Create();
	}

	/// <summary>Pins from each to the nearest next one, starting along the ground towards the back.</summary>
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
		// The size of what it goes round is positive in one direction and negative in the other.
		var turns = 0f;
		for ( var i = 0; i < belt.Count; i++ )
		{
			var (from, to) = (belt[i].Center, belt[(i + 1) % belt.Count].Center);
			turns += from.x * to.z - to.x * from.z;
		}
		if ( turns > 0 ) belt.Reverse();
		return belt;
	}

	/// <summary>Glass is a physics prop, which has a bone that can turn and move all of it.</summary>
	private static Transform GetPose( SourceModel source )
	{
		if ( source.ReferencePose is not [var bone, ..] ) return new( Vector3.Zero, source.BindHeading ?? Rotation.Identity );
		var bind = source.Source.Mdl.Bones[0].PoseToBone;
		return bone.ToWorld( new Transform( new Vector3( bind.M14, bind.M24, bind.M34 ),
			Rotation.LookAt( new Vector3( bind.M11, bind.M21, bind.M31 ), new Vector3( bind.M13, bind.M23, bind.M33 ) ) ) );
	}

	/// <summary>
	/// How it takes damage and what is left of it. The blast, and how much bullets and explosions count, are the same as for all the cars of the
	/// game that can be blown up. Those are scenery that nobody drives.
	/// </summary>
	private static void AddEnd( ModelBuilder builder, SourceGameMount mount, VehicleShape shape )
	{
		// One that is marked as explosive would go off at the first bump.
		builder.WithData( new ModelPropData { Health = shape.Health, Explosive = false, ExplosionDamage = 120, ExplosionRadius = 256 } );
		builder.WithData( new PropDamageModifiers { Bullet = shape.BulletDamage, Club = 1, Explosive = 5 } );
		var pieces = shape.Wreck.Select( ( fragment, i ) => new ModelBreakPiece
		{
			PieceName = $"piece_{i}",
			Model = mount.GetBreakModelPath( fragment.Path ),
			Offset = fragment.Position + shape.Offset,
			FadeTime = i == 0 ? 120 : 30,
			CollisionTags = ""
		} ).Where( piece => piece.Model is not null ).ToArray();
		if ( pieces.Length > 0 ) builder.WithData( pieces );
	}

	/// <summary>The closest level of detail, with every bodygroup at its first choice, and only what the piece has of the model.</summary>
	private List<VehicleMesh> ReadVehicleMeshes( SourceModel source, Transform place, VehicleShape.Piece piece )
	{
		var (mdl, vtx, _) = source.Source;
		int Find( string bone )
		{
			for ( var i = 0; i < mdl.BoneCount; i++ )
				if ( string.Equals( mdl.GetBoneName( i ), bone, StringComparison.OrdinalIgnoreCase ) ) return i;
			throw new InvalidDataException( $"{piece.Path} has no bone {bone}." );
		}
		var only = piece.Bones?.Select( Find ).ToHashSet();
		var belt = piece.Belt?.Select( Find ).ToList();
		var materials = new MaterialSlots( this, mdl, vtx );
		var meshes = new List<VehicleMesh>();
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
		{
			if ( mdl.GetBodyPart( part ).NumModels == 0 ) continue;
			for ( var i = 0; i < mdl.GetModel( part, 0 ).NumMeshes; i++ )
			{
				var mesh = mdl.GetMesh( part, 0, i );
				if ( mesh.NumVertices == 0 || piece.Without is not null && System.IO.Path.GetFileNameWithoutExtension( mdl.GetMaterialName( mdl.GetSkinMaterial( mesh.Material, 0 ) ) ).Equals( piece.Without, StringComparison.OrdinalIgnoreCase ) ) continue;
				var indices = new int[vtx.GetIndexCount( part, 0, 0, i )];
				if ( indices.Length < 3 ) continue;
				vtx.GetIndices( part, 0, 0, i, indices );
				for ( var corner = 0; corner < indices.Length; corner += 3 )
					(indices[corner + 1], indices[corner + 2]) = (indices[corner + 2], indices[corner + 1]);

				var from = vtx.GetVertices( part, 0, 0, i );
				var tangents = vtx.GetTangents( part, 0, 0, i );
				var vertices = new SkinnedVertex[from.Length];
				for ( var v = 0; v < vertices.Length; v++ )
				{
					var tangent = tangents.IsEmpty ? default : tangents[v];
					vertices[v] = new SkinnedVertex( place.PointToWorld( from[v].Position ), place.Rotation * from[v].Normal,
						new Vector4( place.Rotation * new Vector3( tangent.x, tangent.y, tangent.z ), tangent.w ),
						new Vector2( from[v].TexCoordX, from[v].TexCoordY ), new Color32( (byte)(only is null || only.Contains( from[v].BoneWeights.Bone0 ) ? 0 : 1), (byte)((belt?.IndexOf( from[v].BoneWeights.Bone0 ) ?? -1) + 1), 0, 0 ),
						new Color32( 255, 0, 0, 0 ) );
				}
				var read = new VehicleMesh( materials.Get( mesh.Material, 0 ), vertices, indices );
				if ( only is not null ) read = read.Only( vertex => vertex.blendIndices.r == 0 );
				if ( read.Indices.Length > 0 ) meshes.Add( read );
			}
		}
		return meshes;
	}

	/// <summary>Which triangles touch each other.</summary>
	private sealed class Patches
	{
		readonly Dictionary<Vector3, int> _ids = [];
		readonly List<int> _patch = [];
		readonly int[][] _pointOf;

		public Patches( List<VehicleMesh> meshes )
		{
			_pointOf = meshes.Select( mesh => mesh.Vertices.Select( vertex =>
			{
				if ( _ids.TryGetValue( vertex.position, out var id ) ) return id;
				_ids.Add( vertex.position, id = _patch.Count );
				_patch.Add( id );
				return id;
			} ).ToArray() ).ToArray();
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var corner = 0; corner < meshes[i].Indices.Length; corner += 3 )
				{
					var first = Of( i, meshes[i].Indices[corner] );
					_patch[Of( i, meshes[i].Indices[corner + 1] )] = first;
					_patch[Of( i, meshes[i].Indices[corner + 2] )] = first;
				}
		}

		int PatchOf( int point )
		{
			while ( _patch[point] != point ) point = _patch[point] = _patch[_patch[point]];
			return point;
		}

		/// <summary>The patch that a vertex of a mesh is in.</summary>
		public int Of( int mesh, int vertex ) => PatchOf( _pointOf[mesh][vertex] );

		public Dictionary<int, int> Triangles( List<VehicleMesh> meshes )
		{
			var count = new Dictionary<int, int>();
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var corner = 0; corner < meshes[i].Indices.Length; corner += 3 )
				{
					var patch = Of( i, meshes[i].Indices[corner] );
					count[patch] = count.GetValueOrDefault( patch ) + 1;
				}
			return count;
		}

		/// <summary>Those that reach out of a round part's space.</summary>
		public HashSet<int> Outside( VehicleShape.Round round ) => [.. _ids.Where( point => !round.Contains( point.Key ) ).Select( point => PatchOf( point.Value ) )];

		/// <summary>How big those are that such vertices are in. Some vertices are in no triangle at all, as only a coarser version of the model has them.</summary>
		public Dictionary<int, BBox> Bounds( List<VehicleMesh> meshes, Func<SkinnedVertex, bool> wanted )
		{
			var bounds = new Dictionary<int, BBox>();
			for ( var i = 0; i < meshes.Count; i++ )
				foreach ( var v in meshes[i].Indices )
					if ( wanted( meshes[i].Vertices[v] ) )
					{
						var position = meshes[i].Vertices[v].position;
						bounds[Of( i, v )] = bounds.TryGetValue( Of( i, v ), out var box ) ? box.AddPoint( position ) : new( position, position );
					}
			return bounds;
		}
	}

	/// <summary>
	/// Gives each patch of touching triangles to the round part whose space it is wholly in, if any. Of a patch whose middle is in the space of one of
	/// those that are split, what is in that space goes with it too.
	/// </summary>
	private static void SkinRounds( List<VehicleMesh> meshes, Patches patches, (VehicleShape.Round Round, byte Bone)[] rounds, ISet<string> split = null )
	{
		var bounds = split is null ? null : patches.Bounds( meshes, _ => true );
		foreach ( var (round, bone) in rounds )
		{
			var outside = patches.Outside( round );
			var cut = split?.Contains( round.Bone ) == true;
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
				{
					var patch = patches.Of( i, v );
					if ( !outside.Contains( patch ) || cut && round.Contains( meshes[i].Vertices[v].position ) && bounds.TryGetValue( patch, out var box ) && round.Contains( box.Center ) )
						meshes[i].Vertices[v].blendIndices = new Color32( bone, 0, 0, 0 );
				}
		}
	}
}
