using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Makes a vehicle solid, from the collision of the game's models.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>The convex shapes that the game's models of a vehicle have.</summary>
	private sealed class VehicleCollision
	{
		/// <summary>Each by its corners on the vehicle.</summary>
		public readonly List<Vector3[]> Hulls = [];
		/// <summary>The game's surface of the first model with a collision.</summary>
		public string Surface { get; private set; }

		/// <summary>Adds the shapes of a model.</summary>
		/// <param name="includedBoxes">If given, only shapes that lie wholly in one of these are added.</param>
		public void Add( SourceModel source, Transform place, BBox[] includedBoxes = null )
		{
			if ( source.Source.Physics?.Solids.FirstOrDefault() is not { } solid ) return;
			Surface ??= solid.SurfaceProperty;
			Hulls.AddRange( solid.Convexes
				.Select( convex => convex.Select( point => place.PointToWorld( point ) ).ToArray() )
				.Where( hull => includedBoxes?.Any( box => box.Contains( BBox.FromPoints( hull ) ) ) != false ) );
		}
	}

	/// <summary>Makes a vehicle solid, but for its wheels.</summary>
	private static void AddCollision(
		ModelBuilder builder, SourceGameMount mount, VehicleShape shape, VehicleCollision collision, string name )
	{
		// The wheels hold the vehicle up by themselves. Anything else near the ground would catch on every bump, so it is cut off there.
		var body = builder.AddBody( shape.Mass, mount.GetSurface( collision.Surface, name ) );
		var discs = shape.Discs;
		foreach ( var hull in collision.Hulls )
		{
			if ( discs.Any( disc => disc.Contains( BBox.FromPoints( hull ).Center ) ) ) continue;
			var raised = hull.Select( point => point.WithZ( MathF.Max( point.z, shape.GetCollisionFloor( point.x ) ) ) ).ToArray();
			// Of a tracked vehicle, a hull that was nearly all below the floor has nothing left to add.
			if ( shape.Tracks is null || BBox.FromPoints( raised ).Size.z > 8 ) AddConvexHull( body, raised );
		}
		if ( shape.Tracks is not null ) AddConvexHull( body, GetBellyHull( shape, collision.Hulls ) );
		// A turret is nearly round, so its collision doesn't have to turn with it.
		if ( shape.Turret is { } turret )
			foreach ( var part in turret.CollisionHulls ) AddConvexHull( body, part );
	}

	/// <summary>The hull between the tracks, down to the clearance that the real vehicle has.</summary>
	private static Vector3[] GetBellyHull( VehicleShape shape, List<Vector3[]> hulls )
	{
		var body = BBox.FromPoints( hulls.SelectMany( hull => hull ) );
		// Up to the inner edges of the tracks.
		var halfWidth = shape.FrontWheel.y - shape.WheelWidth / 2;
		var top = shape.GetCollisionFloor( body.Maxs.x ) + 4;
		var lengthwise = new[] { body.Mins.x, shape.RearWheel.x, shape.FrontWheel.x, body.Maxs.x };
		return [.. lengthwise.SelectMany( x => new[] { halfWidth, -halfWidth }
			.SelectMany( y => new Vector3[] { new( x, y, shape.GetCollisionFloor( x ) ), new( x, y, top ) } ) )];
	}
}
