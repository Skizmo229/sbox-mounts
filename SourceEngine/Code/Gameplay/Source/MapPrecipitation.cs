using System;

namespace Source1;

/// <summary>
/// CS:GO's particle precipitation (func_precipitation, type 8): the three particle systems the map names play around the viewer while
/// they are in the volume or close to it. Each client runs its own, around its own view.
/// </summary>
[Category( "Source 1" )]
public sealed class MapPrecipitation : Component
{
	[Property] public string Mount { get; set; }
	/// <summary>The volume, centred on this object.</summary>
	[Property] public Vector3 Size { get; set; }
	/// <summary>particleouterdef: runs while the viewer is in the volume or close to it.</summary>
	[Property] public string Outer { get; set; }
	/// <summary>particleinnerneardef, just ahead of the viewer.</summary>
	[Property] public string InnerNear { get; set; }
	/// <summary>particleinnerfardef, further ahead.</summary>
	[Property] public string InnerFar { get; set; }
	/// <summary>The map's renderamt over 100, which scales how many particles are made.</summary>
	[Property] public float Amount { get; set; } = 1;
	/// <summary>innerparticledist: this close to the volume the inner systems run too.</summary>
	[Property] public float InnerDistance { get; set; } = 180;

	[ConVar( "r_rainparticledensity", ConVarFlags.Saved, Min = 0, Max = 10, Help = "How many rain, ash and fog particles a map's precipitation makes. 1 is the game's own amount." )]
	public static float Density { get; set; } = 1;

	const float RayLength = 320;
	const float OuterDistance = 300;
	const float Height = 180;
	const float NearAhead = 32;
	const float FarAhead = 100;
	/// <summary>How often the volume is tested and the systems moved. Ours: the game tests on a short timer, not every frame.</summary>
	const float Interval = 0.1f;
	/// <summary>A released system makes no new particles; it is removed once those it made have had this long to fall.</summary>
	const float ReleaseTime = 10;

	public BBox Bounds => BBox.FromPositionAndSize( WorldPosition, Size );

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
		for ( var i = released.Count - 1; i >= 0; i-- )
		{
			if ( released[i].Effect.IsValid() && released[i].Since < ReleaseTime ) continue;
			released[i].Effect?.Destroy();
			released.RemoveAt( i );
		}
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
		var right = heading.Right;
		var bounds = Bounds;
		var nearest = float.MaxValue;
		foreach ( var direction in new[] { forward, (forward - right).Normal, (forward + right).Normal, Vector3.Up } )
			if ( PrecipitationVolumes.Enter( bounds, eye, direction, RayLength ) is { } distance )
				nearest = MathF.Min( nearest, distance );

		var above = Vector3.Up * Height;
		var density = Density * Amount;
		if ( bounds.Contains( eye ) || nearest < InnerDistance )
		{
			Run( ref outer, Outer, eye + above, density );
			Run( ref near, InnerNear, eye + forward * NearAhead + above, density );
			// A new far system starts as far ahead as the inner distance, then follows at its own distance.
			Run( ref far, InnerFar, eye + forward * (far.IsValid() ? FarAhead : InnerDistance) + above, density );
		}
		else if ( nearest < OuterDistance )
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

	/// <summary>Stops making particles and lets the ones already there fall.</summary>
	void Release( ref GameObject effect )
	{
		if ( effect.IsValid() )
		{
			foreach ( var emitter in effect.GetComponentsInChildren<ParticleEmitter>( true ) ) emitter.Enabled = false;
			released.Add( (effect, 0) );
		}
		effect = null;
	}

	static void Clear( ref GameObject effect )
	{
		effect?.Destroy();
		effect = null;
	}
}

/// <summary>func_precipitation_blocker: particle precipitation doesn't fall into it or below it.</summary>
[Category( "Source 1" )]
public sealed class MapPrecipitationBlocker : Component
{
	/// <summary>The volume, centred on this object.</summary>
	[Property] public Vector3 Size { get; set; }

	public BBox Bounds => BBox.FromPositionAndSize( WorldPosition, Size );

	protected override void OnEnabled() => PrecipitationVolumes.Add( this, Bounds, blocking: true );
	protected override void OnDisabled() => PrecipitationVolumes.Remove( this );
}

/// <summary>
/// The volumes that particle precipitation tests against, as CS:GO's ray trace environments: the precipitation volumes themselves
/// ("PRECIPITATION") and the blockers ("PRECIPITATIONBLOCKER"). Particles are made off the main thread too, so readers get a copy.
/// </summary>
internal static class PrecipitationVolumes
{
	static readonly List<(Component Owner, BBox Box, bool Blocking)> entries = [];
	static (Scene Scene, BBox Box)[] volumes = [];
	static (Scene Scene, BBox Box)[] blockers = [];

	public static void Add( Component owner, BBox box, bool blocking )
	{
		lock ( entries )
		{
			entries.RemoveAll( entry => entry.Owner == owner );
			entries.Add( (owner, box, blocking) );
			Publish();
		}
	}

	public static void Remove( Component owner )
	{
		lock ( entries )
		{
			entries.RemoveAll( entry => entry.Owner == owner );
			Publish();
		}
	}

	static void Publish()
	{
		volumes = entries.Where( entry => !entry.Blocking ).Select( entry => (entry.Owner.Scene, entry.Box) ).ToArray();
		blockers = entries.Where( entry => entry.Blocking ).Select( entry => (entry.Owner.Scene, entry.Box) ).ToArray();
	}

	/// <summary>How far along a ray from outside the box it enters it, within the given length.</summary>
	public static float? Enter( BBox box, Vector3 start, Vector3 direction, float length ) =>
		Slab( box, start, direction, out var near, out _, out _, out _ ) && near >= 0 && near <= length ? near : null;

	/// <summary>
	/// The first face of the scene's volumes or blockers that a ray meets, and that face's outward normal. A ray that starts inside a box
	/// meets the face it leaves by.
	/// </summary>
	public static bool Hit( Scene scene, bool blocking, Vector3 start, Vector3 direction, float length, out float distance, out Vector3 normal )
	{
		distance = float.MaxValue;
		normal = default;
		foreach ( var (owner, box) in blocking ? blockers : volumes )
		{
			if ( owner != scene || !Slab( box, start, direction, out var near, out var far, out var enterNormal, out var leaveNormal ) ) continue;
			var (at, face) = near >= 0 ? (near, enterNormal) : (far, leaveNormal);
			if ( at < 0 || at > length || at >= distance ) continue;
			distance = at;
			normal = face;
		}
		return distance <= length;
	}

	static bool Slab( BBox box, Vector3 start, Vector3 direction, out float near, out float far, out Vector3 enterNormal, out Vector3 leaveNormal )
	{
		near = float.MinValue;
		far = float.MaxValue;
		enterNormal = leaveNormal = default;
		ReadOnlySpan<float> origin = [start.x, start.y, start.z];
		ReadOnlySpan<float> step = [direction.x, direction.y, direction.z];
		ReadOnlySpan<float> mins = [box.Mins.x, box.Mins.y, box.Mins.z];
		ReadOnlySpan<float> maxs = [box.Maxs.x, box.Maxs.y, box.Maxs.z];
		for ( var axis = 0; axis < 3; axis++ )
		{
			if ( MathF.Abs( step[axis] ) < 1e-6f )
			{
				if ( origin[axis] < mins[axis] || origin[axis] > maxs[axis] ) return false;
				continue;
			}
			var t0 = (mins[axis] - origin[axis]) / step[axis];
			var t1 = (maxs[axis] - origin[axis]) / step[axis];
			var n0 = Axis( axis, -1 );
			var n1 = Axis( axis, 1 );
			if ( t0 > t1 ) (t0, t1, n0, n1) = (t1, t0, n1, n0);
			if ( t0 > near ) { near = t0; enterNormal = n0; }
			if ( t1 < far ) { far = t1; leaveNormal = n1; }
			if ( near > far ) return false;
		}
		return far >= 0;
	}

	static Vector3 Axis( int axis, float value ) => axis switch { 0 => new( value, 0, 0 ), 1 => new( 0, value, 0 ), _ => new( 0, 0, value ) };
}
