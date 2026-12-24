using System;

namespace Source1.Mcv;

/// <summary>
/// Puts one of the game's soldiers in the pose of the body that a player has in the Sandbox game, bone by bone. Every hold, seat and
/// stumble of theirs then works for the soldier too. The soldier is taller and longer in the arm, so they're brought to the player's
/// size, and their hands and feet are taken to where the player's are.
/// </summary>
internal sealed class SoldierPose
{
	const string Prefix = "ValveBiped.Bip01_";
	/// <summary>How much of a hand's twist the end of the sleeve takes, as measured in the game's own clips.</summary>
	const float SleeveTwist = 0.6f;
	static readonly Dictionary<(Model Body, Model Soldier), SoldierPose> _known = [];

	/// <summary>A bone of the soldier's: the one it hangs from, the player's bone that turns it, and the turn that takes that bone's to its own.</summary>
	record struct Joint( int Parent, Vector3 Offset, Rotation Turn, int Driver, Rotation Carry );

	/// <summary>An arm or a leg: its three joints, the player's middle one and last, and where the last goes from the player's.</summary>
	readonly record struct Limb( int Upper, int Lower, int End, int Elbow, int Tip, Vector3 Reach, Vector3 Grip );

	readonly Joint[] _joints;
	readonly int[] _order;
	readonly Limb[] _limbs;
	readonly (int Bone, int Arm, int Hand, Rotation Sleeve, Rotation Palm, Vector3 Axis)[] _wrists;
	readonly int _hips;
	readonly Vector3 _hipOffset;
	readonly float _size;
	readonly Rotation[] _turns;
	readonly Vector3[] _places;

	/// <summary>The pose for a pair of models, or null when the player's body isn't built like a person's.</summary>
	internal static SoldierPose Of( Model body, Model soldier )
	{
		if ( body is null || soldier is null ) return null;
		if ( _known.TryGetValue( (body, soldier), out var pose ) ) return pose;
		try { pose = new( body, soldier ); }
		catch ( KeyNotFoundException ) { pose = null; }
		return _known[(body, soldier)] = pose;
	}

	SoldierPose( Model body, Model soldier )
	{
		var theirs = body.Bones.AllBones.ToDictionary( bone => bone.Name );
		var bones = soldier.Bones.AllBones.ToArray();
		var own = bones.ToDictionary( bone => bone.Name );
		Transform Rest( string name ) => own[Prefix + name].LocalTransform;
		Transform Their( string name ) => theirs[name].LocalTransform;

		_size = Their( "head" ).Position.z / Rest( "Head1" ).Position.z;
		_turns = new Rotation[bones.Length];
		_places = new Vector3[bones.Length];

		// What each of the soldier's bones follows, and how much it has to turn from its own rest to point the way the player's does.
		var drivers = new Dictionary<string, (string Bone, Rotation Align)>();
		void Follow( string name, string bone, Rotation? align = null ) => drivers[Prefix + name] = (bone, align ?? Rotation.Identity);
		Rotation Along( string from, string to, string bone, string next, Rotation? first = null )
		{
			var turn = first ?? Rotation.Identity;
			return Rotation.FromToRotation( turn * (Rest( to ).Position - Rest( from ).Position).Normal, (Their( next ).Position - Their( bone ).Position).Normal ) * turn;
		}

		Follow( "Pelvis", "pelvis" );
		Follow( "Spine", "spine_0" );
		Follow( "Spine1", "spine_1" );
		Follow( "Spine2", "spine_2" );
		Follow( "Spine4", "spine_2" );
		Follow( "Neck1", "neck_0" );
		Follow( "Head1", "head" );
		var limbs = new List<Limb>();
		foreach ( var side in "LR" )
		{
			Follow( $"{side}_Clavicle", $"clavicle_{side}", Along( $"{side}_Clavicle", $"{side}_UpperArm", $"clavicle_{side}", $"arm_upper_{side}" ) );
			Follow( $"{side}_UpperArm", $"arm_upper_{side}", Along( $"{side}_UpperArm", $"{side}_Forearm", $"arm_upper_{side}", $"arm_lower_{side}" ) );
			Follow( $"{side}_Forearm", $"arm_lower_{side}", Along( $"{side}_Forearm", $"{side}_Hand", $"arm_lower_{side}", $"hand_{side}" ) );
			Follow( $"{side}_Thigh", $"leg_upper_{side}", Along( $"{side}_Thigh", $"{side}_Calf", $"leg_upper_{side}", $"leg_lower_{side}" ) );
			Follow( $"{side}_Calf", $"leg_lower_{side}", Along( $"{side}_Calf", $"{side}_Foot", $"leg_lower_{side}", $"ankle_{side}" ) );
			// Both stand flat on their feet at rest.
			Follow( $"{side}_Foot", $"ankle_{side}" );
			Follow( $"{side}_Toe0", $"ball_{side}" );

			// A citizen has four fingers on a hand, and the soldier's last one does as the one beside it.
			string[] fingers = ["thumb", "index", "middle", "ring", theirs.ContainsKey( $"finger_pinky_0_{side}" ) ? "pinky" : "ring"];
			// The fingers curl about the palm, which one holds out differently from the other.
			var palm = Palm( Their( $"hand_{side}" ), Their( $"finger_index_0_{side}" ), Their( $"finger_{fingers[4]}_0_{side}" ) )
				* Palm( Rest( $"{side}_Hand" ), Rest( $"{side}_Finger1" ), Rest( $"{side}_Finger{(fingers[4] == "ring" ? 3 : 4)}" ) ).Inverse;
			Follow( $"{side}_Hand", $"hand_{side}", palm );
			for ( var finger = 0; finger < fingers.Length; finger++ )
			{
				var align = palm;
				for ( var joint = 0; joint < 3; joint++ )
				{
					string Name( int at ) => $"{side}_Finger{finger}{(at == 0 ? "" : at.ToString())}";
					string Bone( int at ) => $"finger_{fingers[finger]}_{at}_{side}";
					if ( joint < 2 ) align = Along( Name( joint ), Name( joint + 1 ), Bone( joint ), Bone( joint + 1 ), palm );
					Follow( Name( joint ), Bone( joint ), align );
				}
			}

			int Own( string name ) => own[Prefix + name].Index;
			// Something held sits between the wrist and the knuckles, so that spot is what has to agree.
			var hold = Their( $"hand_{side}" ).PointToLocal( Vector3.Lerp( Their( $"hand_{side}" ).Position, Their( $"finger_middle_0_{side}" ).Position, 0.5f ) );
			var grip = Rest( $"{side}_Hand" ).PointToLocal( Vector3.Lerp( Rest( $"{side}_Hand" ).Position, Rest( $"{side}_Finger2" ).Position, 0.5f ) ) * _size;
			limbs.Add( new( Own( $"{side}_UpperArm" ), Own( $"{side}_Forearm" ), Own( $"{side}_Hand" ), theirs[$"arm_lower_{side}"].Index, theirs[$"hand_{side}"].Index, hold, grip ) );
			// Boots have thicker soles than bare feet.
			var sole = Vector3.Up * (Rest( $"{side}_Foot" ).Position.z * _size - Their( $"ankle_{side}" ).Position.z);
			limbs.Add( new( Own( $"{side}_Thigh" ), Own( $"{side}_Calf" ), Own( $"{side}_Foot" ), theirs[$"leg_lower_{side}"].Index, theirs[$"ankle_{side}"].Index, Their( $"ankle_{side}" ).Rotation.Inverse * sole, Vector3.Zero ) );
		}
		_limbs = [.. limbs];

		_hips = theirs["pelvis"].Index;
		_hipOffset = Their( "pelvis" ).Rotation.Inverse * (Rest( "Pelvis" ).Position * _size - Their( "pelvis" ).Position);

		_joints = new Joint[bones.Length];
		foreach ( var bone in bones )
		{
			var rest = bone.LocalTransform;
			// The head's second bone hangs from the hips in the files, where the game's own clips move it along.
			var parent = bone.Name == "head_0" ? own[Prefix + "Head1"] : bone.Parent ?? (bone.Name == Prefix + "Pelvis" ? null : own[Prefix + "Pelvis"]);
			var hang = parent?.LocalTransform ?? global::Transform.Zero;
			var driver = drivers.TryGetValue( bone.Name, out var follow ) ? theirs[follow.Bone] : null;
			_joints[bone.Index] = new( parent?.Index ?? -1, hang.PointToLocal( rest.Position ) * _size, hang.Rotation.Inverse * rest.Rotation,
				driver?.Index ?? -1, driver is null ? Rotation.Identity : driver.LocalTransform.Rotation.Inverse * follow.Align * rest.Rotation );
		}

		// Parents go first.
		int Depth( int bone ) => _joints[bone].Parent is >= 0 and var parent ? Depth( parent ) + 1 : 0;
		_order = [.. Enumerable.Range( 0, bones.Length ).OrderBy( Depth )];

		_wrists = [.. "LR".Where( side => own.ContainsKey( $"{Prefix}{side}_Wrist" ) ).Select( side =>
		{
			Transform arm = Rest( $"{side}_Forearm" ), hand = Rest( $"{side}_Hand" ), wrist = Rest( $"{side}_Wrist" );
			return (own[$"{Prefix}{side}_Wrist"].Index, own[$"{Prefix}{side}_Forearm"].Index, own[$"{Prefix}{side}_Hand"].Index, arm.Rotation.Inverse * wrist.Rotation,
				arm.Rotation.Inverse * hand.Rotation, arm.PointToLocal( hand.Position ).Normal);
		} )];
	}

	static Rotation Palm( Transform wrist, Transform index, Transform pinky )
	{
		var first = index.Position - wrist.Position;
		var last = pinky.Position - wrist.Position;
		return Rotation.LookAt( first + last, first.Cross( last ) );
	}

	/// <summary>Works out where every bone of the soldier's goes.</summary>
	/// <param name="body">The player's bones in the world.</param>
	/// <param name="scale">How much bigger than usual the player is.</param>
	/// <param name="soldier">The soldier's, to fill in.</param>
	internal void Solve( ReadOnlySpan<Transform> body, float scale, Span<Transform> soldier )
	{
		foreach ( var bone in _order )
		{
			var joint = _joints[bone];
			_turns[bone] = joint.Driver >= 0 ? body[joint.Driver].Rotation * joint.Carry : _turns[joint.Parent] * joint.Turn;
			_places[bone] = joint.Parent >= 0 ? _places[joint.Parent] + _turns[joint.Parent] * joint.Offset * scale : body[_hips].Position + body[_hips].Rotation * _hipOffset * scale;
		}

		foreach ( var limb in _limbs )
		{
			var from = _places[limb.Upper];
			var tip = body[limb.Tip];
			var target = tip.Position + tip.Rotation * limb.Reach * scale - _turns[limb.End] * limb.Grip * scale;
			float upper = _joints[limb.Lower].Offset.Length * scale, lower = _joints[limb.End].Offset.Length * scale;
			var reach = target - from;
			var distance = Math.Clamp( reach.Length, Math.Abs( upper - lower ) + 0.01f, upper + lower - 0.01f );
			var way = reach.Normal;
			// The elbow or knee bends to the side that the player's does.
			var bend = body[limb.Elbow].Position - from;
			bend = (bend - way * bend.Dot( way )).Normal;
			var along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
			var middle = from + way * along + bend * MathF.Sqrt( Math.Max( upper * upper - along * along, 0 ) );
			Point( limb.Upper, limb.Lower, middle - from );
			_places[limb.Lower] = middle;
			var end = from + way * distance;
			Point( limb.Lower, limb.End, end - middle );
			_places[limb.End] = end;
		}

		// What hangs from an arm or a leg goes where that went.
		foreach ( var bone in _order )
		{
			var joint = _joints[bone];
			if ( joint.Parent < 0 || IsLimb( bone ) ) continue;
			if ( joint.Driver < 0 ) _turns[bone] = _turns[joint.Parent] * joint.Turn;
			_places[bone] = _places[joint.Parent] + _turns[joint.Parent] * joint.Offset * scale;
		}

		// The end of the sleeve turns part of the way with the hand, about the arm.
		foreach ( var (bone, arm, hand, sleeve, palm, axis) in _wrists )
		{
			var turned = _turns[arm].Inverse * _turns[hand] * palm.Inverse;
			var twist = new Vector3( turned.x, turned.y, turned.z ).Dot( axis );
			_turns[bone] = _turns[arm] * Rotation.FromAxis( axis, 2 * MathF.Atan( twist / turned.w ).RadianToDegree() * SleeveTwist ) * sleeve;
		}

		for ( var bone = 0; bone < soldier.Length; bone++ ) soldier[bone] = new( _places[bone], _turns[bone], _size * scale );
	}

	bool IsLimb( int bone )
	{
		foreach ( var limb in _limbs )
			if ( bone == limb.Lower || bone == limb.End ) return true;
		return false;
	}

	void Point( int bone, int next, Vector3 way ) =>
		_turns[bone] = Rotation.FromToRotation( (_turns[bone] * _joints[next].Offset).Normal, way.Normal ) * _turns[bone];
}
