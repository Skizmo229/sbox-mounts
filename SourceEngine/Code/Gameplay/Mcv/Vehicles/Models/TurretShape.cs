using System;

namespace Source1.Mcv;

/// <summary>A turret and its guns. Positions are those on the vehicle while the turret faces ahead.</summary>
internal sealed record TurretShape
{
	internal const string TraverseBone = "turret";
	internal const string ElevationBone = "gun";
	internal const string BarrelBone = "barrel";
	internal const string SecondBarrelBone = "other_barrel";
	internal const string RoofGunTraverseBone = "hatch_ring";
	internal const string RoofGunElevationBone = "top_gun";
	internal const string LidBone = "hatch_lid";
	internal const string TrayBone = "loading_tray";
	/// <summary>How many flat sides the collision has.</summary>
	const int SideCount = 12;

	/// <summary>Path of the finished model of the turret in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The game's models that the turret is made of.</summary>
	public required VehicleShape.Piece[] Pieces { get; init; }
	/// <summary>Center of the ring that the turret turns on.</summary>
	public Vector3 RingCenter { get; init; }
	/// <summary>
	/// The turret's radius at some heights, from the bottom up. This round shape is its collision, whichever way it faces.
	/// </summary>
	public required (float Radius, float Height)[] DomeProfile { get; init; }
	/// <summary>
	/// Height of the floor of a turret that is open on top, so that only a wall around its crew is solid. 0 for a closed turret.
	/// </summary>
	public float FloorHeight { get; init; }
	/// <summary>Boxes of armor that turns with the turret, for shots to hit where it isn't round.</summary>
	public BBox[] ArmorPlates { get; init; } = [];

	/// <summary>Point that the gun goes up and down about. Its y is that of the barrel.</summary>
	public required Vector3 Trunnion { get; init; }
	/// <summary>End of the barrel.</summary>
	public required Vector3 Muzzle { get; init; }
	/// <summary>End of the second of two barrels that fire in turn.</summary>
	public Vector3? SecondMuzzle { get; init; }
	/// <summary>
	/// Ends of the barrels of a gun with more than two, in the order that they fire. These don't recoil. <see cref="Muzzle"/> is then in
	/// the middle between them.
	/// </summary>
	public Vector3[] Muzzles { get; init; } = [];
	/// <summary>End of the barrel of the coaxial machine gun.</summary>
	public Vector3 CoaxialMuzzle { get; init; }
	/// <summary>
	/// Pitch of the gun in the game's model. The gun is brought down level about the trunnion. The boxes of its parts are where they are
	/// before that.
	/// </summary>
	public float ModelPitch { get; init; }

	// The parts of the gun are told apart by either BarrelStartX or boxes. A part goes with the box that it lies wholly in.

	/// <summary>
	/// How far ahead the barrel starts. Parts wholly beyond this recoil. Those that reach across it, such as a canvas cover, stretch
	/// between the turret and the gun.
	/// </summary>
	public float BarrelStartX { get; init; }
	/// <summary>A box for each barrel. Its parts recoil with that barrel. For guns that can be seen from the inside too.</summary>
	public BBox[] BarrelParts { get; init; } = [];
	/// <summary>Boxes of what goes up and down but doesn't recoil.</summary>
	public BBox[] ElevatingParts { get; init; } = [];
	/// <summary>Boxes of what else recoils with the first barrel, such as its breech.</summary>
	public BBox[] BreechParts { get; init; } = [];
	/// <summary>Box of what stretches between the turret below and the gun above.</summary>
	public BBox? Strut { get; init; }
	public bool HasPartBoxes => BarrelParts.Length + ElevatingParts.Length > 0;
	/// <summary>Spaces of the coaxial gun's parts, which elevate although they don't reach beyond <see cref="BarrelStartX"/>.</summary>
	public VehicleShape.Disc[] CoaxialParts { get; init; } = [];
	/// <summary>Box of the tray that brings shells in line with the breech. In the game's model it is behind the breech.</summary>
	public BBox? Tray { get; init; }
	/// <summary>The upright pin that the tray swings about.</summary>
	public Vector3 TrayPivot { get; init; }
	/// <summary>The machine gun on the turret's roof.</summary>
	public RoofGunShape RoofGun { get; init; }

	/// <summary>The bones of the turret's model. Each rests at the point that it turns about.</summary>
	public VehicleShape.Bone[] Bones
	{
		get
		{
			var bones = new List<VehicleShape.Bone>
			{
				new( VehicleShape.BodyBone, null, Transform.Zero ),
				new( TraverseBone, VehicleShape.BodyBone, new( RingCenter ) ),
				new( ElevationBone, TraverseBone, new( Trunnion ) ),
				new( BarrelBone, ElevationBone, new( Trunnion ) )
			};
			if ( BarrelParts.Length >= 2 ) bones.Add( new( SecondBarrelBone, ElevationBone, new( Trunnion ) ) );
			if ( RoofGun is not null )
			{
				bones.Add( new( RoofGunTraverseBone, TraverseBone, new( RoofGun.HatchCenter ) ) );
				bones.Add( new( RoofGunElevationBone, RoofGunTraverseBone, new( RoofGun.Trunnion ) ) );
				bones.Add( new( LidBone, RoofGunTraverseBone, new( RoofGun.LidHinge ) ) );
				bones.AddRange( VehicleShape.GetBeltBones( RoofGun.ElevatingPieces, RoofGunElevationBone, RoofGun.Trunnion ) );
			}
			if ( Tray is not null ) bones.Add( new( TrayBone, TraverseBone, new( TrayPivot ) ) );
			return [.. bones];
		}
	}

	/// <summary>Name of the bone that a part of the turret goes with.</summary>
	/// <param name="part">Box around the part in the game's model.</param>
	/// <param name="isCoaxialPart">Whether the part lies wholly in one of the <see cref="CoaxialParts"/>.</param>
	internal string FindBoneName( BBox part, bool isCoaxialPart )
	{
		if ( Tray?.Contains( part ) == true ) return TrayBone;
		if ( HasPartBoxes )
		{
			var barrel = Array.FindIndex( BarrelParts, box => box.Contains( part ) );
			if ( barrel >= 0 ) return barrel == 0 ? BarrelBone : SecondBarrelBone;
			if ( BreechParts.Any( box => box.Contains( part ) ) ) return BarrelBone;
			if ( ElevatingParts.Any( box => box.Contains( part ) ) || Strut?.Contains( part ) == true ) return ElevationBone;
		}
		else
		{
			if ( part.Mins.x > BarrelStartX ) return BarrelBone;
			if ( part.Maxs.x > BarrelStartX || isCoaxialPart ) return ElevationBone;
		}
		return RoofGun is null ? TraverseBone : FindRoofBoneName( part );
	}

	/// <summary>
	/// The same for a part that isn't of the main gun: the roof gun, its ring, the lid of the hatch, or the turret itself.
	/// </summary>
	string FindRoofBoneName( BBox part )
	{
		if ( RoofGun.OriginalGun.Contains( part ) ) return RoofGunElevationBone;
		var corners = new[] { part.Mins, part.Maxs, part.Mins.WithX( part.Maxs.x ), part.Maxs.WithX( part.Mins.x ) };
		var reach = corners.Max( corner => (corner - RoofGun.HatchCenter).WithZ( 0 ).Length );
		var distance = (part.Center - RoofGun.HatchCenter).WithZ( 0 ).Length;
		if ( part.Mins.z < RoofGun.HatchCenter.z || reach > RoofGun.RingRadius || distance > RoofGun.PartRadius ) return TraverseBone;
		var isLid = part.Maxs.z <= RoofGun.MaxLidHeight && part.Mins.z >= RoofGun.MinLidHeight && distance <= RoofGun.LidRadius;
		return isLid ? LidBone : RoofGunTraverseBone;
	}

	/// <summary>
	/// Convex shapes of the turret, by their corners: one for a closed turret, or the sides of the wall and the floor of an open one.
	/// </summary>
	public IEnumerable<Vector3[]> CollisionHulls
	{
		get
		{
			if ( FloorHeight <= 0 ) return [GetRingCorners( DomeProfile )];
			var floor = GetRingCorners( [DomeProfile[0], (DomeProfile[0].Radius, FloorHeight)] );
			return Enumerable.Range( 0, SideCount ).Select( GetWallCorners ).Append( floor );
		}
	}

	/// <summary>The corner where a flat side starts.</summary>
	Vector3 GetCorner( int side, float radius, float height ) =>
		RingCenter.WithZ( height ) + Rotation.FromYaw( side * 360f / SideCount ).Forward * radius;

	/// <summary>All corners at some heights.</summary>
	Vector3[] GetRingCorners( IEnumerable<(float Radius, float Height)> rings ) =>
		[.. rings.SelectMany( ring => Enumerable.Range( 0, SideCount ).Select( side => GetCorner( side, ring.Radius, ring.Height ) ) )];

	/// <summary>The corners of one side of the wall around an open turret's crew.</summary>
	Vector3[] GetWallCorners( int side )
	{
		const float Thickness = 5;
		return DomeProfile.SelectMany( ring => new[] { side, side + 1 }.SelectMany( edge => new[]
		{
			GetCorner( edge, ring.Radius, ring.Height ),
			GetCorner( edge, ring.Radius - Thickness, ring.Height )
		} ) ).ToArray();
	}
}
