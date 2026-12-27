using System;

namespace Source1;

/// <summary>
/// CS:GO's particle precipitation (func_precipitation of type 8): three particle systems, named by the map, that follow the viewer in the
/// volume and close to it. Each client runs its own, around its own view.
/// </summary>
[Category( "Source 1" )]
public sealed class MapPrecipitation : Component
{
	/// <summary>Length of the rays that look for the volume, in inches.</summary>
	const float RayLength = 320;
	/// <summary>Distance to the volume in inches below which the outer system plays.</summary>
	const float OuterDistance = 300;

	// Where the systems are, above and ahead of the viewer, in inches
	const float VerticalOffset = 180;
	const float NearForwardOffset = 32;
	const float FarForwardOffset = 100;
	/// <summary>Seconds between checks of the volume, which also move the systems. An estimate: the game has a short timer too.</summary>
	const float UpdateInterval = 0.1f;
	/// <summary>Seconds in which the last particles of a stopped system can fall.</summary>
	const float ReleasedLifetime = 10;

	/// <summary>The mount that has the particle systems, such as mcv.</summary>
	[Property] public string Mount { get; set; }
	/// <summary>Size of the volume in inches, centered on this object.</summary>
	[Property] public Vector3 Size { get; set; }
	/// <summary>The system above the viewer (particleouterdef).</summary>
	[Property] public string OuterSystem { get; set; }
	/// <summary>The system just ahead of the viewer (particleinnerneardef).</summary>
	[Property] public string InnerNearSystem { get; set; }
	/// <summary>The system farther ahead of the viewer (particleinnerfardef).</summary>
	[Property] public string InnerFarSystem { get; set; }
	/// <summary>Scales the emission rate: the entity's renderamt over 100.</summary>
	[Property] public float DensityScale { get; set; } = 1;
	/// <summary>Distance to the volume in inches below which the two inner systems play too (innerparticledist).</summary>
	[Property] public float InnerDistance { get; set; } = 180;

	[ConVar( "r_rainparticledensity", ConVarFlags.Saved, Min = 0, Max = 10,
		Help = "How many rain, ash and fog particles a map's precipitation makes. 1 is the game's own amount." )]
	public static float Density { get; set; } = 1;

	public BBox Bounds => BBox.FromPositionAndSize( WorldPosition, Size );

	GameObject _outer, _innerNear, _innerFar;
	readonly List<(GameObject Effect, RealTimeSince Since)> _released = [];
	TimeUntil _nextUpdate;

	protected override void OnEnabled() => PrecipitationVolumes.Add( this, Bounds, isBlocker: false );

	protected override void OnDisabled()
	{
		PrecipitationVolumes.Remove( this );
		DestroySystem( ref _outer );
		DestroySystem( ref _innerNear );
		DestroySystem( ref _innerFar );
		foreach ( var (effect, _) in _released ) effect?.Destroy();
		_released.Clear();
	}

	protected override void OnUpdate()
	{
		DestroyExpired();
		if ( !_nextUpdate || Application.IsDedicatedServer ) return;
		_nextUpdate = UpdateInterval;

		if ( Scene.Camera is not { } camera )
		{
			StopSystems();
			return;
		}

		var eye = camera.WorldPosition;
		var heading = Rotation.FromYaw( camera.WorldRotation.Yaw() );
		var forward = heading.Forward;
		var bounds = Bounds;
		var distance = MeasureDistance( bounds, eye, forward, heading.Right );
		var above = Vector3.Up * VerticalOffset;
		var density = Density * DensityScale;
		if ( bounds.Contains( eye ) || distance < InnerDistance )
		{
			UpdateSystem( ref _outer, OuterSystem, eye + above, density );
			UpdateSystem( ref _innerNear, InnerNearSystem, eye + forward * NearForwardOffset + above, density );
			// A new far system starts as far ahead as InnerDistance, then follows the viewer at FarForwardOffset
			var ahead = _innerFar.IsValid() ? FarForwardOffset : InnerDistance;
			UpdateSystem( ref _innerFar, InnerFarSystem, eye + forward * ahead + above, density );
		}
		else if ( distance < OuterDistance )
		{
			UpdateSystem( ref _outer, OuterSystem, eye + above, density );
			DestroySystem( ref _innerNear );
			DestroySystem( ref _innerFar );
		}
		else
		{
			StopSystems();
		}
	}

	/// <summary>Along four rays: ahead, halfway to each side, and up. float.MaxValue if none enters the volume.</summary>
	static float MeasureDistance( BBox volume, Vector3 eye, Vector3 forward, Vector3 right )
	{
		var nearest = float.MaxValue;
		foreach ( var direction in new[] { forward, (forward - right).Normal, (forward + right).Normal, Vector3.Up } )
			if ( PrecipitationVolumes.FindEntryDistance( volume, eye, direction, RayLength ) is { } distance )
				nearest = MathF.Min( nearest, distance );
		return nearest;
	}

	/// <summary>Starts a system if needed, moves it, and sets its density, which is control point 3.</summary>
	void UpdateSystem( ref GameObject effect, string name, Vector3 position, float density )
	{
		if ( !effect.IsValid() )
		{
			effect = null;
			if ( string.IsNullOrWhiteSpace( name ) || !MountedEffects.Exists( name, Mount ) ) return;
			effect = MountedEffects.Attach( name, GameObject, Mount );
			if ( !effect.IsValid() ) return;
			effect.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		}
		effect.WorldPosition = position;
		effect.WorldRotation = Rotation.Identity;
		foreach ( var scale in effect.GetComponentsInChildren<SourceParticleEmissionScale>( true ) )
			scale.SetScale( scale.ControlPoint == 3 ? density : 1 );
	}

	/// <summary>Lets the outer system's last particles fall. The inner ones disappear at once.</summary>
	void StopSystems()
	{
		if ( _outer.IsValid() )
		{
			MapParticleSystem.StopEmission( _outer );
			_released.Add( (_outer, 0) );
		}
		_outer = null;
		DestroySystem( ref _innerNear );
		DestroySystem( ref _innerFar );
	}

	void DestroyExpired()
	{
		for ( var i = _released.Count - 1; i >= 0; i-- )
		{
			if ( _released[i].Effect.IsValid() && _released[i].Since < ReleasedLifetime ) continue;
			_released[i].Effect?.Destroy();
			_released.RemoveAt( i );
		}
	}

	static void DestroySystem( ref GameObject effect )
	{
		effect?.Destroy();
		effect = null;
	}
}
