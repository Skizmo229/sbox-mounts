using System;

namespace Source1.Mcv;

/// <summary>Moves the bones of the wheels and links, on every machine.</summary>
public sealed partial class VehicleTracks
{
	/// <summary>Rate at which the drawn wheels follow the ground, per second. The Sandbox game's wheels use the same.</summary>
	const float WheelFollowRate = 30;

	/// <summary>Indices of the bones on one side of the model.</summary>
	/// <param name="Side">1 for left, or -1 for right.</param>
	/// <param name="Links">In the order in which the belt runs.</param>
	/// <param name="RestPins">Position of each link's pin in the model.</param>
	/// <param name="Pitch">Distance between pins, in inches.</param>
	sealed record SideBones( int Side, int[] RoadWheels, int Sprocket, int Idler, int[] Links, Vector3[] RestPins, float Pitch );

	/// <summary>The model that the fields below were made for.</summary>
	Model _model;
	Transform[] _boneTransforms = [];
	/// <summary>Empty for a model that lacks some of the bones.</summary>
	SideBones[] _sides = [];
	/// <summary>Smoothed copy of <see cref="_wheelOffsets"/>.</summary>
	float[] _drawnOffsets = [];
	/// <summary>Distance that each belt has run, in inches.</summary>
	readonly float[] _beltTravel = new float[2];

	/// <summary>Moves the bones for one frame.</summary>
	internal void Pose()
	{
		if ( Application.IsHeadless || !Renderer.IsValid() || !Renderer.SceneModel.IsValid() ) return;
		if ( Renderer.Model is not { IsError: false } model ) return;
		if ( _model != model || _drawnOffsets.Length != RoadWheels.Count * 2 ) FindBones( model );
		if ( _sides.Length == 0 ) return;

		var body = Renderer.WorldTransform;
		_boneTransforms[0] = body;
		for ( var i = 0; i < _drawnOffsets.Length && i < _wheelOffsets.Length; i++ )
			_drawnOffsets[i] += (_wheelOffsets[i] - _drawnOffsets[i]) * (1 - MathF.Exp( -WheelFollowRate * Time.Delta ));
		for ( var i = 0; i < 2; i++ )
		{
			var belt = _sides[i];
			var length = belt.Pitch * belt.Links.Length;
			_beltTravel[i] = (_beltTravel[i] + (i == 0 ? LeftSpeed : RightSpeed) * Time.Delta) % (length * SprocketTeeth * 100);
			PoseSide( belt, _beltTravel[i], body );
		}
		for ( var bone = 0; bone < _boneTransforms.Length; bone++ )
			Renderer.SceneModel.SetBoneWorldTransform( bone, _boneTransforms[bone] );
	}

	void FindBones( Model model )
	{
		_model = model;
		_drawnOffsets = new float[RoadWheels.Count * 2];
		_boneTransforms = new Transform[model.BoneCount];
		_sides = [];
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
			return new SideBones( side, wheels, Find( SprocketBone( side ) ), Find( IdlerBone( side ) ),
				links, rest, length / Math.Max( rest.Length, 1 ) );
		} ).ToArray();

		bool HasAllBones( SideBones belt ) => belt.Links.Length > 2
			&& belt.RoadWheels.Append( belt.Sprocket ).Append( IsIdlerSprung ? 0 : belt.Idler ).All( bone => bone >= 0 );
		if ( belts.All( HasAllBones ) ) _sides = belts;
	}

	/// <param name="run">Distance that the belt has run, in inches.</param>
	void PoseSide( SideBones belt, float run, Transform body )
	{
		void Roll( int bone, Vector3 left, float offset, float degrees ) =>
			_boneTransforms[bone] = body.ToWorld(
				new( new( left.x, left.y * belt.Side, left.z + offset ), Rotation.FromPitch( degrees % 360 ) ) );
		for ( var i = 0; i < belt.RoadWheels.Length; i++ )
			Roll( belt.RoadWheels[i], RoadWheels[i], _drawnOffsets[WheelIndex( belt.Side, i )], (run / RoadWheelRadius).RadianToDegree() );
		Roll( belt.Sprocket, Sprocket, 0, run / (belt.Pitch * SprocketTeeth) * 360 );
		if ( !IsIdlerSprung ) Roll( belt.Idler, Idler, 0, (run / IdlerRadius).RadianToDegree() );

		// All links look the same, so each only moves up to where the next one was and then starts over.
		var count = belt.Links.Length;
		Span<Vector3> pins = stackalloc Vector3[count];
		for ( var i = 0; i < count; i++ ) pins[i] = DeflectPin( belt, belt.RestPins[i] );
		var moved = run / belt.Pitch;
		moved -= MathF.Floor( moved );
		var pin = SampleBeltCurve( pins, 0, moved );
		var first = pin;
		for ( var i = 0; i < count; i++ )
		{
			var next = i + 1 < count ? SampleBeltCurve( pins, i + 1, moved ) : first;
			_boneTransforms[belt.Links[i]] = body.ToWorld( new( pin, PitchToward( next - pin ) ) );
			pin = next;
		}
	}

	/// <summary>A point between a pin and the next one on a Catmull-Rom curve through all pins.</summary>
	static Vector3 SampleBeltCurve( Span<Vector3> pins, int pin, float fraction )
	{
		var count = pins.Length;
		var before = pins[(pin + count - 1) % count];
		var from = pins[pin];
		var to = pins[(pin + 1) % count];
		var after = pins[(pin + 2) % count];
		var bend = (from - to) * 3 + after - before;
		return from + (to - before + (before * 2 - from * 5 + to * 4 - after + bend * fraction) * fraction) * (fraction / 2);
	}

	/// <summary>
	/// Moves a pin with the wheels. The lower run follows the road wheels. The upper run is only lifted by a wheel that reaches it.
	/// </summary>
	Vector3 DeflectPin( SideBones belt, Vector3 pin )
	{
		var offset = InterpolateWheelOffset( belt.Side, pin.x );
		if ( pin.z > RoadWheels[0].z )
		{
			var above = MathF.Max( 0, offset - ClearanceAboveWheels( pin ) );
			// Without an idler, all of the belt around the last road wheel follows that wheel.
			if ( IsIdlerSprung )
			{
				var ahead = (pin.x - RoadWheels[^1].x) / (RoadWheels[^2].x - RoadWheels[^1].x);
				offset = MathX.Lerp( InterpolateWheelOffset( belt.Side, RoadWheels[^1].x ), above, ahead.Clamp( 0, 1 ) );
			}
			else offset = above;
		}
		return pin.WithZ( pin.z + offset );
	}

	/// <summary>How far a wheel has to rise to touch the upper run at a pin, in inches.</summary>
	float ClearanceAboveWheels( Vector3 pin ) => MathF.Max( 0, pin.z - RoadWheels[0].z - RoadWheelRadius );

	/// <summary>Offset of the road wheels at a position along the vehicle. It fades to 0 toward the sprocket and the idler.</summary>
	float InterpolateWheelOffset( int side, float x )
	{
		float Offset( int wheel ) => _drawnOffsets[WheelIndex( side, wheel )];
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
