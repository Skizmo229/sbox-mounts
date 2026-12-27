using System;

namespace Source1.Mcv;

/// <summary>
/// Poses the four rear wheels of a vehicle with two rear axles, each on the ground under it. The Sandbox game drives it on one invisible
/// axle halfway between them, and the wheels turn with that one.
/// </summary>
[Title( "Vehicle Tandem Axles" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleTandemAxles : Component
{
	/// <summary>How far the springs let a wheel go above or below the invisible axle, in inches.</summary>
	const float MaxTravel = 7;
	/// <summary>Rate at which the wheels follow the ground, per second. The Sandbox game's wheels use the same.</summary>
	const float WheelFollowRate = 30;
	/// <summary>Where the ground under a tire is looked for, in radii ahead of its center.</summary>
	static readonly float[] ProbeOffsets = [-0.6f, 0, 0.6f];

	/// <summary>The bone of each wheel, and the bone of the Sandbox game's rear wheel on the same side.</summary>
	[Property] public Dictionary<string, string> Wheels { get; set; } = [];
	/// <summary>In inches.</summary>
	[Property] public float WheelRadius { get; set; }

	/// <summary>Height of each wheel above the invisible axle, in inches.</summary>
	readonly Dictionary<string, float> _wheelOffsets = [];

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
			var height = FindWheelOffset( rest.WithZ( middle.z ) );
			_wheelOffsets[name] = _wheelOffsets.TryGetValue( name, out var last )
				? last + (height - last) * (1 - MathF.Exp( -WheelFollowRate * Time.Delta ))
				: height;

			wheel.Flags |= GameObjectFlags.ProceduralBone;
			var place = WorldTransform.PointToWorld( rest.WithZ( middle.z + _wheelOffsets[name] ) );
			wheel.WorldTransform = new Transform( place, spin.WorldRotation, WorldScale );
		}
	}

	/// <summary>How far the ground lifts a wheel above a point on the vehicle, in inches. Negative if the wheel hangs lower.</summary>
	float FindWheelOffset( Vector3 center )
	{
		var height = -MaxTravel;
		foreach ( var ahead in ProbeOffsets )
		{
			// Height of the tire's center above its tread at this offset.
			var reach = WheelRadius * MathF.Sqrt( 1 - ahead * ahead );
			var top = WorldTransform.PointToWorld( center.WithZ( center.z + MaxTravel ) + Vector3.Forward * (ahead * WheelRadius) );
			var ground = Scene.Trace.Ray( top, top - WorldRotation.Up * (MaxTravel * 2 + reach) )
				.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( TraceTags.NonGround ).Run();
			if ( ground.Hit && !ground.StartedSolid ) height = MathF.Max( height, MaxTravel + reach - ground.Distance );
		}
		return MathF.Min( height, MaxTravel );
	}
}
