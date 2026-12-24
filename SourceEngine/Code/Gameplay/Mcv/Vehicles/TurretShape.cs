using System;

namespace Source1.Mcv;

/// <summary>A turret, and how its parts move. All places are those on the vehicle while the turret faces ahead.</summary>
internal sealed record TurretShape
{
	/// <summary>Path of the finished model of the turret in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The game's models that the turret is made of.</summary>
	public required VehicleShape.Piece[] Pieces { get; init; }
	/// <summary>Center of the ring that the turret turns on.</summary>
	public Vector3 Ring { get; init; }
	/// <summary>
	/// How far the turret reaches from its middle at some heights, from the bottom up, in inches. This round shape is what shots and walls
	/// meet, whichever way the turret faces.
	/// </summary>
	public required (float Radius, float Height)[] Dome { get; init; }
	/// <summary>
	/// Height of the floor of a turret that is open on top, so that only a wall around its crew is solid. 0 for a closed turret.
	/// </summary>
	public float Floor { get; init; }
	/// <summary>Boxes of steel that turn with the turret, where it isn't round.</summary>
	public BBox[] Plates { get; init; } = [];
	/// <summary>Point that the gun goes up and down about. It is as far to the side as the line that the gun aims along.</summary>
	public required Vector3 Trunnion { get; init; }
	/// <summary>End of the gun's barrel.</summary>
	public required Vector3 Muzzle { get; init; }
	/// <summary>End of the second barrel, for a gun with two that fire in turn.</summary>
	public Vector3? OtherMuzzle { get; init; }
	/// <summary>
	/// Ends of the barrels of a gun with more than two, in the order that they fire in. These don't slide back. <see cref="Muzzle"/> is
	/// then in the middle between them.
	/// </summary>
	public Vector3[] Muzzles { get; init; } = [];
	/// <summary>
	/// How far ahead the barrel starts. Parts wholly beyond this slide back with a shot. Those that reach from the turret to beyond it are
	/// canvas and rods, which give way to the gun.
	/// </summary>
	public float Collar { get; init; }
	/// <summary>
	/// Used instead of <see cref="Collar"/> for guns that can be seen from the inside too: a box for each barrel. Parts that lie wholly in
	/// one slide back with the shots of that barrel.
	/// </summary>
	public BBox[] Barrels { get; init; } = [];
	/// <summary>Goes with <see cref="Barrels"/>. Parts that lie wholly in one of these boxes go up and down, but don't slide.</summary>
	public BBox[] Tilting { get; init; } = [];
	/// <summary>Whether the parts of the gun are told apart by boxes, and not by <see cref="Collar"/>.</summary>
	public bool IsInBoxes => Barrels.Length + Tilting.Length > 0;
	/// <summary>Boxes of what else slides back with the first barrel, such as its breech.</summary>
	public BBox[] Sliding { get; init; } = [];
	/// <summary>Box of the parts that stretch between the turret below and the gun above.</summary>
	public BBox? Strut { get; init; }
	/// <summary>Box of the tray that brings the shells in line with the breech. In the model, the tray is behind the breech.</summary>
	public BBox? Tray { get; init; }
	/// <summary>The upright pin that the loading tray swings aside about.</summary>
	public Vector3 TrayPin { get; init; }
	/// <summary>
	/// Degrees up that the game's model has the gun. The gun is brought down level about <see cref="Trunnion"/>. The boxes above are where
	/// its parts are before that.
	/// </summary>
	public float Raised { get; init; }
	/// <summary>End of the barrel of the machine gun next to the main gun.</summary>
	public Vector3 BesideMuzzle { get; init; }
	/// <summary>Round spaces of the parts that go up and down with the main gun because of the machine gun next to it.</summary>
	public VehicleShape.Round[] Beside { get; init; } = [];
	/// <summary>The machine gun on the turret's roof.</summary>
	public TopGunShape Top { get; init; }

	/// <summary>Names of the bones of the turret's model.</summary>
	internal const string Turn = "turret", Gun = "gun", Barrel = "barrel", OtherBarrel = "other_barrel",
		TopTurn = "hatch_ring", TopGun = "top_gun", Lid = "hatch_lid", LoadingTray = "loading_tray";

	/// <summary>The bones of the turret's model. Each rests at the point that it turns about.</summary>
	public VehicleShape.Bone[] Bones
	{
		get
		{
			var bones = new List<VehicleShape.Bone>
			{
				new( VehicleShape.Body, null, Transform.Zero ),
				new( Turn, VehicleShape.Body, new( Ring ) ),
				new( Gun, Turn, new( Trunnion ) ),
				new( Barrel, Gun, new( Trunnion ) )
			};
			if ( Barrels.Length >= 2 ) bones.Add( new( OtherBarrel, Gun, new( Trunnion ) ) );
			if ( Top is not null )
			{
				bones.Add( new( TopTurn, Turn, new( Top.Hatch ) ) );
				bones.Add( new( TopGun, TopTurn, new( Top.Trunnion ) ) );
				bones.Add( new( Lid, TopTurn, new( Top.Hinge ) ) );
				bones.AddRange( VehicleShape.BeltBones( Top.Added, TopGun, Top.Trunnion ) );
			}
			if ( Tray is not null ) bones.Add( new( LoadingTray, Turn, new( TrayPin ) ) );
			return [.. bones];
		}
	}

	/// <summary>Name of the bone that a part of the turret goes with.</summary>
	/// <param name="part">Box around the part in the game's model.</param>
	/// <param name="isBeside">Whether the part lies wholly in one of the spaces of <see cref="Beside"/>.</param>
	internal string BoneOf( BBox part, bool isBeside )
	{
		if ( Tray?.Contains( part ) == true ) return LoadingTray;
		if ( IsInBoxes )
		{
			var barrel = Array.FindIndex( Barrels, box => box.Contains( part ) );
			if ( barrel >= 0 ) return barrel == 0 ? Barrel : OtherBarrel;
			if ( Sliding.Any( box => box.Contains( part ) ) ) return Barrel;
			if ( Tilting.Any( box => box.Contains( part ) ) || Strut?.Contains( part ) == true ) return Gun;
		}
		else
		{
			if ( part.Mins.x > Collar ) return Barrel;
			if ( part.Maxs.x > Collar || isBeside ) return Gun;
		}
		return Top is null ? Turn : BoneOnRoof( part );
	}

	/// <summary>
	/// Name of the bone that a part goes with that isn't part of the main gun: that of the machine gun on the roof, its ring, the lid of
	/// the hatch, or the turret.
	/// </summary>
	string BoneOnRoof( BBox part )
	{
		if ( Top.Gun.Contains( part ) ) return TopGun;
		var corners = new[] { part.Mins, part.Maxs, part.Mins.WithX( part.Maxs.x ), part.Maxs.WithX( part.Mins.x ) };
		var reach = corners.Max( corner => (corner - Top.Hatch).WithZ( 0 ).Length );
		if ( part.Mins.z < Top.Hatch.z || reach > Top.Radius ) return Turn;
		var isLid = part.Maxs.z <= Top.LidTop && part.Mins.z >= Top.LidBottom
			&& (part.Center - Top.Hatch).WithZ( 0 ).Length <= Top.LidRadius;
		return isLid ? Lid : TopTurn;
	}

	/// <summary>How many flat sides the solid shape of a turret has.</summary>
	const int Sides = 12;

	/// <summary>
	/// The solid shapes of the turret, each by its corners: one for a closed turret, or the pieces of the wall and the floor of a turret
	/// that is open on top.
	/// </summary>
	public IEnumerable<Vector3[]> Solids
	{
		get
		{
			if ( Floor <= 0 ) return [AllCorners( Dome )];
			return Enumerable.Range( 0, Sides ).Select( WallCorners ).Append( AllCorners( [Dome[0], (Dome[0].Radius, Floor)] ) );
		}
	}

	/// <summary>The corner where one flat side starts, that far from the turret's middle at that height.</summary>
	Vector3 Corner( int side, float radius, float height ) =>
		Ring.WithZ( height ) + Rotation.FromYaw( side * 360f / Sides ).Forward * radius;

	/// <summary>The corners of a round shape with that size at some heights.</summary>
	Vector3[] AllCorners( IEnumerable<(float Radius, float Height)> rings ) =>
		[.. rings.SelectMany( ring => Enumerable.Range( 0, Sides ).Select( side => Corner( side, ring.Radius, ring.Height ) ) )];

	/// <summary>The corners of one flat side of the wall around an open turret's crew.</summary>
	Vector3[] WallCorners( int side )
	{
		const float Thickness = 5;
		return Dome.SelectMany( ring => new[] { side, side + 1 }.SelectMany( edge => new[]
		{
			Corner( edge, ring.Radius, ring.Height ),
			Corner( edge, ring.Radius - Thickness, ring.Height )
		} ) ).ToArray();
	}
}

/// <summary>
/// A machine gun on the ring of a hatch in the turret's roof, or on a post on the turret's rim. It turns with the turret.
/// </summary>
internal sealed record TopGunShape
{
	/// <summary>Center of the hatch at the height of its rim, or of the gun's post.</summary>
	public required Vector3 Hatch { get; init; }
	/// <summary>How far from there everything is that turns with the gun, in inches.</summary>
	public required float Radius { get; init; }
	/// <summary>Height that the lid doesn't reach above.</summary>
	public required float LidTop { get; init; }
	/// <summary>Height that the lid doesn't reach below, for a lid on top of a cupola that has the same middle.</summary>
	public float LidBottom { get; init; } = float.MinValue;
	/// <summary>Point that the lid opens about.</summary>
	public required Vector3 Hinge { get; init; }
	/// <summary>
	/// How far from the middle of the hatch the lid's parts are at most, in inches. What is further away stays on the ring, for a ring with
	/// handles and bolts around the lid.
	/// </summary>
	public float LidRadius { get; init; } = float.MaxValue;
	/// <summary>Box of the gun that was made with the turret.</summary>
	public required BBox Gun { get; init; }
	/// <summary>Other models that go up and down with the gun, in place of the one that was made with the turret.</summary>
	public VehicleShape.Piece[] Added { get; init; } = [];
	/// <summary>Point that the gun goes up and down about.</summary>
	public required Vector3 Trunnion { get; init; }
	/// <summary>End of the gun's barrel.</summary>
	public required Vector3 Muzzle { get; init; }
	/// <summary>Where the gunner's left hand goes.</summary>
	public required Vector3 LeftHand { get; init; }
	/// <summary>Where the gunner's right hand goes.</summary>
	public required Vector3 RightHand { get; init; }
	/// <summary>Where the gun throws out its empty cases.</summary>
	public required Vector3 Ejector { get; init; }
}
