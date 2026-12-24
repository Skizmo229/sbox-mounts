using System;

namespace Source1.Mcv;

/// <summary>
/// The wheels of a vehicle with two rear axles. The Sandbox game drives such a vehicle on a single rear axle in the middle between them.
/// These wheels turn as those of that axle do, and each goes up and down with the ground under it.
/// </summary>
[Title( "Vehicle Tandem Axles" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleTandem : Component
{
	/// <summary>Names of the wheels' bones, each with the name of the bone of the Sandbox game's rear wheel on the same side.</summary>
	[Property] public Dictionary<string, string> Wheels { get; set; } = [];
	/// <summary>Radius of a wheel in inches.</summary>
	[Property] public float Radius { get; set; }

	/// <summary>
	/// How far a wheel can be above or below the middle one, in inches, which is as far as the springs between two axles let them go.
	/// </summary>
	const float Travel = 7;
	/// <summary>How fast the wheels follow the ground, as those of the Sandbox game do.</summary>
	const float Rate = 30;
	/// <summary>Where along a tire the ground is felt for, in radii ahead of its middle.</summary>
	static readonly float[] Feelers = [-0.6f, 0, 0.6f];

	/// <summary>How far each wheel is above the middle one, in inches.</summary>
	readonly Dictionary<string, float> _height = [];

	/// <summary>Moves the bones of the wheels.</summary>
	internal void Pose()
	{
		if ( Application.IsHeadless || GetComponent<SkinnedModelRenderer>() is not { Model: { } model } renderer ) return;
		GameObject Find( string name ) => model.Bones.GetBone( name ) is { } bone ? renderer.GetBoneObject( bone ) : null;
		foreach ( var (name, hubName) in Wheels )
		{
			if ( Find( name ) is not { IsValid: true } wheel || Find( hubName ) is not { IsValid: true } hub ) continue;
			if ( Find( $"{hubName}_spin" ) is not { IsValid: true } spin ) continue;
			var middle = WorldTransform.PointToLocal( hub.WorldPosition );
			var rest = model.Bones.GetBone( name ).LocalTransform.Position;
			var height = FindHeight( rest.WithZ( middle.z ) );
			_height[name] = _height.TryGetValue( name, out var last )
				? last + (height - last) * (1 - MathF.Exp( -Rate * Time.Delta ))
				: height;

			wheel.Flags |= GameObjectFlags.ProceduralBone;
			var place = WorldTransform.PointToWorld( rest.WithZ( middle.z + _height[name] ) );
			wheel.WorldTransform = new Transform( place, spin.WorldRotation, WorldScale );
		}
	}

	/// <summary>How far the ground lets a wheel be above a point on the vehicle, or below it if this is negative, in inches.</summary>
	float FindHeight( Vector3 center )
	{
		var height = -Travel;
		foreach ( var ahead in Feelers )
		{
			// A tire is round, so away from its middle it is higher above the ground.
			var reach = Radius * MathF.Sqrt( 1 - ahead * ahead );
			var top = WorldTransform.PointToWorld( center.WithZ( center.z + Travel ) + Vector3.Forward * (ahead * Radius) );
			var ground = Scene.Trace.Ray( top, top - WorldRotation.Up * (Travel * 2 + reach) )
				.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( SandboxVehicle.NoGround ).Run();
			if ( ground.Hit && !ground.StartedSolid ) height = MathF.Max( height, Travel + reach - ground.Distance );
		}
		return MathF.Min( height, Travel );
	}
}

/// <summary>
/// Moves the wheels of vehicles with two rear axles, after the Sandbox game has put every bone where it thinks that it goes, and before the
/// model looks where that is.
/// </summary>
public sealed class VehicleTandems : GameObjectSystem<VehicleTandems>
{
	public VehicleTandems( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -1000, Pose, nameof( VehicleTandems ) );

	void Pose()
	{
		foreach ( var tandem in Scene.GetAll<VehicleTandem>() ) tandem.Pose();
	}
}
