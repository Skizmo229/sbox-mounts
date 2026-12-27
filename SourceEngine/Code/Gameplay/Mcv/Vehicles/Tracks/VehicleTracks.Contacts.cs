using System;

namespace Source1.Mcv;

/// <summary>Finds what the belts touch, with cylinder sweeps under the road wheels, between them and at both ends.</summary>
public sealed partial class VehicleTracks
{
	/// <summary>Smallest dot product of a surface's normal and the vehicle's up axis at which a road wheel rolls up on it.</summary>
	const float MinClimbableNormal = 0.5f;

	/// <summary>A point where a belt touches something.</summary>
	sealed class Contact
	{
		/// <summary>0 for left, and 1 for right.</summary>
		public int Belt;
		/// <summary>How far the road wheel over this contact is pushed up, in inches.</summary>
		public float WheelOffset;
		public bool HasShockAbsorber;
		/// <summary>In world space.</summary>
		public Vector3 Point;
		/// <summary>Out of the ground, along the belt, and across it to the left.</summary>
		public Vector3 Normal, Forward, Lateral;
		/// <summary>In inches per second.</summary>
		public Vector3 GroundVelocity;
		public PhysicsBody GroundBody;
		/// <summary>Friction coefficient.</summary>
		public float Friction;
		/// <summary>Whether the solver has to push the belt out of the ground here. Under a road wheel, a spring does that.</summary>
		public bool IsRigid;
		/// <summary>
		/// Speed at which the belt leaves rigid ground (in/s). If negative, how fast it may close the gap to ground ahead.
		/// </summary>
		public float TargetSeparationSpeed;
		/// <summary>Relative speed that a unit impulse gives this point in each direction.</summary>
		public float InverseMassNormal, InverseMassForward, InverseMassLateral;
		/// <summary>Sums of this tick's impulses in each direction.</summary>
		public float NormalImpulse, ForwardImpulse, LateralImpulse;

		public Vector3 Impulse => Normal * NormalImpulse + Forward * ForwardImpulse + Lateral * LateralImpulse;
	}

	/// <summary>The contacts of this tick.</summary>
	readonly List<Contact> _contacts = [];
	/// <summary>How far each road wheel is above its place in the model, in inches: the left ones and then the right ones.</summary>
	float[] _wheelOffsets = [];

	bool IsSprocketInFront => Sprocket.x > Idler.x;

	void FindContacts()
	{
		foreach ( var side in new[] { 1, -1 } )
		{
			for ( var i = 0; i < RoadWheels.Count; i++ ) FindWheelContact( side, i );
			for ( var i = 1; i < RoadWheels.Count; i++ ) FindBeltContact( side, i );
			var (front, frontRadius, back, backRadius) = IsSprocketInFront
				? (Sprocket, SprocketRadius, Idler, IdlerRadius)
				: (Idler, IdlerRadius, Sprocket, SprocketRadius);
			FindEndContacts( side, RoadWheels[0], front, frontRadius, 1 );
			if ( IsIdlerSprung ) FindRearWheelContacts( side );
			else FindEndContacts( side, RoadWheels[^1], back, backRadius, -1 );
		}
	}

	/// <summary>Index of a road wheel in the arrays that hold both sides.</summary>
	int WheelIndex( int side, int wheel ) => wheel + (side > 0 ? 0 : RoadWheels.Count);

	/// <summary>Lowers a road wheel from the top of its travel until the belt under it touches something.</summary>
	void FindWheelContact( int side, int wheel )
	{
		ref var offset = ref _wheelOffsets[WheelIndex( side, wheel )];
		offset = -Sag;
		var up = WorldRotation.Up;
		var rest = SidePointToWorld( RoadWheels[wheel], side );
		// At the top of its travel, the wheel can overlap the side of something that it is clear of further down.
		for ( var lift = Jounce + 4; lift >= 0; lift -= (Jounce + 4) / 2 )
		{
			var hit = SweepCylinder( rest + up * lift, rest - up * Sag, RoadWheelRadius );
			if ( hit.StartedSolid ) continue;
			if ( !hit.Hit || hit.Normal.Dot( up ) < MinClimbableNormal ) return;
			offset = lift - hit.Distance;
			var contact = AddContact( side, hit, rest + up * offset );
			contact.WheelOffset = offset;
			contact.HasShockAbsorber = wheel == 0 || wheel == RoadWheels.Count - 1;
			return;
		}
	}

	/// <summary>Finds what is under the taut belt between a road wheel and the one ahead of it, which holds up the body.</summary>
	void FindBeltContact( int side, int wheel )
	{
		// The cylinder is a little smaller than a road wheel, and its bottom is a little above the belt's, in inches.
		const float RadiusFraction = 0.8f;
		const float BottomClearance = 1;
		var up = WorldRotation.Up;
		var offset = (_wheelOffsets[WheelIndex( side, wheel - 1 )] + _wheelOffsets[WheelIndex( side, wheel )]) / 2;
		var between = SidePointToWorld( (RoadWheels[wheel - 1] + RoadWheels[wheel]) / 2, side );
		var middle = between + up * (offset - RoadWheelRadius * (1 - RadiusFraction) + BottomClearance);
		FindRigidContact( side, middle, RoadWheelRadius * RadiusFraction, -up, RoadWheelRadius * RadiusFraction );
	}

	/// <summary>Finds what one end of a belt touches: between the last road wheel and the sprocket or idler, and at that wheel.</summary>
	/// <param name="from">Center of the last road wheel at that end.</param>
	/// <param name="to">Center of the sprocket or idler.</param>
	/// <param name="direction">1 for the front end, or -1 for the rear.</param>
	void FindEndContacts( int side, Vector3 from, Vector3 to, float radius, int direction )
	{
		var (forward, up) = (WorldRotation.Forward * direction, WorldRotation.Up);
		var between = SidePointToWorld( (from + to) / 2, side );
		FindRigidContact( side, between, (RoadWheelRadius + radius) / 2, (forward * 0.4f - up).Normal, RoadWheelRadius );
		FindRigidContact( side, SidePointToWorld( to, side ), radius, (forward - up).Normal, RoadWheelRadius );
		FindRigidContact( side, SidePointToWorld( to, side ), radius, forward, RoadWheelRadius );
	}

	/// <summary>The same for a belt without an idler. The last road wheel's spring climbs most things, so only steep ones count.</summary>
	void FindRearWheelContacts( int side )
	{
		var (back, up) = (WorldRotation.Backward, WorldRotation.Up);
		var center = SidePointToWorld( RoadWheels[^1], side ) + up * _wheelOffsets[WheelIndex( side, RoadWheels.Count - 1 )];
		FindRigidContact( side, center, RoadWheelRadius, (back - up).Normal, RoadWheelRadius, MinClimbableNormal );
		FindRigidContact( side, center, RoadWheelRadius, back, RoadWheelRadius, MinClimbableNormal );
	}

	/// <summary>Sweeps a cylinder as wide as the belt outwards, from inside the vehicle to just past the belt.</summary>
	/// <param name="center">Center of the cylinder where it lies in the belt.</param>
	/// <param name="startDistance">Distance inside the vehicle at which the sweep starts, in inches.</param>
	/// <param name="maxNormalUp">Surfaces that face up as much as this or more don't count.</param>
	void FindRigidContact(
		int side, Vector3 center, float radius, Vector3 direction, float startDistance, float maxNormalUp = float.MaxValue )
	{
		// In inches.
		const float SearchMargin = 2;
		var hit = SweepCylinder( center - direction * startDistance, center + direction * SearchMargin, radius );
		var facing = -direction.Dot( hit.Normal );
		if ( !hit.Hit || hit.StartedSolid || facing < 0.3f || hit.Normal.Dot( WorldRotation.Up ) >= maxNormalUp ) return;
		var depth = (startDistance - hit.Distance) * facing;
		var contact = AddContact( side, hit, center - direction * (startDistance - hit.Distance) );
		contact.IsRigid = true;
		// The belt comes out of the ground gently, and may close a gap within one tick.
		if ( depth > 0 ) contact.TargetSeparationSpeed = MathF.Min( MathF.Max( depth - 0.3f, 0 ) * 0.2f / Time.Delta, 40 );
		else contact.TargetSeparationSpeed = depth / Time.Delta;
	}

	/// <summary>Sweeps a cylinder as wide as the belt, with its axis across the vehicle.</summary>
	SceneTraceResult SweepCylinder( Vector3 from, Vector3 to, float radius ) => Scene.Trace.Cylinder( BeltWidth, radius, from, to )
		.Rotated( Rotation.LookAt( WorldRotation.Forward, WorldRotation.Left ) )
		.IgnoreGameObjectHierarchy( GameObject.Root )
		.WithoutTags( TraceTags.NonGround )
		.Run();

	/// <param name="center">Center of the cylinder at the hit.</param>
	Contact AddContact( int side, SceneTraceResult hit, Vector3 center )
	{
		var axle = WorldRotation.Left;
		var tilt = hit.Normal.Dot( axle );
		// On flat ground, the sweep returns any point across the belt's width, so its middle is used. On a side slope, it is the edge.
		var point = hit.HitPosition + axle * ((center - hit.HitPosition).Dot( axle ) - (tilt * 5).Clamp( -1, 1 ) * BeltWidth / 2);
		var across = (axle - hit.Normal * tilt).Normal;
		var contact = new Contact
		{
			Belt = side > 0 ? 0 : 1,
			Point = point,
			Normal = hit.Normal,
			Lateral = across,
			Forward = across.Cross( hit.Normal ).Normal,
			GroundBody = hit.Body,
			GroundVelocity = hit.Body.IsValid() ? hit.Body.GetVelocityAtPoint( point ) : Vector3.Zero,
			Friction = Grip * (hit.Surface?.Friction ?? 0.8f) / 0.8f
		};
		_contacts.Add( contact );
		return contact;
	}
}
