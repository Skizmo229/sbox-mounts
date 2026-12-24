using System;

namespace Source1.Mcv;

/// <summary>Finds what the belts of a tracked vehicle touch.</summary>
public sealed partial class VehicleTracks
{
	/// <summary>How level something has to be for a road wheel to go up on it: the share of it that faces up.</summary>
	const float Climbable = 0.5f;

	/// <summary>A place where a belt touches something.</summary>
	sealed class Contact
	{
		/// <summary>The belt: 0 for the left one, and 1 for the right one.</summary>
		public int Belt;
		/// <summary>How far up the road wheel is pushed that presses the belt down here, in inches.</summary>
		public float Offset;
		/// <summary>Whether this road wheel is one of those with a shock absorber.</summary>
		public bool IsEnd;
		/// <summary>The place in the world.</summary>
		public Vector3 Point;
		/// <summary>Direction out of the ground, and those along the belt and across it on the ground.</summary>
		public Vector3 Normal, Along, Across;
		/// <summary>Speed of what is touched, in inches per second.</summary>
		public Vector3 GroundSpeed;
		/// <summary>What is touched.</summary>
		public PhysicsBody Ground;
		/// <summary>How hard the belt holds on here, as a share of its load.</summary>
		public float Friction;
		/// <summary>
		/// Whether no spring gives here, so that the belt has to be pushed out of the ground. This isn't so under a road wheel.
		/// </summary>
		public bool IsHard;
		/// <summary>
		/// How fast the belt has to go away from hard ground that it is in, in inches per second. It is negative for how fast the belt may
		/// come nearer to ground that it isn't in yet.
		/// </summary>
		public float Parting;
		/// <summary>How much faster this place gets out of the ground, along the belt and across it from a push there of one.</summary>
		public float GiveOut, GiveAlong, GiveAcross;
		/// <summary>The pushes in this tick out of the ground, along the belt and across it.</summary>
		public float Load, Pulled, Held;

		/// <summary>All these pushes together.</summary>
		public Vector3 Push => Normal * Load + Along * Pulled + Across * Held;
	}

	/// <summary>All places that the belts touch something at in this tick.</summary>
	readonly List<Contact> _contacts = [];
	/// <summary>How far up each road wheel is from where it rests, in inches: all left ones, and then all right ones.</summary>
	float[] _offset = [];

	/// <summary>Whether the sprocket is the wheel at the front.</summary>
	bool IsPulledAhead => Sprocket.x > Idler.x;

	/// <summary>Finds what is under both belts, from one end to the other.</summary>
	void FindGround()
	{
		foreach ( var side in new[] { 1, -1 } )
		{
			for ( var i = 0; i < RoadWheels.Count; i++ ) FindUnderWheel( side, i );
			for ( var i = 1; i < RoadWheels.Count; i++ ) FindUnderBelt( side, i );
			var (front, frontRadius, back, backRadius) = IsPulledAhead
				? (Sprocket, SprocketRadius, Idler, IdlerRadius)
				: (Idler, IdlerRadius, Sprocket, SprocketRadius);
			FindAtEnd( side, RoadWheels[0], front, frontRadius, 1 );
			if ( IsIdlerSprung ) FindBehind( side );
			else FindAtEnd( side, RoadWheels[^1], back, backRadius, -1 );
		}
	}

	/// <summary>Where a road wheel is in the lists that have both sides.</summary>
	int Index( int side, int wheel ) => wheel + (side > 0 ? 0 : RoadWheels.Count);

	/// <summary>
	/// Finds what is under a road wheel. The wheel goes down from as high as its springs let it until the belt under it lies on something.
	/// </summary>
	void FindUnderWheel( int side, int wheel )
	{
		ref var offset = ref _offset[Index( side, wheel )];
		offset = -Sag;
		var up = WorldRotation.Up;
		var rest = Place( RoadWheels[wheel], side );
		// At the top of its way, the wheel can be in the side of something that it isn't in further down.
		for ( var lift = Jounce + 4; lift >= 0; lift -= (Jounce + 4) / 2 )
		{
			var hit = Sweep( rest + up * lift, rest - up * Sag, RoadWheelRadius );
			if ( hit.StartedSolid ) continue;
			if ( !hit.Hit || hit.Normal.Dot( up ) < Climbable ) return;
			offset = lift - hit.Distance;
			var contact = AddContact( side, hit, rest + up * offset );
			contact.Offset = offset;
			contact.IsEnd = wheel == 0 || wheel == RoadWheels.Count - 1;
			return;
		}
	}

	/// <summary>
	/// Finds what is under the belt between a road wheel and the one ahead of it. The belt is taut there, so the edge of something lifts
	/// both wheels.
	/// </summary>
	void FindUnderBelt( int side, int wheel )
	{
		// The belt is felt for with a cylinder a little smaller than a road wheel, whose bottom is a little above that of the belt, in
		// inches.
		const float Slack = 1, Share = 0.8f;
		var up = WorldRotation.Up;
		var offset = (_offset[Index( side, wheel - 1 )] + _offset[Index( side, wheel )]) / 2;
		var between = Place( (RoadWheels[wheel - 1] + RoadWheels[wheel]) / 2, side );
		var middle = between + up * (offset - RoadWheelRadius * (1 - Share) + Slack);
		FindHard( side, middle, RoadWheelRadius * Share, -up, RoadWheelRadius * Share );
	}

	/// <summary>
	/// Finds what is at one end of a belt: from the last road wheel up to the wheel that the belt goes around, and at that wheel.
	/// </summary>
	/// <param name="side">1 for the left side, or -1 for the right one.</param>
	/// <param name="from">Center of the last road wheel at that end.</param>
	/// <param name="to">Center of the wheel that the belt goes around.</param>
	/// <param name="radius">Radius of that wheel in inches.</param>
	/// <param name="ahead">1 for the front end, or -1 for the back.</param>
	void FindAtEnd( int side, Vector3 from, Vector3 to, float radius, int ahead )
	{
		var (forward, up) = (WorldRotation.Forward * ahead, WorldRotation.Up);
		FindHard( side, Place( (from + to) / 2, side ), (RoadWheelRadius + radius) / 2, (forward * 0.4f - up).Normal, RoadWheelRadius );
		FindHard( side, Place( to, side ), radius, (forward - up).Normal, RoadWheelRadius );
		FindHard( side, Place( to, side ), radius, forward, RoadWheelRadius );
	}

	/// <summary>
	/// Finds what is behind the last road wheel, for a belt that goes around that wheel. Whatever the wheel can roll up on lifts it by its
	/// spring, so only what is steeper counts here.
	/// </summary>
	void FindBehind( int side )
	{
		var (back, up) = (WorldRotation.Backward, WorldRotation.Up);
		var center = Place( RoadWheels[^1], side ) + up * _offset[Index( side, RoadWheels.Count - 1 )];
		FindHard( side, center, RoadWheelRadius, (back - up).Normal, RoadWheelRadius, Climbable );
		FindHard( side, center, RoadWheelRadius, back, RoadWheelRadius, Climbable );
	}

	/// <summary>
	/// Feels for something hard with a cylinder as wide as the belt, which moves in one direction from inside of the vehicle.
	/// </summary>
	/// <param name="side">1 for the left side, or -1 for the right one.</param>
	/// <param name="center">Center of the cylinder where the belt is.</param>
	/// <param name="radius">Radius of the cylinder in inches.</param>
	/// <param name="direction">Direction to feel in.</param>
	/// <param name="back">How far inside of the vehicle the cylinder starts, in inches.</param>
	/// <param name="level">What faces up by this share or more doesn't count.</param>
	void FindHard( int side, Vector3 center, float radius, Vector3 direction, float back, float level = float.MaxValue )
	{
		// How far past the belt something is still found, in inches.
		const float Skin = 2;
		var hit = Sweep( center - direction * back, center + direction * Skin, radius );
		var facing = -direction.Dot( hit.Normal );
		if ( !hit.Hit || hit.StartedSolid || facing < 0.3f || hit.Normal.Dot( WorldRotation.Up ) >= level ) return;
		var depth = (back - hit.Distance) * facing;
		var contact = AddContact( side, hit, center - direction * (back - hit.Distance) );
		contact.IsHard = true;
		// The belt comes out of what it is in gently, and may go as far as what it isn't in yet.
		if ( depth > 0 ) contact.Parting = MathF.Min( MathF.Max( depth - 0.3f, 0 ) * 0.2f / Time.Delta, 40 );
		else contact.Parting = depth / Time.Delta;
	}

	/// <summary>Moves a cylinder as wide as the belt, with its axle across the vehicle, until it meets something.</summary>
	SceneTraceResult Sweep( Vector3 from, Vector3 to, float radius ) => Scene.Trace.Cylinder( BeltWidth, radius, from, to )
		.Rotated( Rotation.LookAt( WorldRotation.Forward, WorldRotation.Left ) )
		.IgnoreGameObjectHierarchy( GameObject.Root )
		.WithoutTags( SandboxVehicle.NoGround )
		.Run();

	/// <summary>Adds a place where a belt touches something.</summary>
	/// <param name="side">1 for the left side, or -1 for the right one.</param>
	/// <param name="hit">What the belt has met.</param>
	/// <param name="center">Center of the cylinder that met it.</param>
	Contact AddContact( int side, SceneTraceResult hit, Vector3 center )
	{
		var axle = WorldRotation.Left;
		var tilt = hit.Normal.Dot( axle );
		// On flat ground, all of the belt's width lies on it, and the sweep names any point of that, so the middle is taken. On a slant, it
		// is the edge on that side.
		var point = hit.HitPosition + axle * ((center - hit.HitPosition).Dot( axle ) - (tilt * 5).Clamp( -1, 1 ) * BeltWidth / 2);
		var across = (axle - hit.Normal * tilt).Normal;
		var contact = new Contact
		{
			Belt = side > 0 ? 0 : 1,
			Point = point,
			Normal = hit.Normal,
			Across = across,
			Along = across.Cross( hit.Normal ).Normal,
			Ground = hit.Body,
			GroundSpeed = hit.Body.IsValid() ? hit.Body.GetVelocityAtPoint( point ) : Vector3.Zero,
			Friction = Grip * (hit.Surface?.Friction ?? 0.8f) / 0.8f
		};
		_contacts.Add( contact );
		return contact;
	}
}
