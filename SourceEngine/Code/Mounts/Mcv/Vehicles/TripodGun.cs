namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// One of the game's guns on tripods, without the tripod. They look better than the guns that are made with its vehicles, so they go on
	/// the vehicles in place of those. Positions are in the space of the gun's model, where the gun points along -y.
	/// </summary>
	/// <param name="Path">The gun's model file.</param>
	/// <param name="TiltingBones">The bones of what goes up and down.</param>
	/// <param name="Anchor">
	/// The point by which the gun is put on a vehicle: the middle of its trunnion, or the end of its grips at the height of its barrel.
	/// </param>
	sealed record TripodGun( string Path, string[] TiltingBones, Vector3 Anchor )
	{
		/// <summary>A material whose triangles are left out, such as the tripod's.</summary>
		public string ExcludedMaterial { get; init; }
		/// <summary>
		/// The bones that the rounds of the belt hang from, starting at the gun. Null for a gun whose firing clip doesn't move them.
		/// </summary>
		public string[] BeltBones { get; init; }
		/// <summary>The bone of the fork that holds the gun's trunnion. It only turns with the gun.</summary>
		public string ForkBone { get; init; }
		public required Vector3 Muzzle { get; init; }
		public required Vector3 LeftHand { get; init; }
		public required Vector3 RightHand { get; init; }
		/// <summary>Where the empty cases come out.</summary>
		public Vector3 Ejector { get; init; }

		/// <summary>Puts the gun on a vehicle, with its <see cref="Anchor"/> at the given position while it points ahead.</summary>
		/// <param name="scale">
		/// How much bigger the gun is made. The American vehicles' models are a little bigger than the real ones, and so are their guns.
		/// </param>
		public PlacedGun PlaceAt( float x, float y, float z, float scale = 1 ) => new( this, new( x, y, z ), scale );
	}

	/// <summary>A <see cref="TripodGun"/> on a vehicle. Positions are on the vehicle while the gun points ahead.</summary>
	sealed record PlacedGun( TripodGun Gun, Vector3 Position, float Scale )
	{
		public Vector3 Muzzle => ToVehicle( Gun.Muzzle );
		public Vector3 LeftHand => ToVehicle( Gun.LeftHand );
		public Vector3 RightHand => ToVehicle( Gun.RightHand );
		public Vector3 Ejector => ToVehicle( Gun.Ejector );

		Vector3 ToVehicle( Vector3 point ) => Position + Rotation.FromYaw( 90 ) * (point - Gun.Anchor) * Scale;

		/// <summary>What of the gun goes up and down.</summary>
		/// <param name="facing">Degrees to the left of ahead that the vehicle's own model has the gun.</param>
		/// <param name="axis">What the gun turns on, and is turned about to face that way.</param>
		public VehicleShape.Piece GetTiltingPiece( float facing = 0, Vector3 axis = default ) =>
			CreatePiece( Gun.TiltingBones, facing, axis );

		/// <summary>The gun's fork. The parameters are those of <see cref="GetTiltingPiece"/>.</summary>
		public VehicleShape.Piece GetTurningPiece( float facing = 0, Vector3 axis = default ) =>
			CreatePiece( [Gun.ForkBone], facing, axis );

		VehicleShape.Piece CreatePiece( string[] bones, float facing, Vector3 axis ) => new(
			Gun.Path,
			Yaw: 90 + facing,
			IsSolid: false,
			Position: axis + Rotation.FromYaw( facing ) * (ToVehicle( Vector3.Zero ) - axis),
			Scale: Vector3.One * Scale,
			IncludedBones: bones )
		{
			ExcludedMaterial = Gun.ExcludedMaterial,
			BeltBones = bones == Gun.TiltingBones ? Gun.BeltBones : null
		};
	}
}
