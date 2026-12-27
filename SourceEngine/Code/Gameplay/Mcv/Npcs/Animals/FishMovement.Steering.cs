using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

// Where a fish swims to.
partial class FishMovement
{
	/// <summary>Decides where to go and how fast.</summary>
	void ChooseCourse( Fish fish, float depth )
	{
		if ( _sincePeopleScan > PeopleScanInterval )
		{
			_sincePeopleScan = 0;
			ScanForPeople();
		}
		if ( _nextSideChange <= 0 )
		{
			_nextSideChange = Game.Random.Float( 10, 30 );
			_preferredSide = Game.Random.Int( 0, 1 ) == 0 ? 1 : -1;
		}
		if ( _nextWanderYaw <= 0 )
		{
			_nextWanderYaw = Game.Random.Float( 3, 9 );
			_wanderYaw = _yaw + Game.Random.Float( -110, 110 );
		}
		if ( _nextRestChange <= 0 )
		{
			_isResting = !_isResting;
			_nextRestChange = _isResting ? Game.Random.Float( 2, 8 ) : Game.Random.Float( 5, 15 );
			_calmSpeed = _isResting ? 0 : fish.SwimSpeed * Game.Random.Float( 0.6f, 1.2f );
			if ( !_isResting ) _targetHeight = WorldPosition.z + Game.Random.Float( -40, 40 );
		}
		var panic = _fearEnds > 0;
		_targetSpeed = panic ? fish.PanicSpeed * Math.Clamp( _fearEnds / 2 + 0.4f, 0.5f, 1 )
			: _nearestPerson.IsValid() ? fish.SwimSpeed * 1.2f
			: _calmSpeed;

		UpdateTargetHeight( fish, depth );
		var direction = ComputeDesiredDirection( fish, panic );
		_targetYaw = direction.LengthSquared > 0.0001f
			? FindOpenYaw( MathF.Atan2( direction.y, direction.x ).RadianToDegree(), panic ? PanicLookAhead : CalmLookAhead )
			: _yaw;
		// It slows down for a wall that it still faces.
		_targetSpeed *= Math.Clamp( MeasureOpenDistance( _yaw, 30 ) / 30, 0.3f, 1 );
	}

	/// <summary>Keeps the height that the fish wants between the bottom and the surface.</summary>
	void UpdateTargetHeight( Fish fish, float depth )
	{
		var maxHeight = WorldPosition.z + Math.Min( depth, 512 ) - fish.BodyBounds.Maxs.z - SurfaceClearance;
		var bottom = TraceObstacle( WorldPosition, WorldPosition + Vector3.Down * 64 );
		var minHeight = bottom.Hit
			? (bottom.StartedSolid ? WorldPosition.z : bottom.EndPosition.z - ProbeRadius) - fish.BodyBounds.Mins.z + BottomClearance
			: WorldPosition.z - 64;
		// In water too shallow for both clearances, it keeps to the middle.
		_targetHeight = minHeight > maxHeight ? (minHeight + maxHeight) * 0.5f : Math.Clamp( _targetHeight, minHeight, maxHeight );
	}

	/// <summary>The direction that the fish would take if nothing were in the way. Its length has no meaning.</summary>
	Vector3 ComputeDesiredDirection( Fish fish, bool panic )
	{
		var direction = Rotation.FromYaw( _yaw ).Forward * 0.6f;
		if ( panic ) direction += GetDirectionAwayFrom( _dangerPosition ) * 2;
		else direction += Rotation.FromYaw( _wanderYaw ).Forward;
		if ( _nearestPerson.IsValid() ) direction += GetDirectionAwayFrom( _nearestPerson.WorldPosition ) * 2;

		// The farther it has strayed, the harder it is drawn back.
		var toHome = (_home - WorldPosition).WithZ( 0 );
		var strayFraction = toHome.Length / Math.Max( fish.WanderRadius, 1 );
		if ( strayFraction > 0.5f ) direction += toHome.Normal * strayFraction * strayFraction * 1.5f;

		// The nearer another fish is, the more it draws this one, but not in a panic.
		foreach ( var other in Scene.GetAllComponents<Fish>() )
		{
			if ( other == fish || other.Health <= 0 ) continue;
			var distance = other.WorldPosition.Distance( WorldPosition );
			if ( distance > ShoalDistance ) continue;
			direction -= GetDirectionAwayFrom( other.WorldPosition )
				* (distance < CrowdDistance ? -1.2f : panic ? 0 : 0.4f * (1 - distance / ShoalDistance));
		}
		return direction;
	}

	/// <summary>Horizontal and of length 1.</summary>
	Vector3 GetDirectionAwayFrom( Vector3 position ) => (WorldPosition - position).WithZ( 0 ).Normal;

	/// <summary>
	/// The yaw with the best mix of open water ahead and a small detour from the wanted one, or the wanted one if its way is open.
	/// </summary>
	float FindOpenYaw( float wantedYaw, float lookAhead )
	{
		var openDistance = MeasureOpenDistance( wantedYaw, lookAhead );
		if ( openDistance >= lookAhead ) return wantedYaw;
		var (bestYaw, bestScore) = (wantedYaw, openDistance / lookAhead);
		foreach ( var turn in DetourAngles )
		{
			var yaw = wantedYaw + turn * _preferredSide;
			var score = MeasureOpenDistance( yaw, lookAhead ) / lookAhead
				- MathF.Abs( turn ) / 450 - MathF.Abs( MathX.DeltaDegrees( _yaw, yaw ) ) / 700;
			if ( score > bestScore ) (bestYaw, bestScore) = (yaw, score);
		}
		return bestYaw;
	}

	/// <summary>How far the water goes on in a direction before a wall or the shore, up to <paramref name="lookAhead"/> inches.</summary>
	float MeasureOpenDistance( float yaw, float lookAhead )
	{
		var direction = Rotation.FromYaw( yaw ).Forward;
		var hit = TraceObstacle( WorldPosition, WorldPosition + direction * lookAhead );
		var openDistance = !hit.Hit || hit.StartedSolid ? lookAhead : hit.Distance;
		// A shore need not have a wall, so this also looks for the end of the water at three points on the way.
		for ( var i = 1; i <= 3; i++ )
			if ( !WaterQuery.IsInWater( Scene, WorldPosition + direction * (openDistance * i / 3) ) ) return openDistance * (i - 1) / 3;
		return openDistance;
	}

	/// <summary>Finds the nearest person, and flees if they hurry past close by.</summary>
	void ScanForPeople()
	{
		_nearestPerson = Characters.FindNearest( Scene, WorldPosition, ShyDistance, person => person.GetComponent<Fish>() is null );
		if ( !_nearestPerson.IsValid() || BaseNpc.GetVelocity( _nearestPerson ).Length < StartleSpeed ) return;
		var bounds = _nearestPerson.GetBounds();
		if ( bounds.ClosestPoint( WorldPosition ).Distance( WorldPosition ) < StartleDistance ) Frighten( _nearestPerson.WorldPosition );
	}
}
