using System;
using Sandbox.ModelEditor.Nodes;
using Source1.Mcv;

namespace Source1;

/// <summary>Puts the body of a vehicle together as one model, with its wheels, its collision and what is left of it as a wreck.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// Builds the model of a vehicle. Tracks, turret, guns and other parts that move by themselves aren't in it, because they have models
	/// of their own.
	/// </summary>
	internal static Model BuildVehicle( SourceGameMount mount, VehicleShape shape, string name )
	{
		if ( shape.Bike is not null ) return BuildBike( mount, shape, name );
		var builder = Model.Builder.WithName( name );
		var bones = shape.Bones;
		var rounds = shape.Rounds.Select( round => (Round: round, Bone: NumberOf( bones, round.Bone )) ).ToArray();

		var meshes = new List<VehicleMesh>();
		// The vehicle with everything that is drawn by models of its own. Clicking any of that in the editor should pick this model.
		var whole = new List<VehicleMesh>();
		var collision = new VehicleCollision();
		foreach ( var piece in shape.Pieces )
		{
			var (source, place, read) = ReadPiece( mount, shape, piece );
			whole.AddRange( read );
			var isBody = piece == shape.Pieces[0];
			if ( isBody ) read = WithoutMovingParts( shape, read );
			meshes.AddRange( SkinRunningGear( shape, read, rounds, isBody, name ) );
			if ( piece.Solid ) collision.Add( source, place );
		}
		ReadGuns( mount, shape, whole, collision );
		collision.Hulls.RemoveAll( hull => shape.IsLoose( BBox.FromPoints( hull ) ) );
		if ( meshes.Count == 0 )
			throw new InvalidDataException( $"{name}: none of the vehicle's pieces has anything to show." );

		var bounds = BoundsOf( meshes );
		// The wheels hang lower than this while the vehicle is off the ground.
		bounds.Mins.z -= shape.WheelRadius;
		// The wheels of a trailer hardly do, and the spades of a towed gun are in the ground.
		if ( shape.Trailer is not null ) bounds.Mins.z = -3;
		ReadTracksAndTurret( mount, shape, whole );
		if ( shape.Paint is { Panels.Length: > 0 } paint ) meshes = SeparatePanels( meshes, paint );
		AddBones( builder, bones, meshes, VehicleShape.Body );
		AddTraceMeshes( builder, whole );
		Draw( builder, meshes, bounds );
		AddCollision( builder, mount, shape, collision, name );
		builder.WithMass( shape.Mass );
		AddWreck( builder, mount, shape, blast: 120, blastRadius: 256 );
		return builder.Create();
	}

	/// <summary>Takes everything out of the vehicle's first piece that has a model of its own, except for the tracks.</summary>
	private static List<VehicleMesh> WithoutMovingParts( VehicleShape shape, List<VehicleMesh> meshes )
	{
		foreach ( var gun in shape.Mounts.Where( gun => gun.Piece is null ) )
		{
			SkinGun( meshes, gun );
			meshes = BodyOf( meshes );
		}
		if ( shape.Spade is { } spade ) TakeOut( spade.BoneOf );
		if ( shape.Cycle is { } cycle ) TakeOut( cycle.BoneOf );
		if ( shape.Trailer is { Path: not null } trailer ) TakeOut( trailer.BoneOf );
		if ( shape.Trailer is { FoldsPath: not null } legs ) TakeOut( legs.FoldOf );
		if ( shape.Lift is { } lift ) TakeOut( lift.BoneOf );
		return meshes;

		void TakeOut( Func<BBox, byte> boneOf )
		{
			SkinPatches( meshes, boneOf );
			meshes = BodyOf( meshes );
		}
	}

	/// <summary>Takes tracks out of the vehicle's first piece, or gives wheels and the steering wheel their bones.</summary>
	/// <param name="shape">The vehicle.</param>
	/// <param name="meshes">What one of the vehicle's pieces has.</param>
	/// <param name="rounds">The wheels and the steering wheel, with the numbers of their bones.</param>
	/// <param name="isBody">Whether the piece is the vehicle's first one.</param>
	/// <param name="name">Name of the model for errors.</param>
	/// <returns>What is left of the meshes.</returns>
	private static List<VehicleMesh> SkinRunningGear(
		VehicleShape shape, List<VehicleMesh> meshes, (VehicleShape.Round Round, byte Bone)[] rounds, bool isBody, string name )
	{
		if ( isBody && shape.Tracks is { Piece: null } )
		{
			SkinTracks( shape.Tracks, meshes, name );
			meshes = BodyOf( meshes );
			if ( rounds.Length > 0 ) SkinRounds( meshes, new( meshes ), rounds );
			return meshes;
		}
		if ( isBody && shape.Tracks is { WheelsInBody: true } )
		{
			SkinWheels( shape.Tracks, meshes );
			return BodyOf( meshes );
		}
		SkinRounds( meshes, new( meshes ), rounds );
		return meshes;
	}

	/// <summary>Adds the guns out in the open to the whole vehicle, and what is solid of their mountings to the collision.</summary>
	private static void ReadGuns( SourceGameMount mount, VehicleShape shape, List<VehicleMesh> whole, VehicleCollision collision )
	{
		foreach ( var own in shape.Mounts.Select( gun => gun.Piece ).OfType<VehicleShape.Piece>() )
		{
			var (source, place, read) = ReadPiece( mount, shape, own );
			whole.AddRange( read );
			collision.Add( source, place, own.Only );
		}
		var added = shape.Mounts.SelectMany( gun => gun.Added.Concat( gun.AddedTurning ) ).Concat( shape.Turret?.Top?.Added ?? [] );
		foreach ( var piece in added ) whole.AddRange( ReadPiece( mount, shape, piece ).Meshes );
	}

	/// <summary>Adds tracks and a turret that are in models of their own to the whole vehicle.</summary>
	private static void ReadTracksAndTurret( SourceGameMount mount, VehicleShape shape, List<VehicleMesh> whole )
	{
		foreach ( var belts in new[] { shape.Tracks?.Piece, shape.Tracks?.OtherPiece }.OfType<VehicleShape.Piece>() )
			whole.AddRange( ReadPiece( mount, shape, belts ).Meshes );
		foreach ( var piece in shape.Turret?.Pieces ?? [] ) whole.AddRange( ReadPiece( mount, shape, piece ).Meshes );
	}

	/// <summary>The solid shapes that the game's models of a vehicle have.</summary>
	private sealed class VehicleCollision
	{
		/// <summary>Convex shapes on the vehicle, each by its corners.</summary>
		public readonly List<Vector3[]> Hulls = [];
		/// <summary>Name of the game's surface that the first model with a collision is made of.</summary>
		public string Surface { get; private set; }

		/// <summary>Adds the shapes of a model, or only those that lie wholly in one of some boxes.</summary>
		public void Add( SourceModel source, Transform place, BBox[] only = null )
		{
			if ( source.Source.Physics?.Solids.FirstOrDefault() is not { } solid ) return;
			Surface ??= solid.SurfaceProperty;
			Hulls.AddRange( solid.Convexes
				.Select( convex => convex.Select( point => place.PointToWorld( point ) ).ToArray() )
				.Where( hull => only?.Any( box => box.Contains( BBox.FromPoints( hull ) ) ) != false ) );
		}
	}

	/// <summary>Makes a vehicle solid.</summary>
	private static void AddCollision(
		ModelBuilder builder, SourceGameMount mount, VehicleShape shape, VehicleCollision collision, string name )
	{
		// The wheels hold the vehicle up by themselves. Whatever else is near the ground would catch on every bump, so it is cut off there.
		var body = builder.AddBody( shape.Mass, mount.GetSurface( collision.Surface, name ) );
		var rounds = shape.Rounds;
		foreach ( var hull in collision.Hulls )
		{
			if ( rounds.Any( round => round.Contains( BBox.FromPoints( hull ).Center ) ) ) continue;
			var raised = hull.Select( point => point.WithZ( MathF.Max( point.z, shape.FloorAt( point.x ) ) ) ).ToArray();
			// A hull of a tracked vehicle that was nearly all below the floor has nothing left to add.
			if ( shape.Tracks is null || BBox.FromPoints( raised ).Size.z > 8 ) AddConvex( body, raised );
		}
		if ( shape.Tracks is not null ) AddConvex( body, Belly( shape, collision.Hulls ) );
		// A turret is as good as round, so its solid shape doesn't have to turn with what can be seen of it.
		if ( shape.Turret is { } turret )
			foreach ( var part in turret.Solids ) AddConvex( body, part );
	}

	/// <summary>The solid shape between the tracks, down to the clearance that the real vehicle has.</summary>
	private static Vector3[] Belly( VehicleShape shape, List<Vector3[]> hulls )
	{
		var body = BBox.FromPoints( hulls.SelectMany( hull => hull ) );
		// From the inner edge of one track to that of the other.
		var half = shape.FrontWheel.y - shape.WheelWidth / 2;
		var top = shape.FloorAt( body.Maxs.x ) + 4;
		var lengthwise = new[] { body.Mins.x, shape.RearWheel.x, shape.FrontWheel.x, body.Maxs.x };
		return [.. lengthwise.SelectMany( x => new[] { half, -half }
			.SelectMany( y => new Vector3[] { new( x, y, shape.FloorAt( x ) ), new( x, y, top ) } ) )];
	}

	/// <summary>Gives painted panels a material of their own, so that they can take on a color without the rest.</summary>
	private static List<VehicleMesh> SeparatePanels( List<VehicleMesh> meshes, PaintShape paint )
	{
		var patches = new Patches( meshes );
		var sizes = patches.Bounds( meshes, _ => true );
		var separated = new List<VehicleMesh>();
		Material panels = null;
		for ( var i = 0; i < meshes.Count; i++ )
		{
			var mesh = meshes[i];
			var material = System.IO.Path.GetFileNameWithoutExtension( mesh.Material.Name );
			if ( !material.Equals( paint.Material, StringComparison.OrdinalIgnoreCase ) )
			{
				separated.Add( mesh );
				continue;
			}

			// The middle of the triangle in the texture says what it shows.
			bool IsPanel( int corner )
			{
				var (a, b, c) = (mesh.Indices[corner], mesh.Indices[corner + 1], mesh.Indices[corner + 2]);
				var middle = (mesh.Vertices[a].texcoord + mesh.Vertices[b].texcoord + mesh.Vertices[c].texcoord) / 3;
				var (x, y) = (middle.x - MathF.Floor( middle.x ), middle.y - MathF.Floor( middle.y ));
				var size = sizes.TryGetValue( patches.Of( i, a ), out var box )
					? MathF.Max( box.Size.x, MathF.Max( box.Size.y, box.Size.z ) ) : 0;
				bool IsIn( Vector4 area ) => x >= area.x && y >= area.y && x <= area.z && y <= area.w;
				return !paint.Bare.Any( IsIn ) && paint.Panels.Any( panel => size >= panel.Size && IsIn( panel.Area ) );
			}
			var corners = Enumerable.Range( 0, mesh.Indices.Length / 3 ).Select( triangle => triangle * 3 ).ToLookup( IsPanel );
			VehicleMesh Triangles( bool arePanels ) => mesh with
			{
				Indices = [.. corners[arePanels].SelectMany( corner => mesh.Indices.Skip( corner ).Take( 3 ) )]
			};

			// Asking for all triangles leaves out the vertices that none of them has.
			if ( corners[false].Any() ) separated.Add( Triangles( false ).Only( _ => true ) );
			if ( !corners[true].Any() ) continue;
			panels ??= mesh.Material.CreateCopy( mesh.Material.Name.Replace(
				paint.Material, $"{paint.Material}{VehiclePaint.PanelSuffix}", StringComparison.OrdinalIgnoreCase ) );
			separated.Add( Triangles( true ).Only( _ => true ) with { Material = panels } );
		}
		return separated;
	}

	/// <summary>
	/// Adds how a vehicle takes damage and what is left of it. How much bullets and explosions count is the same as for all the cars of the
	/// game that can be blown up. Those are scenery that nobody drives.
	/// </summary>
	/// <param name="builder">The model to add this to.</param>
	/// <param name="mount">The game's mount.</param>
	/// <param name="shape">The vehicle.</param>
	/// <param name="blast">Damage of the blast when the vehicle blows up. The game's cars have 120.</param>
	/// <param name="blastRadius">How far that blast reaches, in inches. That of the game's cars reaches 256.</param>
	private static void AddWreck( ModelBuilder builder, SourceGameMount mount, VehicleShape shape, float blast, float blastRadius )
	{
		builder.WithData( new ModelPropData
		{
			Health = shape.Health,
			// Something that is marked as explosive would go off at the first bump.
			Explosive = false,
			ExplosionDamage = blast,
			ExplosionRadius = blastRadius
		} );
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
}
