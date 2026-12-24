using System;

namespace Source1;

/// <summary>
/// Makes a prop of a weapon's view model. The original is placed around the player's eye, has bounds as large as everything its animations
/// reach, and has no collision. The prop has the same mesh in its resting pose, centered, with bounds and collision that fit it.
/// </summary>
internal sealed class ViewModelPropLoader( string fullPath ) : ResourceLoader<SourceGameMount>
{
	/// <summary>The path of the view model.</summary>
	internal string ViewModel => fullPath;

	protected override object Load() =>
		new SourceModelBuilder( Host, fullPath ).BuildProp( Host.ReadSourceModel( fullPath ), WorldSolid(), Path );

	/// <summary>
	/// The collision of the weapon's world model, for its mass and its surface, or null if the weapon has no world model.
	/// </summary>
	PhyFile.Solid WorldSolid()
	{
		var world = Host.GetWeaponData( fullPath )?.Select( data => data.WorldModel )
			.FirstOrDefault( path => path is not null && Host.GetContentPath( path ) is not null );
		return world is null ? null : Host.ReadSourceModel( world ).Source.Physics?.Solids.FirstOrDefault();
	}
}

// How such a prop is built.
internal sealed partial class SourceModelBuilder
{
	/// <summary>A view model posed as a prop.</summary>
	/// <param name="Bones">Where each bone is.</param>
	/// <param name="Skin">What takes a vertex from the bind pose to each bone.</param>
	/// <param name="Bounds">The box around what the prop shows.</param>
	/// <param name="Hull">Corners of its collision hull.</param>
	private sealed record PropShape( Transform[] Bones, VertexTransform[] Skin, BBox Bounds, Vector3[] Hull );

	/// <summary>Builds the prop of a view model.</summary>
	/// <param name="source">The view model.</param>
	/// <param name="world">The collision of the weapon's world model, whose mass and surface the prop gets, or null.</param>
	/// <param name="name">The name of the finished model.</param>
	internal Model BuildProp( SourceModel source, PhyFile.Solid world, string name )
	{
		var (mdl, vtx, _) = source.Source;
		var shape = GetPropShape( mdl, vtx, source.ReferencePose );
		var builder = Model.Builder.WithName( name );
		var materials = new MaterialSlots( this, mdl, vtx );
		var boneBounds = AddGeometry( builder, mdl, vtx, materials, shape.Bounds,
			AddBodyGroups( builder, mdl ), mdl.FlexNames.ToArray(), shape.Skin );
		materials.AddGroups( builder );
		AddSkeleton( builder, mdl, boneBounds, shape.Bones, parentLocal: false );
		builder.WithHullBounds( shape.Bounds );
		builder.WithViewBounds( shape.Bounds );

		const float defaultMass = 4;
		var mass = world?.Mass ?? defaultMass;
		builder.AddBody( mass, Host.GetSurface( world?.SurfaceProperty ?? mdl.SurfaceProperty, FullPath ) ).AddHull( shape.Hull );
		builder.WithMass( mass );
		return builder.Create();
	}

	/// <summary>Poses the model at rest, with the middle of what it shows at the origin.</summary>
	private static PropShape GetPropShape( MdlFile mdl, VtxFile vtx, Transform[] referencePose )
	{
		var bones = GetBoneTransforms( mdl, referencePose );
		var pieces = ReadPieces( mdl, vtx, GetSkin( mdl, bones ) );
		if ( pieces.Count == 0 )
			throw new InvalidDataException( "Viewmodel has nothing to show." );
		// A round, clip or lighter that an animation brings to the weapon waits in the air beside it, so small loose pieces are left out.
		// A second pistol stays, because it is as large as the first.
		var largest = pieces.Max( piece => piece.Area );
		var loose = pieces.Where( piece => piece.Area < largest / 4 ).ToArray();
		var points = pieces.Except( loose ).SelectMany( piece => piece.Vertices ).ToArray();

		var center = BBox.FromPoints( points ).Center;
		for ( var i = 0; i < bones.Length; i++ ) bones[i].Position -= center;
		for ( var i = 0; i < points.Length; i++ ) points[i] -= center;
		var skin = GetSkin( mdl, bones );
		// All vertices of a loose piece go to one point, so that it draws nothing.
		foreach ( var bone in loose.SelectMany( piece => piece.Bones ) ) skin[bone] = default;

		// The collision hull has the farthest point each way along the axes and their diagonals.
		var hull = new HashSet<Vector3>();
		for ( var x = -1; x <= 1; x++ )
			for ( var y = -1; y <= 1; y++ )
				for ( var z = -1; z <= 1; z++ )
					if ( (x, y, z) != (0, 0, 0) ) hull.Add( points.MaxBy( point => point.x * x + point.y * y + point.z * z ) );
		return new PropShape( bones, skin, BBox.FromPoints( points ), hull.ToArray() );
	}

	/// <summary>What takes a vertex from the bind pose to where each bone is.</summary>
	private static VertexTransform[] GetSkin( MdlFile mdl, Transform[] bones ) => bones.Select( ( bone, i ) =>
	{
		var skin = bone.ToWorld( GetAttachmentTransform( mdl.Bones[i].PoseToBone ) );
		return new VertexTransform( skin.Rotation.Forward, skin.Rotation.Left, skin.Rotation.Up, skin.Position );
	} ).ToArray();

	/// <summary>A connected piece of a model, such as a gun without its loose round.</summary>
	private sealed class Piece
	{
		/// <summary>The bones that move the piece.</summary>
		public readonly HashSet<int> Bones = [];
		/// <summary>The corners of the piece's triangles.</summary>
		public readonly List<Vector3> Vertices = [];
		/// <summary>Points all over the piece's surface, at most one in each cell of a grid.</summary>
		public readonly Dictionary<Vector3Int, Vector3> Surface = [];
		/// <summary>Area of the piece's triangles, in square inches.</summary>
		public float Area;

		/// <summary>Size of the grid's cells, and how near two pieces have to be to touch, in inches.</summary>
		const float Spacing = 0.5f, Reach = 0.7f;

		/// <summary>Adds a triangle, and spreads points over it.</summary>
		public void Add( Vector3 a, Vector3 b, Vector3 c )
		{
			Vertices.AddRange( [a, b, c] );
			Area += Vector3.Cross( b - a, c - a ).Length / 2;
			var rows = Steps( MathF.Max( a.Distance( b ), a.Distance( c ) ) );
			for ( var row = 0; row <= rows; row++ )
			{
				var (from, to) = (Vector3.Lerp( a, b, (float)row / rows ), Vector3.Lerp( a, c, (float)row / rows ));
				var columns = Steps( from.Distance( to ) );
				for ( var column = 0; column <= columns; column++ )
				{
					var point = Vector3.Lerp( from, to, (float)column / columns );
					var cell = new Vector3Int(
						(point.x / Spacing).FloorToInt(), (point.y / Spacing).FloorToInt(), (point.z / Spacing).FloorToInt() );
					Surface.TryAdd( cell, point );
				}
			}
			static int Steps( float length ) => Math.Clamp( (length / Spacing).CeilToInt(), 1, 200 );
		}

		/// <summary>Adds all of another piece to this one.</summary>
		public void Add( Piece other )
		{
			Bones.UnionWith( other.Bones );
			Vertices.AddRange( other.Vertices );
			foreach ( var (cell, point) in other.Surface ) Surface.TryAdd( cell, point );
			Area += other.Area;
		}

		public bool Touches( Piece other ) => BBox.FromPoints( Vertices ).Grow( Reach ).Overlaps( BBox.FromPoints( other.Vertices ) )
			&& Surface.Values.Any( point => other.Surface.Values.Any( x => x.DistanceSquared( point ) < Reach * Reach ) );
	}

	/// <summary>
	/// Finds the connected pieces of a posed model, in its most detailed version and with every bodygroup at its first choice.
	/// </summary>
	private static List<Piece> ReadPieces( MdlFile mdl, VtxFile vtx, VertexTransform[] skin )
	{
		var pieces = ReadBonePieces( mdl, vtx, skin ).Where( piece => piece is not null ).Distinct().ToList();
		for ( var i = 0; i < pieces.Count; i++ )
			for ( var other = i + 1; other < pieces.Count; other++ )
				if ( pieces[i].Touches( pieces[other] ) )
				{
					pieces[i].Add( pieces[other] );
					pieces.RemoveAt( other );
					// The larger piece may touch pieces that it didn't before, so start over
					other = i;
				}
		return pieces;
	}

	/// <summary>
	/// The piece that each bone moves, or null for a bone that moves nothing. Everything that moves with one bone is one piece, and bones
	/// with a triangle between them have the same piece.
	/// </summary>
	private static Piece[] ReadBonePieces( MdlFile mdl, VtxFile vtx, VertexTransform[] skin )
	{
		var pieces = new Piece[skin.Length];
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
		{
			if ( mdl.GetBodyPart( part ).NumModels == 0 ) continue;
			for ( var mesh = 0; mesh < mdl.GetModel( part, 0 ).NumMeshes; mesh++ )
			{
				if ( mdl.GetMesh( part, 0, mesh ).NumVertices == 0 ) continue;
				var indices = new int[vtx.GetIndexCount( part, 0, 0, mesh )];
				if ( indices.Length < 3 ) continue;
				vtx.GetIndices( part, 0, 0, mesh, indices );
				var vertices = vtx.GetVertices( part, 0, 0, mesh );
				for ( var i = 0; i < indices.Length; i += 3 )
				{
					var (a, b, c) = (vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]]);
					if ( !IsFinite( a.Position ) || !IsFinite( b.Position ) || !IsFinite( c.Position ) ) continue;
					PieceOf( a.BoneWeights, b.BoneWeights, c.BoneWeights ).Add( Posed( a ), Posed( b ), Posed( c ) );
				}
			}
		}

		return pieces;

		Vector3 Posed( StudioVertex vertex ) => GetVertexTransform( vertex.BoneWeights, skin ).Point( vertex.Position );

		// The piece of all the bones that move a triangle's corners. If they had different pieces, those become one
		Piece PieceOf( params ReadOnlySpan<StudioBoneWeight> corners )
		{
			Piece piece = null;
			foreach ( var corner in corners )
				for ( var i = 0; i < Math.Max( 1, (int)corner.NumBones ); i++ )
				{
					var bone = corner.NumBones == 0 ? 0 : i switch { 0 => corner.Bone0, 1 => corner.Bone1, _ => corner.Bone2 };
					var own = pieces[bone];
					if ( own is not null && own == piece ) continue;
					if ( own is null ) (own = piece ?? new()).Bones.Add( bone );
					else if ( piece is not null ) own.Add( piece );
					foreach ( var joined in own.Bones ) pieces[joined] = own;
					piece = own;
				}
			return piece;
		}
	}
}
