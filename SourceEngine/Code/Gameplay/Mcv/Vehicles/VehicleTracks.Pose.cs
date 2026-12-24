using System;

namespace Source1.Mcv;

/// <summary>Moves what can be seen of a tracked vehicle's wheels and belts.</summary>
public sealed partial class VehicleTracks
{
	/// <summary>How fast the drawn wheels follow the ground, as those of the Sandbox game do.</summary>
	const float Rate = 30;

	/// <summary>The bones of one side of the model.</summary>
	/// <param name="Side">1 for the left side, or -1 for the right one.</param>
	/// <param name="Wheels">Numbers of the road wheels' bones.</param>
	/// <param name="Sprocket">Number of the sprocket's bone.</param>
	/// <param name="Idler">Number of the idler's bone.</param>
	/// <param name="Links">Numbers of the bones of the belt's links, in the order that the belt runs.</param>
	/// <param name="Rest">Where the pin of each link is at rest.</param>
	/// <param name="Pitch">Distance from one pin to the next in inches.</param>
	sealed record Belt( int Side, int[] Wheels, int Sprocket, int Idler, int[] Links, Vector3[] Rest, float Pitch );

	/// <summary>The model that everything below is for.</summary>
	Model _model;
	/// <summary>Where every bone of the model goes.</summary>
	Transform[] _pose = [];
	/// <summary>The bones of both sides, or none for a model that lacks some.</summary>
	Belt[] _belts = [];
	/// <summary>How far up each road wheel is drawn, in inches: all left ones, and then all right ones.</summary>
	float[] _drawn = [];
	/// <summary>How far each belt has run, in inches.</summary>
	readonly float[] _run = new float[2];

	/// <summary>Moves the wheels and links for one frame.</summary>
	internal void Pose()
	{
		if ( Application.IsHeadless || !Belts.IsValid() || !Belts.SceneModel.IsValid() ) return;
		if ( Belts.Model is not { IsError: false } model ) return;
		if ( _model != model || _drawn.Length != RoadWheels.Count * 2 ) Prepare( model );
		if ( _belts.Length == 0 ) return;

		var body = Belts.WorldTransform;
		_pose[0] = body;
		for ( var i = 0; i < _drawn.Length && i < _offset.Length; i++ )
			_drawn[i] += (_offset[i] - _drawn[i]) * (1 - MathF.Exp( -Rate * Time.Delta ));
		for ( var i = 0; i < 2; i++ )
		{
			var belt = _belts[i];
			var length = belt.Pitch * belt.Links.Length;
			_run[i] = (_run[i] + (i == 0 ? LeftSpeed : RightSpeed) * Time.Delta) % (length * SprocketTeeth * 100);
			Pose( belt, _run[i], body );
		}
		for ( var bone = 0; bone < _pose.Length; bone++ ) Belts.SceneModel.SetBoneWorldTransform( bone, _pose[bone] );
	}

	/// <summary>Finds the bones of a new model.</summary>
	void Prepare( Model model )
	{
		_model = model;
		_drawn = new float[RoadWheels.Count * 2];
		_pose = new Transform[model.BoneCount];
		_belts = [];
		int Find( string name ) => model.Bones.HasBone( name ) ? model.Bones.GetBone( name ).Index : -1;
		var belts = new[] { 1, -1 }.Select( side =>
		{
			var wheels = Enumerable.Range( 0, RoadWheels.Count ).Select( i => Find( RoadWheelBone( side, i ) ) ).ToArray();
			var links = Enumerable.Range( 0, model.BoneCount )
				.Select( i => Find( LinkBone( side, i ) ) )
				.TakeWhile( bone => bone >= 0 )
				.ToArray();
			var rest = links.Select( ( _, i ) => model.Bones.GetBone( LinkBone( side, i ) ).LocalTransform.Position ).ToArray();
			var length = Enumerable.Range( 0, rest.Length ).Sum( i => rest[i].Distance( rest[(i + 1) % rest.Length] ) );
			return new Belt( side, wheels, Find( SprocketBone( side ) ), Find( IdlerBone( side ) ),
				links, rest, length / Math.Max( rest.Length, 1 ) );
		} ).ToArray();

		bool HasAllBones( Belt belt ) => belt.Links.Length > 2
			&& belt.Wheels.Append( belt.Sprocket ).Append( IsIdlerSprung ? 0 : belt.Idler ).All( bone => bone >= 0 );
		if ( belts.All( HasAllBones ) ) _belts = belts;
	}

	/// <summary>Moves the wheels and links of one side.</summary>
	/// <param name="belt">The bones of that side.</param>
	/// <param name="run">How far its belt has run, in inches.</param>
	/// <param name="body">Where the vehicle is.</param>
	void Pose( Belt belt, float run, Transform body )
	{
		void Roll( int bone, Vector3 left, float offset, float degrees ) =>
			_pose[bone] = body.ToWorld( new( new( left.x, left.y * belt.Side, left.z + offset ), Rotation.FromPitch( degrees % 360 ) ) );
		for ( var i = 0; i < belt.Wheels.Length; i++ )
			Roll( belt.Wheels[i], RoadWheels[i], _drawn[Index( belt.Side, i )], (run / RoadWheelRadius).RadianToDegree() );
		Roll( belt.Sprocket, Sprocket, 0, run / (belt.Pitch * SprocketTeeth) * 360 );
		if ( !IsIdlerSprung ) Roll( belt.Idler, Idler, 0, (run / IdlerRadius).RadianToDegree() );

		// All links are the same, so each only ever moves to where the next one was, and then starts over.
		var count = belt.Links.Length;
		Span<Vector3> pins = stackalloc Vector3[count];
		for ( var i = 0; i < count; i++ ) pins[i] = Bend( belt, belt.Rest[i] );
		var moved = run / belt.Pitch;
		moved -= MathF.Floor( moved );
		var pin = Along( pins, 0, moved );
		var first = pin;
		for ( var i = 0; i < count; i++ )
		{
			var next = i + 1 < count ? Along( pins, i + 1, moved ) : first;
			_pose[belt.Links[i]] = body.ToWorld( new( pin, Facing( next - pin ) ) );
			pin = next;
		}
	}

	/// <summary>A point that is a share of the way from a pin to the next one, on a curve through all pins.</summary>
	static Vector3 Along( Span<Vector3> pins, int pin, float share )
	{
		var count = pins.Length;
		var before = pins[(pin + count - 1) % count];
		var from = pins[pin];
		var to = pins[(pin + 1) % count];
		var after = pins[(pin + 2) % count];
		// The curve starts out along the way from the pin before to the next one, and ends along that from this pin to the one after.
		var bend = (from - to) * 3 + after - before;
		return from + (to - before + (before * 2 - from * 5 + to * 4 - after + bend * share) * share) * (share / 2);
	}

	/// <summary>
	/// Where a pin is once the wheels have moved. The belt lies under the wheels and goes up and down with them. Its upper half hangs over
	/// the wheels, and is lifted by one that comes up that far.
	/// </summary>
	Vector3 Bend( Belt belt, Vector3 pin )
	{
		var offset = OffsetAt( belt.Side, pin.x );
		if ( pin.z > RoadWheels[0].z )
		{
			var above = MathF.Max( 0, offset - Slack( pin ) );
			// All of the belt around the last road wheel goes up and down with that wheel, for a belt without an idler of its own.
			if ( IsIdlerSprung )
			{
				var ahead = (pin.x - RoadWheels[^1].x) / (RoadWheels[^2].x - RoadWheels[^1].x);
				offset = MathX.Lerp( OffsetAt( belt.Side, RoadWheels[^1].x ), above, ahead.Clamp( 0, 1 ) );
			}
			else offset = above;
		}
		return pin.WithZ( pin.z + offset );
	}

	/// <summary>How far up a wheel has to come to touch the upper half of the belt at a pin, in inches.</summary>
	float Slack( Vector3 pin ) => MathF.Max( 0, pin.z - RoadWheels[0].z - RoadWheelRadius );

	/// <summary>
	/// How far up the road wheels are at some place along a side, in inches. Past the first and last of them this comes down to nothing
	/// where the belt goes around a wheel that is fixed.
	/// </summary>
	float OffsetAt( int side, float x )
	{
		float Offset( int wheel ) => _drawn[Index( side, wheel )];
		var last = RoadWheels.Count - 1;
		if ( x >= RoadWheels[0].x )
		{
			var ahead = (x - RoadWheels[0].x) / (MathF.Max( Sprocket.x, Idler.x ) - RoadWheels[0].x);
			return Offset( 0 ) * (1 - ahead).Clamp( 0, 1 );
		}
		if ( x <= RoadWheels[last].x )
		{
			if ( IsIdlerSprung ) return Offset( last );
			var behind = (RoadWheels[last].x - x) / (RoadWheels[last].x - MathF.Min( Sprocket.x, Idler.x ));
			return Offset( last ) * (1 - behind).Clamp( 0, 1 );
		}
		var i = 0;
		while ( RoadWheels[i + 1].x > x ) i++;
		return MathX.Lerp( Offset( i + 1 ), Offset( i ), (x - RoadWheels[i + 1].x) / (RoadWheels[i].x - RoadWheels[i + 1].x) );
	}
}

/// <summary>
/// Puts every link and wheel of tracked vehicles where it belongs, after the engine has put the model together and before it is drawn.
/// </summary>
public sealed class VehicleTrackPoses : GameObjectSystem<VehicleTrackPoses>
{
	public VehicleTrackPoses( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 100, Pose, nameof( VehicleTrackPoses ) );

	void Pose()
	{
		foreach ( var tracks in Scene.GetAll<VehicleTracks>() ) tracks.Pose();
	}
}
