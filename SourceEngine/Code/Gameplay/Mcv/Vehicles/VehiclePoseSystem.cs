namespace Source1.Mcv;

/// <summary>
/// Poses bikes, cyclos, tracks, trailers, tandem axles and seated soldiers in every frame, on every machine. They are in one place because
/// the order matters. What doesn't depend on it, such as a turret, poses itself.
/// </summary>
public sealed class VehiclePoseSystem : GameObjectSystem<VehiclePoseSystem>
{
	public VehiclePoseSystem( Scene scene ) : base( scene )
	{
		// The Sandbox game's vehicles have reset their bones by now, and pose their riders later in this stage. The riders reach for the
		// grips and pedals of a bike, so bikes come first.
		Listen( Stage.UpdateBones, -1100, PoseBikes, "Pose bikes" );
		// The vehicles and the soldiers' own animations have moved.
		Listen( Stage.UpdateBones, -1000, SeatSoldiers, "Seat soldiers in vehicles" );
		// The Sandbox game's vehicles have posed their drivers, and the bodies haven't read where their hands and feet go yet.
		Listen( Stage.UpdateBones, -890, PoseRiders, "Fit riders to their bikes" );
		// The Sandbox game's wheels are in place, and the models haven't read their bones yet.
		Listen( Stage.UpdateBones, -1000, PoseTandemAxles, "Pose tandem axles" );
		Listen( Stage.UpdateBones, -900, PoseTrailers, "Pose trailers" );
		Listen( Stage.UpdateBones, -900, PoseCyclos, "Pose cyclos" );
		// Tracks write to the drawn model directly, after the engine has placed its bones.
		Listen( Stage.FinishUpdate, 100, PoseTracks, "Pose tracks" );
	}

	/// <summary>Keeps the engine from moving bones that a component poses.</summary>
	internal static void TakeOverBones( IEnumerable<GameObject> bones )
	{
		foreach ( var bone in bones.Where( bone => bone.IsValid() ) ) bone.Flags |= GameObjectFlags.ProceduralBone;
	}

	void PoseBikes()
	{
		foreach ( var bike in Scene.GetAll<VehicleBike>() ) bike.Pose();
	}

	void SeatSoldiers()
	{
		// All seats release first. Otherwise, one could undo what another has just done to the same soldier.
		foreach ( var seat in Scene.GetAll<VehicleSeat>() ) seat.ReleaseDepartedSoldier();
		foreach ( var seat in Scene.GetAll<VehicleSeat>() ) seat.PoseSoldier();
	}

	void PoseTandemAxles()
	{
		foreach ( var axles in Scene.GetAll<VehicleTandemAxles>() ) axles.Pose();
	}

	void PoseTrailers()
	{
		foreach ( var trailer in Scene.GetAll<VehicleTrailer>() ) trailer.Pose();
	}

	void PoseCyclos()
	{
		foreach ( var cyclo in Scene.GetAll<VehicleCyclo>() ) cyclo.Pose();
	}

	void PoseRiders()
	{
		foreach ( var bike in Scene.GetAll<VehicleBike>() ) bike.PoseRider();
		foreach ( var cyclo in Scene.GetAll<VehicleCyclo>() ) cyclo.PoseRider();
	}

	void PoseTracks()
	{
		foreach ( var tracks in Scene.GetAll<VehicleTracks>() ) tracks.Pose();
	}
}
