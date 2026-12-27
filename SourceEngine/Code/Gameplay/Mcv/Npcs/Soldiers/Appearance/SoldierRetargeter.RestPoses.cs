namespace Source1.Mcv;

partial class SoldierRetargeter
{
	/// <summary>Compares the two bodies by their bones at rest.</summary>
	sealed class RestPoses
	{
		/// <param name="Align">Makes the rest pose of the bone that follows point the way of this one's.</param>
		readonly record struct FollowedBone( string Name, Rotation Align );

		const string Sides = "LR";

		readonly Dictionary<string, BoneCollection.Bone> _playerBones;
		readonly Dictionary<string, BoneCollection.Bone> _soldierBones;
		readonly BoneCollection.Bone[] _soldierBonesByIndex;
		/// <summary>The player's bone that each of the soldier's follows, by the name of the soldier's.</summary>
		readonly Dictionary<string, FollowedBone> _boneMap = new();

		/// <summary>The player's size divided by the soldier's, by the height of the head.</summary>
		internal float SizeRatio { get; }
		internal int BoneCount => _soldierBonesByIndex.Length;

		internal RestPoses( Model body, Model soldier )
		{
			_playerBones = body.Bones.AllBones.ToDictionary( bone => bone.Name );
			_soldierBonesByIndex = soldier.Bones.AllBones.ToArray();
			_soldierBones = _soldierBonesByIndex.ToDictionary( bone => bone.Name );
			SizeRatio = PlayerRest( "head" ).Position.z / SoldierRest( "Head1" ).Position.z;

			MapBone( "Pelvis", "pelvis" );
			MapBone( "Spine", "spine_0" );
			MapBone( "Spine1", "spine_1" );
			MapBone( "Spine2", "spine_2" );
			MapBone( "Spine4", "spine_2" );
			MapBone( "Neck1", "neck_0" );
			MapBone( "Head1", "head" );
			foreach ( var side in Sides )
			{
				MapLimbs( side );
				MapHand( side );
			}
		}

		Transform SoldierRest( string name ) => _soldierBones[BonePrefix + name].LocalTransform;
		Transform PlayerRest( string name ) => _playerBones[name].LocalTransform;
		int SoldierBoneIndex( string name ) => _soldierBones[BonePrefix + name].Index;

		void MapBone( string soldierBone, string playerBone, Rotation? align = null ) =>
			_boneMap[BonePrefix + soldierBone] = new( playerBone, align ?? Rotation.Identity );

		/// <summary>
		/// The rotation that makes the line between two of the soldier's bones parallel to the line between two of the player's.
		/// </summary>
		/// <param name="initialRotation">Applied before that, and part of the result.</param>
		Rotation AlignSegment( string soldierFrom, string soldierTo, string playerFrom, string playerTo, Rotation? initialRotation = null )
		{
			var initial = initialRotation ?? Rotation.Identity;
			var soldierLine = initial * (SoldierRest( soldierTo ).Position - SoldierRest( soldierFrom ).Position).Normal;
			var playerLine = (PlayerRest( playerTo ).Position - PlayerRest( playerFrom ).Position).Normal;
			return Rotation.FromToRotation( soldierLine, playerLine ) * initial;
		}

		void MapLimbs( char side )
		{
			MapBone( $"{side}_Clavicle", $"clavicle_{side}",
				AlignSegment( $"{side}_Clavicle", $"{side}_UpperArm", $"clavicle_{side}", $"arm_upper_{side}" ) );
			MapBone( $"{side}_UpperArm", $"arm_upper_{side}",
				AlignSegment( $"{side}_UpperArm", $"{side}_Forearm", $"arm_upper_{side}", $"arm_lower_{side}" ) );
			MapBone( $"{side}_Forearm", $"arm_lower_{side}",
				AlignSegment( $"{side}_Forearm", $"{side}_Hand", $"arm_lower_{side}", $"hand_{side}" ) );
			MapBone( $"{side}_Thigh", $"leg_upper_{side}",
				AlignSegment( $"{side}_Thigh", $"{side}_Calf", $"leg_upper_{side}", $"leg_lower_{side}" ) );
			MapBone( $"{side}_Calf", $"leg_lower_{side}",
				AlignSegment( $"{side}_Calf", $"{side}_Foot", $"leg_lower_{side}", $"ankle_{side}" ) );
			// Both bodies stand flat on their feet at rest.
			MapBone( $"{side}_Foot", $"ankle_{side}" );
			MapBone( $"{side}_Toe0", $"ball_{side}" );
		}

		void MapHand( char side )
		{
			// A citizen has four fingers. The soldier's little finger then follows the one beside it.
			var lastFinger = _playerBones.ContainsKey( $"finger_pinky_0_{side}" ) ? "pinky" : "ring";
			string[] fingers = ["thumb", "index", "middle", "ring", lastFinger];
			// The two bodies hold their palms differently at rest.
			var palm = GetPalmRotation( PlayerRest( $"hand_{side}" ), PlayerRest( $"finger_index_0_{side}" ),
					PlayerRest( $"finger_{lastFinger}_0_{side}" ) )
				* GetPalmRotation( SoldierRest( $"{side}_Hand" ), SoldierRest( $"{side}_Finger1" ),
					SoldierRest( $"{side}_Finger{(lastFinger == "ring" ? 3 : 4)}" ) ).Inverse;
			MapBone( $"{side}_Hand", $"hand_{side}", palm );
			for ( var finger = 0; finger < fingers.Length; finger++ )
			{
				var align = palm;
				for ( var joint = 0; joint < 3; joint++ )
				{
					string Name( int at ) => $"{side}_Finger{finger}{(at == 0 ? "" : at.ToString())}";
					string Bone( int at ) => $"finger_{fingers[finger]}_{at}_{side}";
					// The last joint has no next one to point to, so it is aligned like the one before it.
					if ( joint < 2 ) align = AlignSegment( Name( joint ), Name( joint + 1 ), Bone( joint ), Bone( joint + 1 ), palm );
					MapBone( Name( joint ), Bone( joint ), align );
				}
			}
		}

		/// <summary>Forward is along the fingers, and up is at a right angle to the palm.</summary>
		static Rotation GetPalmRotation( Transform wrist, Transform index, Transform pinky )
		{
			var first = index.Position - wrist.Position;
			var last = pinky.Position - wrist.Position;
			return Rotation.LookAt( first + last, first.Cross( last ) );
		}

		internal Limb CreateArm( char side )
		{
			// What is held sits between the wrist and the knuckles, so those points of both hands have to meet.
			var playerHand = PlayerRest( $"hand_{side}" );
			var playerPalm = Vector3.Lerp( playerHand.Position, PlayerRest( $"finger_middle_0_{side}" ).Position, 0.5f );
			var soldierHand = SoldierRest( $"{side}_Hand" );
			var soldierPalm = Vector3.Lerp( soldierHand.Position, SoldierRest( $"{side}_Finger2" ).Position, 0.5f );
			return new( SoldierBoneIndex( $"{side}_UpperArm" ), SoldierBoneIndex( $"{side}_Forearm" ), SoldierBoneIndex( $"{side}_Hand" ),
				_playerBones[$"arm_lower_{side}"].Index, _playerBones[$"hand_{side}"].Index,
				playerHand.PointToLocal( playerPalm ), soldierHand.PointToLocal( soldierPalm ) * SizeRatio );
		}

		internal Limb CreateLeg( char side )
		{
			// The soldier's boots have thicker soles than the player's bare feet, so the ankle is higher.
			var ankle = PlayerRest( $"ankle_{side}" );
			var sole = Vector3.Up * (SoldierRest( $"{side}_Foot" ).Position.z * SizeRatio - ankle.Position.z);
			return new( SoldierBoneIndex( $"{side}_Thigh" ), SoldierBoneIndex( $"{side}_Calf" ), SoldierBoneIndex( $"{side}_Foot" ),
				_playerBones[$"leg_lower_{side}"].Index, _playerBones[$"ankle_{side}"].Index,
				ankle.Rotation.Inverse * sole, Vector3.Zero );
		}

		/// <summary>The player's pelvis, and the offset from it to the soldier's, in its space.</summary>
		internal (int Bone, Vector3 Offset) GetPelvis()
		{
			var pelvis = PlayerRest( "pelvis" );
			var offset = pelvis.Rotation.Inverse * (SoldierRest( "Pelvis" ).Position * SizeRatio - pelvis.Position);
			return (_playerBones["pelvis"].Index, offset);
		}

		/// <summary>All of the soldier's bones by index.</summary>
		internal Joint[] CreateJoints()
		{
			var joints = new Joint[_soldierBonesByIndex.Length];
			foreach ( var bone in _soldierBonesByIndex )
			{
				var rest = bone.LocalTransform;
				var parent = GetParent( bone );
				var parentRest = parent?.LocalTransform ?? global::Transform.Zero;
				var playerBone = _boneMap.TryGetValue( bone.Name, out var followed ) ? _playerBones[followed.Name] : null;
				var playerToSoldier = playerBone is null
					? Rotation.Identity
					: playerBone.LocalTransform.Rotation.Inverse * followed.Align * rest.Rotation;
				joints[bone.Index] = new( parent?.Index ?? -1, parentRest.PointToLocal( rest.Position ) * SizeRatio,
					parentRest.Rotation.Inverse * rest.Rotation, playerBone?.Index ?? -1, playerToSoldier );
			}
			return joints;
		}

		/// <summary>The bone that a soldier's bone has to move with, or null for the pelvis.</summary>
		BoneCollection.Bone GetParent( BoneCollection.Bone bone )
		{
			// In the model, this second head bone is a child of the hips, and the game's clips move it along with the head.
			if ( bone.Name == "head_0" ) return _soldierBones[BonePrefix + "Head1"];
			if ( bone.Parent is { } parent ) return parent;
			return bone.Name == BonePrefix + "Pelvis" ? null : _soldierBones[BonePrefix + "Pelvis"];
		}

		/// <summary>Empty for a body without bones for the ends of the sleeves.</summary>
		internal Wrist[] CreateWrists() =>
			[.. Sides.Where( side => _soldierBones.ContainsKey( $"{BonePrefix}{side}_Wrist" ) ).Select( CreateWrist )];

		Wrist CreateWrist( char side )
		{
			var forearm = SoldierRest( $"{side}_Forearm" );
			var hand = SoldierRest( $"{side}_Hand" );
			var wrist = SoldierRest( $"{side}_Wrist" );
			return new( SoldierBoneIndex( $"{side}_Wrist" ), SoldierBoneIndex( $"{side}_Forearm" ), SoldierBoneIndex( $"{side}_Hand" ),
				forearm.Rotation.Inverse * wrist.Rotation, forearm.Rotation.Inverse * hand.Rotation,
				forearm.PointToLocal( hand.Position ).Normal );
		}
	}
}
