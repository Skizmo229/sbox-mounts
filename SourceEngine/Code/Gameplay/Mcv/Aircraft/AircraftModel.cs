using System;
using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>
	/// An aircraft that somebody else's code can fly. The mount only makes its model: pointing ahead along x, standing on the ground, with a bone for all that turns
	/// round and nothing solid where that is. How it flies, what is in it and where people sit is up to whoever uses it.
	/// </summary>
	internal sealed record AircraftShape
	{
		/// <summary>Where it all comes from, as for a vehicle. Of that, only the pieces, how they are turned, and its weight and collision are used.</summary>
		public required VehicleShape Whole { get; init; }
		public required Rotor[] Rotors { get; init; }

		/// <summary>A rotor, a propeller or a wheel: the name of its bone, its middle, and what goes round with it, which is all that lies wholly in one of these.</summary>
		public readonly record struct Rotor( string Bone, Vector3 Hub, params BBox[] Boxes );

		/// <summary>
		/// What it can come apart into, for whoever wants that: each has a model of its own, with the same bones, so that they all fit together. Each is cut out of
		/// what those before it leave, and what is left in the end is one more.
		/// </summary>
		public Part[] Parts { get; init; } = [];
		/// <summary>What is in the box, of all that goes with a bone or, without one, with the body. Without a box, all of that.</summary>
		public readonly record struct Part( string Name, string Bone, BBox? Box = null );
		internal const string Rest = "body";
		/// <summary>Where the model of one of them is.</summary>
		public string PathOf( string part ) => $"{System.IO.Path.GetDirectoryName( Whole.Path )?.Replace( '\\', '/' )}/parts/{System.IO.Path.GetFileNameWithoutExtension( Whole.Path )}_{part}.mdl";

		public VehicleShape.Bone[] Bones => [new( VehicleShape.Body, null, Transform.Zero ), .. Rotors.Select( rotor => new VehicleShape.Bone( rotor.Bone, VehicleShape.Body, new( rotor.Hub ) ) )];
		public byte BoneOf( BBox part ) => (byte)(System.Array.FindIndex( Rotors, rotor => rotor.Boxes.Any( box => box.Contains( part ) ) ) + 1);
	}

	/// <summary>One of the game's long recordings of an engine or a rotor, for an aircraft that is heard from far away. Whoever plays it starts it over when it ends.</summary>
	internal sealed class AircraftSoundLoader( string wave, float volume, float distance ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => new SoundEvent
		{
			Sounds = Application.IsHeadless ? [] : [Host.LoadContentSound( $"sound/{wave}", "", 0 )],
			Volume = volume, Pitch = 1, Distance = distance, DistanceAttenuation = true, FalloffMode = SoundFalloffMode.Curve,
			Falloff = new Curve( new Curve.Frame( 0, 1 ), new Curve.Frame( 0.15f, 0.7f ), new Curve.Frame( 0.5f, 0.2f ), new Curve.Frame( 1, 0 ) )
		};
	}

	internal sealed class AircraftModelLoader( AircraftShape shape ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SourceModelBuilder.BuildAircraft( Host, shape, Path );
	}

	/// <summary>One of the parts that an aircraft comes apart into.</summary>
	internal sealed class AircraftPartLoader( AircraftShape shape, string part ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SourceModelBuilder.BuildAircraftPart( Host, shape, part, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		internal static Model BuildAircraft( SourceGameMount mount, AircraftShape aircraft, string name )
		{
			var shape = aircraft.Whole;
			var meshes = new List<VehicleMesh>();
			var hulls = new List<Vector3[]>();
			string surface = null;
			foreach ( var piece in shape.Pieces )
			{
				var (source, place, read) = ReadPiece( mount, shape, piece );
				if ( piece == shape.Pieces[0] ) SkinPatches( read, aircraft.BoneOf );
				else foreach ( var (_, vertices, _) in read ) for ( var v = 0; v < vertices.Length; v++ ) vertices[v].blendIndices = default;
				meshes.AddRange( read );
				if ( !piece.Solid || source.Source.Physics?.Solids.FirstOrDefault() is not { } solid ) continue;
				surface ??= solid.SurfaceProperty;
				hulls.AddRange( solid.Convexes.Select( convex => convex.Select( point => place.PointToWorld( point ) ).ToArray() ) );
			}
			if ( meshes.Count == 0 ) throw new System.IO.InvalidDataException( $"{name}: none of the aircraft's pieces has anything to show." );

			var builder = Model.Builder.WithName( name );
			AddBones( builder, aircraft.Bones, meshes, [VehicleShape.Body, .. aircraft.Rotors.Select( rotor => rotor.Bone )] );
			foreach ( var (_, vertices, indices) in meshes ) builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
			// Wherever its rotors are, but not into the ground, as whatever puts it down holds it up by as much as its box reaches below that.
			var bounds = BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );
			foreach ( var rotor in aircraft.Rotors )
			{
				var reach = rotor.Boxes.SelectMany( box => box.Corners ).Max( corner => corner.Distance( rotor.Hub ) );
				bounds = bounds.AddBBox( new BBox( rotor.Hub - reach, rotor.Hub + reach ) );
			}
			if ( aircraft.Rotors.Length > 0 ) bounds.Mins.z = 0;
			Draw( builder, meshes, bounds );
			// Only something to look at.
			if ( hulls.Count == 0 ) return builder.Create();

			var body = builder.AddBody( shape.Mass, mount.GetSurface( surface, name ) );
			// A turning rotor is nowhere near where it is in the model.
			foreach ( var hull in hulls )
			{
				var box = BBox.FromPoints( hull );
				if ( !aircraft.Rotors.Any( rotor => rotor.Boxes.Any( part => part.Contains( box.Center ) ) ) ) AddConvex( body, hull );
			}
			builder.WithMass( shape.Mass );
			return builder.Create();
		}

		// Its parts are asked for one after another, and reading it takes much longer than cutting one out.
		static readonly object _cutting = new();
		static readonly WeakReference<Whole> _lastCut = new( null );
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
					if ( piece == shape.Pieces[0] ) SkinPatches( read, aircraft.BoneOf );
					else foreach ( var (_, vertices, _) in read ) for ( var v = 0; v < vertices.Length; v++ ) vertices[v].blendIndices = default;
					meshes.AddRange( read );
					surface ??= source.Source.Physics?.Solids.FirstOrDefault()?.SurfaceProperty;
				}
				last = new( mount, shape.Path, meshes, surface );
				_lastCut.SetTarget( last );
				return last;
			}
		}

		internal static Model BuildAircraftPart( SourceGameMount mount, AircraftShape aircraft, string part, string name )
		{
			var whole = ReadWhole( mount, aircraft );
			var bones = aircraft.Bones;
			var meshes = whole.Meshes.Select( mesh => Cut( mesh, aircraft.Parts, part, index => bones[index].Name ) ).Where( mesh => mesh.Indices.Length > 0 ).ToList();
			if ( meshes.Count == 0 ) throw new System.IO.InvalidDataException( $"{name}: there is nothing in this part." );

			var builder = Model.Builder.WithName( name );
			// The same as the whole one has, as these are drawn with its bones.
			AddBones( builder, bones, whole.Meshes, [VehicleShape.Body, .. aircraft.Rotors.Select( rotor => rotor.Bone )] );
			foreach ( var (_, vertices, indices) in meshes ) builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
			var points = meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ).ToArray();
			// Wherever its bone has turned it to.
			var bounds = BBox.FromPoints( points );
			foreach ( var rotor in aircraft.Rotors.Where( ( _, i ) => meshes.Any( mesh => mesh.Vertices.Any( vertex => vertex.blendIndices.r == i + 1 ) ) ) )
			{
				var reach = points.Max( point => point.Distance( rotor.Hub ) );
				bounds = bounds.AddBBox( new BBox( rotor.Hub - reach, rotor.Hub + reach ) );
			}
			Draw( builder, meshes, bounds );
			// Whoever flies it knows better what each weighs. Until that is set, right after it breaks, a blast can already push it.
			const float RestShare = 0.65f;
			var size = BBox.FromPoints( points ).Size.Length / BBox.FromPoints( whole.Meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) ).Size.Length;
			var mass = aircraft.Whole.Mass * (part == AircraftShape.Rest ? RestShare : MathF.Max( size * size * size, 0.004f ));
			AddConvex( builder.AddBody( mass, mount.GetSurface( whole.Surface, name ) ), Outermost( points ) );
			builder.WithMass( mass );
			return builder.Create();
		}

		/// <summary>What one of the parts has of a mesh, with the triangles that lie across the edge of a box cut through there.</summary>
		static VehicleMesh Cut( VehicleMesh mesh, AircraftShape.Part[] parts, string wanted, Func<int, string> boneOf )
		{
			var vertices = new List<SkinnedVertex>( mesh.Vertices );
			var indices = new List<int>();
			var shapes = new Queue<(int[] Corners, int Part)>( mesh.Indices.Chunk( 3 ).Select( corners => (corners, 0) ) );
			while ( shapes.TryDequeue( out var shape ) )
			{
				var (corners, i) = shape;
				var bone = boneOf( vertices[corners[0]].blendIndices.r );
				while ( i < parts.Length && ((parts[i].Bone ?? VehicleShape.Body) != bone || parts[i].Box is { } space && !space.Overlaps( BBox.FromPoints( corners.Select( corner => vertices[corner].position ) ) )) ) i++;
				if ( i < parts.Length && parts[i].Box is { } box )
				{
					// One side of the box after the other takes off what is beyond it.
					for ( var side = 0; side < 6 && corners.Length > 2; side++ )
					{
						var (axis, isHigh) = (side / 2, side % 2 == 1);
						float Depth( int corner ) => isHigh ? box.Maxs[axis] - vertices[corner].position[axis] : vertices[corner].position[axis] - box.Mins[axis];
						var (within, beyond) = Split( corners, Depth, vertices );
						if ( beyond.Length > 2 ) shapes.Enqueue( (beyond, i + 1) );
						corners = within;
					}
				}
				if ( corners.Length < 3 || (i < parts.Length ? parts[i].Name : AircraftShape.Rest) != wanted ) continue;
				for ( var corner = 2; corner < corners.Length; corner++ ) indices.AddRange( [corners[0], corners[corner - 1], corners[corner]] );
			}
			return (mesh with { Vertices = [.. vertices], Indices = [.. indices] }).Only( _ => true );
		}

		/// <summary>Cuts a flat shape in two along where the depth of its corners is nothing.</summary>
		static (int[] Within, int[] Beyond) Split( int[] corners, Func<int, float> depthOf, List<SkinnedVertex> vertices )
		{
			// What is this close to the edge isn't worth a cut.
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
					position = Vector3.Lerp( start.position, end.position, share ), normal = Vector3.Lerp( start.normal, end.normal, share ).Normal,
					texcoord = Vector2.Lerp( start.texcoord, end.texcoord, share )
				} );
				within.Add( vertices.Count - 1 );
				beyond.Add( vertices.Count - 1 );
			}
			return ([.. within], [.. beyond]);
		}

		/// <summary>The points that stick out the furthest, each in one of many directions. A hull round those is as good as one round them all.</summary>
		static Vector3[] Outermost( Vector3[] points )
		{
			const int Directions = 60;
			var found = new HashSet<Vector3>();
			for ( var i = 0; i < Directions; i++ )
			{
				// Evenly over a ball.
				var z = 1 - (2 * i + 1f) / Directions;
				var around = i * MathF.PI * (3 - MathF.Sqrt( 5 ));
				var flat = MathF.Sqrt( 1 - z * z );
				var way = new Vector3( MathF.Cos( around ) * flat, MathF.Sin( around ) * flat, z );
				found.Add( points.MaxBy( point => point.Dot( way ) ) );
			}
			return [.. found];
		}
	}
}
