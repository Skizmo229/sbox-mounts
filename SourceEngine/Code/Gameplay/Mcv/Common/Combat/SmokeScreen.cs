using System;

namespace Source1.Mcv;

/// <summary>
/// A round cloud that soldiers and zombies can't see through. As in the game, two people are hidden from each other when the line between
/// them goes through too much smoke, in all clouds together, or when one of them is in a cloud's core and the other isn't close. Exists
/// only on the host, which runs all NPCs. Distances are in inches.
/// </summary>
[Hide]
public sealed class SmokeScreen : Component
{
	/// <summary>Above the object, because the cloud stands on the ground.</summary>
	const float CenterHeight = 60;
	/// <summary>The core goes out to 85% of the radius.</summary>
	const float CoreRadiusFractionSquared = 0.7225f;
	/// <summary>From how near someone in the core is still seen.</summary>
	const float CoreVisibilityRange = 48;
	const float MaxSeeThroughDepth = 116.2f;

	internal float Radius { get; set; }
	/// <summary>Seconds until the object is destroyed, or 0 if something else does that, as for a smoke grenade.</summary>
	internal float Lifetime { get; set; }
	TimeSince _sinceCreated;
	protected override void OnStart() => _sinceCreated = 0;

	protected override void OnFixedUpdate()
	{
		if ( Lifetime > 0 && _sinceCreated > Lifetime ) GameObject.Destroy();
	}

	internal static void Spawn( Vector3 position, float radius, float lifetime )
	{
		if ( !Networking.IsHost ) return;
		var go = new GameObject( true, "Smoke screen" );
		go.NetworkMode = NetworkMode.Never;
		go.Flags |= GameObjectFlags.NotSaved;
		go.WorldPosition = position;
		var screen = go.AddComponent<SmokeScreen>();
		(screen.Radius, screen.Lifetime) = (radius, lifetime);
	}

	internal static bool BlocksSight( Scene scene, Vector3 from, Vector3 to )
	{
		var smokeDepth = 0f;
		foreach ( var screen in scene.GetAllComponents<SmokeScreen>() )
		{
			smokeDepth += screen.MeasureSmokeDepth( from, to );
			if ( smokeDepth > MaxSeeThroughDepth ) return true;
		}
		return false;
	}

	/// <summary>How much of this cloud is between two points, or infinite if one is in its core and the other isn't close.</summary>
	float MeasureSmokeDepth( Vector3 from, Vector3 to )
	{
		var center = WorldPosition + Vector3.Up * CenterHeight;
		var radiusSquared = Radius * Radius;
		var coreRadiusSquared = radiusSquared * CoreRadiusFractionSquared;
		if ( from.DistanceSquared( center ) < coreRadiusSquared || to.DistanceSquared( center ) < coreRadiusSquared )
			return from.Distance( to ) is var distance && distance > CoreVisibilityRange ? float.PositiveInfinity : distance;
		// The chord through the sphere, by how close the line comes to the center.
		var line = to - from;
		var nearestFraction = line.LengthSquared > 0 ? Math.Clamp( (center - from).Dot( line ) / line.LengthSquared, 0, 1 ) : 0;
		var centerDistanceSquared = (from + line * nearestFraction).DistanceSquared( center );
		return centerDistanceSquared < radiusSquared ? 2 * MathF.Sqrt( radiusSquared - centerDistanceSquared ) : 0;
	}
}
