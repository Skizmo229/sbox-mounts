using System;

namespace Source1;

/// <summary>
/// CS:GO's particle precipitation (func_precipitation, type 8): three particle systems that the map names play around the viewer while the
/// viewer is in a volume or close to it. Each client runs its own systems, around its own view.
/// </summary>
[Category( "Source 1" )]
public sealed class MapPrecipitation : Component
{
	/// <summary>The mount that has the particle systems, such as mcv.</summary>
	[Property] public string Mount { get; set; }
	/// <summary>Size of the volume in inches, centered on this object.</summary>
	[Property] public Vector3 Size { get; set; }
	/// <summary>The system that plays above the viewer while they are in the volume or close to it (particleouterdef).</summary>
	[Property] public string Outer { get; set; }
	/// <summary>The system that plays just ahead of the viewer (particleinnerneardef).</summary>
	[Property] public string InnerNear { get; set; }
	/// <summary>The system that plays farther ahead of the viewer (particleinnerfardef).</summary>
	[Property] public string InnerFar { get; set; }
	/// <summary>Scales how many particles are made: the entity's renderamt over 100.</summary>
	[Property] public float Amount { get; set; } = 1;
	/// <summary>
	/// How close to the volume the viewer has to be for the two inner systems to play too, in inches (innerparticledist).
	/// </summary>
	[Property] public float InnerDistance { get; set; } = 180;

	[ConVar( "r_rainparticledensity", ConVarFlags.Saved, Min = 0, Max = 10,
		Help = "How many rain, ash and fog particles a map's precipitation makes. 1 is the game's own amount." )]
	public static float Density { get; set; } = 1;

	/// <summary>How far from the viewer the volume is looked for, in inches.</summary>
	const float RayLength = 320;
	/// <summary>How close to the volume the viewer has to be for the outer system to play, in inches.</summary>
	const float OuterDistance = 300;
	/// <summary>How high above the viewer the systems are placed, in inches.</summary>
	const float Height = 180;
	/// <summary>How far ahead of the viewer the two inner systems are placed, in inches.</summary>
	const float NearAhead = 32, FarAhead = 100;
	/// <summary>
	/// Seconds between tests of the volume, which also move the systems. This number is ours; the game uses a short timer too.
	/// </summary>
	const float Interval = 0.1f;
	/// <summary>Seconds that a released system, which makes no new particles, stays so that its last ones can fall.</summary>
	const float ReleaseTime = 10;

	public BBox Bounds => BBox.FromPositionAndSize( WorldPosition, Size );

	/// <summary>The systems that are playing, or null.</summary>
	GameObject outer, near, far;
	readonly List<(GameObject Effect, RealTimeSince Since)> released = [];
	TimeUntil nextTest;

	protected override void OnEnabled() => PrecipitationVolumes.Add( this, Bounds, blocking: false );

	protected override void OnDisabled()
	{
		PrecipitationVolumes.Remove( this );
		Clear( ref outer );
		Clear( ref near );
		Clear( ref far );
		foreach ( var (effect, _) in released ) effect?.Destroy();
		released.Clear();
	}

	protected override void OnUpdate()
	{
		RemoveReleased();
		if ( !nextTest || Application.IsDedicatedServer ) return;
		nextTest = Interval;

		if ( Scene.Camera is not { } camera )
		{
			Release( ref outer );
			Clear( ref near );
			Clear( ref far );
			return;
		}

		var eye = camera.WorldPosition;
		var heading = Rotation.FromYaw( camera.WorldRotation.Yaw() );
		var forward = heading.Forward;
		var bounds = Bounds;
		var distance = DistanceTo( bounds, eye, forward, heading.Right );
		var above = Vector3.Up * Height;
		var density = Density * Amount;
		if ( bounds.Contains( eye ) || distance < InnerDistance )
		{
			Run( ref outer, Outer, eye + above, density );
			Run( ref near, InnerNear, eye + forward * NearAhead + above, density );
			// A new far system starts as far ahead as InnerDistance, then follows the viewer at FarAhead.
			Run( ref far, InnerFar, eye + forward * (far.IsValid() ? FarAhead : InnerDistance) + above, density );
		}
		else if ( distance < OuterDistance )
		{
			Run( ref outer, Outer, eye + above, density );
			Clear( ref near );
			Clear( ref far );
		}
		else
		{
			Release( ref outer );
			Clear( ref near );
			Clear( ref far );
		}
	}

	/// <summary>
	/// How far a volume is from the viewer, along four rays: straight ahead, halfway to each side, and up. float.MaxValue when no ray
	/// enters the volume.
	/// </summary>
	static float DistanceTo( BBox volume, Vector3 eye, Vector3 forward, Vector3 right )
	{
		var nearest = float.MaxValue;
		foreach ( var direction in new[] { forward, (forward - right).Normal, (forward + right).Normal, Vector3.Up } )
			if ( PrecipitationVolumes.Enter( volume, eye, direction, RayLength ) is { } distance )
				nearest = MathF.Min( nearest, distance );
		return nearest;
	}

	/// <summary>Starts a system if it isn't playing yet, moves it, and sets how many particles it makes.</summary>
	void Run( ref GameObject effect, string name, Vector3 position, float density )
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
			scale.Apply( scale.ControlPoint == 3 ? density : 1 );
	}

	/// <summary>Stops a system from making particles and lets those already there fall.</summary>
	void Release( ref GameObject effect )
	{
		if ( effect.IsValid() )
		{
			foreach ( var emitter in effect.GetComponentsInChildren<ParticleEmitter>( true ) ) emitter.Enabled = false;
			released.Add( (effect, 0) );
		}
		effect = null;
	}

	/// <summary>Removes the released systems whose last particles have had time to fall.</summary>
	void RemoveReleased()
	{
		for ( var i = released.Count - 1; i >= 0; i-- )
		{
			if ( released[i].Effect.IsValid() && released[i].Since < ReleaseTime ) continue;
			released[i].Effect?.Destroy();
			released.RemoveAt( i );
		}
	}

	/// <summary>Removes a system at once, with its particles.</summary>
	static void Clear( ref GameObject effect )
	{
		effect?.Destroy();
		effect = null;
	}
}

/// <summary>A map's func_precipitation_blocker: a box that particle precipitation doesn't fall into, or appear below.</summary>
[Category( "Source 1" )]
public sealed class MapPrecipitationBlocker : Component
{
	/// <summary>Size of the box in inches, centered on this object.</summary>
	[Property] public Vector3 Size { get; set; }

	public BBox Bounds => BBox.FromPositionAndSize( WorldPosition, Size );

	protected override void OnEnabled() => PrecipitationVolumes.Add( this, Bounds, blocking: true );
	protected override void OnDisabled() => PrecipitationVolumes.Remove( this );
}
