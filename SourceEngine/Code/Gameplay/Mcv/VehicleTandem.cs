using System;

namespace Source1.Mcv;

/// <summary>
/// The wheels of a vehicle with two rear axles. The Sandbox game drives it on one, in the middle between them. These turn as that one's do, and
/// each goes up and down with the ground under it.
/// </summary>
[Title( "Vehicle Tandem Axles" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleTandem : Component
{
	/// <summary>The bones of the wheels, with the one of the middle wheel that each goes by.</summary>
	[Property] public Dictionary<string, string> Wheels { get; set; } = [];
	[Property] public float Radius { get; set; }

	/// <summary>How far a wheel can be above or below the middle one, which is as far as the springs between two axles let them go.</summary>
	const float Travel = 7;
	/// <summary>How fast they follow the ground, as the Sandbox game's own do.</summary>
	const float Rate = 30;
	/// <summary>Where along a tyre it feels for the ground, in radii from the middle.</summary>
	static readonly float[] Feelers = [-0.6f, 0, 0.6f];

	readonly Dictionary<string, float> _height = [];

	internal void Pose()
	{
		if ( Application.IsHeadless || GetComponent<SkinnedModelRenderer>() is not { Model: { } model } renderer ) return;
		GameObject Find( string name ) => model.Bones.GetBone( name ) is { } bone ? renderer.GetBoneObject( bone ) : null;
		foreach ( var (name, hubName) in Wheels )
		{
			if ( Find( name ) is not { IsValid: true } wheel || Find( hubName ) is not { IsValid: true } hub || Find( $"{hubName}_spin" ) is not { IsValid: true } spin ) continue;
			var middle = WorldTransform.PointToLocal( hub.WorldPosition );
			var rest = model.Bones.GetBone( name ).LocalTransform.Position;
			var height = -Travel;
			foreach ( var ahead in Feelers )
			{
				// A tyre is round, so it is higher above the ground there than under its middle.
				var reach = Radius * MathF.Sqrt( 1 - ahead * ahead );
				var top = WorldTransform.PointToWorld( rest.WithZ( middle.z + Travel ) + Vector3.Forward * (ahead * Radius) );
				var ground = Scene.Trace.Ray( top, top - WorldRotation.Up * (Travel * 2 + reach) ).IgnoreGameObjectHierarchy( GameObject.Root )
					.WithoutTags( "player", "npc", "trigger", "projectile", "playerclip" ).Run();
				if ( ground.Hit && !ground.StartedSolid ) height = MathF.Max( height, Travel + reach - ground.Distance );
			}
			height = MathF.Min( height, Travel );
			_height[name] = _height.TryGetValue( name, out var last ) ? last + (height - last) * (1 - MathF.Exp( -Rate * Time.Delta )) : height;

			wheel.Flags |= GameObjectFlags.ProceduralBone;
			wheel.WorldTransform = new Transform( WorldTransform.PointToWorld( rest.WithZ( middle.z + _height[name] ) ), spin.WorldRotation, WorldScale );
		}
	}
}

/// <summary>Moves them after the Sandbox game has put every bone where it thinks it goes, and before the model looks where that is.</summary>
public sealed class VehicleTandems : GameObjectSystem<VehicleTandems>
{
	public VehicleTandems( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -1000, Pose, nameof( VehicleTandems ) );

	void Pose()
	{
		foreach ( var tandem in Scene.GetAll<VehicleTandem>() ) tandem.Pose();
	}
}
