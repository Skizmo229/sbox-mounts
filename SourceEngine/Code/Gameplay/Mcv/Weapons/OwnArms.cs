using System;

namespace Source1.Mcv;

/// <summary>
/// The arms of the player's own body on a first-person weapon, in place of the soldier's that the game has there. They are a copy of all
/// of the body, whatever that is, and of the sleeves and gloves it has on. All of it but the arms is shrunk to nothing.
/// </summary>
internal sealed class OwnArms( SkinnedModelRenderer view )
{
	/// <summary>A renderer of the body and its copy, with what the copy was made of.</summary>
	sealed record Part( SkinnedModelRenderer From, SkinnedModelRenderer Copy, Model Model, ulong Groups, string Skin );

	readonly List<Part> _parts = [];
	Transform[] _from = [], _to = [], _part = [];
	SkinnedModelRenderer _body;

	/// <summary>Whether there are arms to see, which takes a body with a person's.</summary>
	internal bool IsReady { get; private set; }

	/// <param name="body">Whose arms they are, or null for nobody's.</param>
	internal void Update( SkinnedModelRenderer body )
	{
		if ( body?.Model is not { IsError: false } model || ArmsPose.Of( view.Model, model ) is null )
		{
			Clear();
			return;
		}
		if ( IsCurrent( body ) ) return;
		Clear();
		_body = body;
		foreach ( var part in Seen( body ) ) _parts.Add( new( part, Copy( part ), part.Model, part.BodyGroups, part.MaterialGroup ) );
	}

	/// <summary>The body, and what it wears that has arms.</summary>
	static IEnumerable<SkinnedModelRenderer> Seen( SkinnedModelRenderer body )
	{
		yield return body;
		foreach ( var child in body.GameObject.Children )
			if ( child.Tags.Has( "clothing" ) && child.GetComponent<SkinnedModelRenderer>() is { Model: { IsError: false } model } worn && ArmsPose.HasArms( model ) )
				yield return worn;
	}

	bool IsCurrent( SkinnedModelRenderer body )
	{
		if ( _body != body ) return false;
		var count = 0;
		foreach ( var part in Seen( body ) )
		{
			if ( count >= _parts.Count || _parts[count] is not { Copy.IsValid: true } known || known.From != part || known.Model != part.Model
				|| known.Groups != part.BodyGroups || known.Skin != part.MaterialGroup ) return false;
			count++;
		}
		return count == _parts.Count;
	}

	SkinnedModelRenderer Copy( SkinnedModelRenderer from )
	{
		var go = new GameObject( view.GameObject, false, "own arms" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved;
		var copy = go.AddComponent<SkinnedModelRenderer>();
		copy.UseAnimGraph = false;
		copy.CopyFrom( from );
		copy.MaterialOverride = from.MaterialOverride;
		copy.RenderType = ModelRenderer.ShadowRenderType.Off;
		copy.RenderOptions.Game = view.RenderOptions.Game;
		copy.RenderOptions.Overlay = view.RenderOptions.Overlay;
		go.Enabled = true;
		for ( var i = 0; i < from.Materials.Count; i++ )
			if ( from.Materials.GetOverride( i ) is { } material ) copy.Materials.SetOverride( i, material );
		// How old and how dark an avatar's skin is.
		foreach ( var name in (string[])["skin_age", "skin_tint"] )
			if ( from.Attributes.GetFloat( name, float.MinValue ) is var value and > float.MinValue ) copy.Attributes.Set( name, value );
		if ( copy.SceneModel is { } model ) model.RenderingEnabled = false;
		return copy;
	}

	/// <summary>Puts the arms where the weapon's animations have them. Goes after the engine has posed the weapon.</summary>
	internal void Pose()
	{
		if ( _parts.Count == 0 || !_body.IsValid() || view.SceneModel is not { } weapon || !weapon.IsValid() || ArmsPose.Of( view.Model, _body.Model ) is not { } pose ) return;
		Fit( ref _from, view.Model.BoneCount );
		Fit( ref _to, _body.Model.BoneCount );
		for ( var i = 0; i < _from.Length; i++ ) _from[i] = weapon.GetBoneWorldTransform( i );
		pose.Solve( _from, _to );
		// The engine works these out from the bones it posed itself, which have the arms at the sides of a body that stands there.
		var bounds = weapon.Bounds.Grow( 32 );
		foreach ( var part in _parts )
		{
			if ( !part.Copy.IsValid() || part.Copy.SceneModel is not { } arms || !arms.IsValid() ) continue;
			var bones = part.Model.Bones.AllBones;
			Fit( ref _part, bones.Count );
			foreach ( var bone in bones )
			{
				// Something worn can have bones of its own, which hang from the body's.
				var hang = bone.Parent is { } parent ? _part[parent.Index] : pose.Nowhere( _to );
				_part[bone.Index] = part.From == _body ? _to[bone.Index] : _body.Model.Bones.GetBone( bone.Name ) is { } same ? _to[same.Index]
					: hang.ToWorld( bone.Parent is { } from ? from.LocalTransform.ToLocal( bone.LocalTransform ) : bone.LocalTransform );
			}
			for ( var i = 0; i < _part.Length; i++ ) arms.SetBoneWorldTransform( i, _part[i] );
			arms.Bounds = bounds;
		}
		IsReady = true;

		static void Fit( ref Transform[] poses, int count )
		{
			if ( poses.Length != count ) poses = new Transform[count];
		}
	}

	/// <summary>Shows them along with the weapon, or hides them.</summary>
	internal void Show( bool shown )
	{
		foreach ( var part in _parts )
			if ( part.Copy.IsValid() && part.Copy.SceneModel is { } arms && arms.IsValid() && arms.RenderingEnabled != shown ) arms.RenderingEnabled = shown;
	}

	internal void Clear()
	{
		foreach ( var part in _parts )
			if ( part.Copy.IsValid() ) part.Copy.GameObject.Destroy();
		_parts.Clear();
		_body = null;
		IsReady = false;
	}
}

/// <summary>
/// Brings the arms of a player's body to where a view model of the game's has the soldier's. The fingers go joint by joint to where his
/// are, since they hold something, and the rest of the arm goes along at its own size.
/// </summary>
internal sealed class ArmsPose
{
	/// <summary>How much longer than it is a forearm and an upper arm can get, to reach the soldier's elbow and shoulder.</summary>
	const float ForearmStretch = 1.15f, UpperStretch = 1.3f;
	static readonly string[] Digits = ["thumb", "index", "middle", "ring", "pinky"];
	static readonly Dictionary<(Model View, Model Body), ArmsPose> _known = [];

	/// <summary>A bone that follows one of the soldier's, with the turn that takes that one's to its own.</summary>
	readonly record struct Follower( int Bone, int Driver, Rotation Carry );
	/// <summary>A bone in the palm, that reaches from the wrist to the first joint of a finger.</summary>
	readonly record struct PalmBone( int Bone, Transform Rest, int Knuckle, Vector3 Way );
	/// <summary>A bone along the forearm, that turns part of the way with the hand.</summary>
	readonly record struct TwistBone( int Bone, Transform Rest, float Share );
	/// <summary>A bone that only hangs from another.</summary>
	readonly record struct Hanger( int Bone, int Parent, Transform Rest );

	sealed class Arm
	{
		internal Follower Upper, Lower, Hand;
		internal Vector3 UpperWay, LowerWay;
		internal Rotation Wrist;
		internal Follower[] Fingers;
		internal int[] Knuckles;
		internal Vector3 Palm;
		internal float Size;
		internal PalmBone[] PalmBones;
		internal TwistBone[] Twists;
		internal Hanger[] Rest;
	}

	readonly Arm[] _arms;
	/// <summary>The bones that aren't of an arm, with the arm beside them, or -1 for those between the two.</summary>
	readonly (int Bone, int Side)[] _others;

	/// <summary>The pose for a pair of models, or null when either hasn't a person's arms.</summary>
	internal static ArmsPose Of( Model view, Model body )
	{
		if ( view is null || body is null ) return null;
		if ( _known.TryGetValue( (view, body), out var pose ) ) return pose;
		try { pose = new( view, body ); }
		catch ( KeyNotFoundException ) { pose = null; }
		return _known[(view, body)] = pose;
	}

	internal static bool HasArms( Model model ) => model.Bones.AllBones.Any( bone => bone.Name.StartsWith( "arm_" ) || bone.Name.StartsWith( "hand_" ) );

	ArmsPose( Model view, Model body )
	{
		var soldier = view.Bones.AllBones.ToDictionary( bone => bone.Name, StringComparer.OrdinalIgnoreCase );
		var own = body.Bones.AllBones.ToDictionary( bone => bone.Name );
		_arms = [.. "LR".Select( side => MakeArm( soldier, own, side ) )];
		var arms = "LR".Select( side => own[$"arm_upper_{side}"] ).ToArray();
		_others = [.. own.Values.Where( bone => !arms.Any( arm => IsUnder( bone, arm ) ) ).Select( bone => (bone.Index, Array.FindIndex( arms, arm => arm.Parent == bone ) ) )];
	}

	static bool IsUnder( BoneCollection.Bone bone, BoneCollection.Bone top )
	{
		for ( ; bone is not null; bone = bone.Parent )
			if ( bone == top ) return true;
		return false;
	}

	static Arm MakeArm( Dictionary<string, BoneCollection.Bone> soldier, Dictionary<string, BoneCollection.Bone> own, char side )
	{
		Transform His( string name ) => soldier[$"{name}_{side}"].LocalTransform;
		Transform Our( string name ) => own[$"{name}_{side}"].LocalTransform;
		// The turn from the way ours is at rest to the way his is.
		Follower Follow( string bone, string driver, Rotation align ) => new( own[$"{bone}_{side}"].Index, soldier[$"{driver}_{side}"].Index, His( driver ).Rotation.Inverse * align * Our( bone ).Rotation );
		static Rotation Frame( Vector3 way, Vector3 up ) => Rotation.LookAt( way.Normal, up.Normal );

		// Arms are told apart from their twist by the way the elbow bends.
		Vector3 hisUpper = His( "lowerarm" ).Position - His( "upperarm" ).Position, hisLower = His( "hand" ).Position - His( "lowerarm" ).Position;
		Vector3 ourUpper = Our( "arm_lower" ).Position - Our( "arm_upper" ).Position, ourLower = Our( "hand" ).Position - Our( "arm_lower" ).Position;
		Vector3 hisHinge = hisUpper.Cross( hisLower ), ourHinge = ourUpper.Cross( ourLower );

		// A citizen has no little finger.
		var digits = Digits.Where( digit => own.ContainsKey( $"finger_{digit}_0_{side}" ) ).ToArray();
		var last = digits[^1];
		var palm = Palm( His( "hand" ), His( "index_01" ), His( $"{last}_01" ) ) * Palm( Our( "hand" ), Our( "finger_index_0" ), Our( $"finger_{last}_0" ) ).Inverse;

		var fingers = new List<Follower>();
		float hisLength = 0, ourLength = 0;
		foreach ( var digit in digits )
		{
			var align = palm;
			for ( var joint = 0; joint < 3; joint++ )
			{
				string Bone( int at ) => $"finger_{digit}_{at}";
				string Driver( int at ) => $"{digit}_0{at + 1}";
				if ( joint < 2 )
				{
					Vector3 his = His( Driver( joint + 1 ) ).Position - His( Driver( joint ) ).Position, ours = Our( Bone( joint + 1 ) ).Position - Our( Bone( joint ) ).Position;
					align = Rotation.FromToRotation( palm * ours.Normal, his.Normal ) * palm;
					hisLength += his.Length;
					ourLength += ours.Length;
				}
				fingers.Add( Follow( Bone( joint ), Driver( joint ), align ) );
			}
		}

		var hand = own[$"hand_{side}"];
		var lower = own[$"arm_lower_{side}"];
		var knuckles = digits.Where( digit => digit != "thumb" ).ToArray();
		var arm = new Arm
		{
			Upper = Follow( "arm_upper", "upperarm", Frame( hisUpper, hisHinge ) * Frame( ourUpper, ourHinge ).Inverse ),
			Lower = Follow( "arm_lower", "lowerarm", Frame( hisLower, hisHinge ) * Frame( ourLower, ourHinge ).Inverse ),
			Hand = Follow( "hand", "hand", palm ),
			UpperWay = Our( "arm_upper" ).PointToLocal( Our( "arm_lower" ).Position ),
			LowerWay = Our( "arm_lower" ).PointToLocal( Our( "hand" ).Position ),
			Wrist = Our( "arm_lower" ).Rotation.Inverse * Our( "hand" ).Rotation,
			Fingers = [.. fingers],
			Knuckles = [.. knuckles.Select( digit => soldier[$"{digit}_01_{side}"].Index )],
			Palm = Our( "hand" ).PointToLocal( Middle( knuckles.Select( digit => Our( $"finger_{digit}_0" ).Position ) ) ),
			Size = hisLength / ourLength,
			PalmBones = [.. digits.Where( digit => own.ContainsKey( $"finger_{digit}_meta_{side}" ) ).Select( digit => new PalmBone( own[$"finger_{digit}_meta_{side}"].Index,
				Our( "hand" ).ToLocal( Our( $"finger_{digit}_meta" ) ), own[$"finger_{digit}_0_{side}"].Index, Our( $"finger_{digit}_meta" ).PointToLocal( Our( $"finger_{digit}_0" ).Position ).Normal ) )]
		};
		arm.Twists = [.. own.Values.Where( bone => bone.Parent == lower && bone.Name.Contains( "_twist" ) ).Select( bone =>
		{
			var rest = lower.LocalTransform.ToLocal( bone.LocalTransform );
			return new TwistBone( bone.Index, rest, Math.Clamp( rest.Position.Dot( arm.LowerWay ) / arm.LowerWay.LengthSquared, 0, 1 ) );
		} )];
		int[] posed = [arm.Upper.Bone, arm.Lower.Bone, arm.Hand.Bone, .. arm.Fingers.Select( bone => bone.Bone ), .. arm.PalmBones.Select( bone => bone.Bone ), .. arm.Twists.Select( bone => bone.Bone )];
		int Depth( BoneCollection.Bone bone ) => bone.Parent is null ? 0 : Depth( bone.Parent ) + 1;
		arm.Rest = [.. own.Values.Where( bone => !posed.Contains( bone.Index ) && IsUnder( bone, own[$"arm_upper_{side}"] ) ).OrderBy( Depth )
			.Select( bone => new Hanger( bone.Index, bone.Parent.Index, bone.Parent.LocalTransform.ToLocal( bone.LocalTransform ) ) )];
		return arm;
	}

	static Rotation Palm( Transform wrist, Transform index, Transform last )
	{
		Vector3 first = index.Position - wrist.Position, second = last.Position - wrist.Position;
		return Rotation.LookAt( first + second, first.Cross( second ) );
	}

	static Vector3 Middle( IEnumerable<Vector3> points )
	{
		var (sum, count) = (Vector3.Zero, 0);
		foreach ( var point in points ) (sum, count) = (sum + point, count + 1);
		return sum / count;
	}

	/// <summary>Works out where every bone of the player's goes.</summary>
	/// <param name="view">The view model's bones in the world.</param>
	/// <param name="body">The player's, to fill in.</param>
	internal void Solve( ReadOnlySpan<Transform> view, Span<Transform> body )
	{
		foreach ( var arm in _arms )
		{
			// The knuckles have to agree more than the wrists do.
			var knuckles = Vector3.Zero;
			foreach ( var knuckle in arm.Knuckles ) knuckles += view[knuckle].Position;
			var hand = Turned( view, arm.Hand );
			var wrist = knuckles / arm.Knuckles.Length - hand * arm.Palm * arm.Size;
			body[arm.Hand.Bone] = new( wrist, hand, arm.Size );

			var elbow = Reach( view, arm.Lower, arm.LowerWay, wrist, arm.Size, ForearmStretch, body );
			Reach( view, arm.Upper, arm.UpperWay, elbow, arm.Size, UpperStretch, body );

			foreach ( var finger in arm.Fingers ) body[finger.Bone] = new( view[finger.Driver].Position, Turned( view, finger ), arm.Size );
			foreach ( var bone in arm.PalmBones )
			{
				var rest = body[arm.Hand.Bone].ToWorld( bone.Rest );
				body[bone.Bone] = rest.WithRotation( Rotation.FromToRotation( rest.Rotation * bone.Way, (body[bone.Knuckle].Position - rest.Position).Normal ) * rest.Rotation );
			}

			var forearm = body[arm.Lower.Bone];
			var axis = arm.LowerWay.Normal;
			var turn = forearm.Rotation.Inverse * hand * arm.Wrist.Inverse;
			var twist = 2 * MathF.Atan2( new Vector3( turn.x, turn.y, turn.z ).Dot( axis ), turn.w ).RadianToDegree();
			twist -= 360 * MathF.Round( twist / 360 );
			foreach ( var bone in arm.Twists )
			{
				var rest = forearm.ToWorld( bone.Rest );
				body[bone.Bone] = rest.WithRotation( forearm.Rotation * Rotation.FromAxis( axis, twist * bone.Share ) * bone.Rest.Rotation );
			}
			foreach ( var bone in arm.Rest ) body[bone.Bone] = body[bone.Parent].ToWorld( bone.Rest );
		}

		var middle = Nowhere( body );
		foreach ( var (bone, side) in _others ) body[bone] = side < 0 ? middle : body[_arms[side].Upper.Bone].WithScale( 0 );
	}

	static Rotation Turned( ReadOnlySpan<Transform> view, Follower bone ) => view[bone.Driver].Rotation * bone.Carry;

	/// <summary>Points a part of the arm from where the soldier's starts to where the next one of ours does.</summary>
	/// <returns>Where it starts.</returns>
	static Vector3 Reach( ReadOnlySpan<Transform> view, Follower bone, Vector3 way, Vector3 end, float size, float stretch, Span<Transform> body )
	{
		var reach = end - view[bone.Driver].Position;
		var length = way.Length;
		var scale = Math.Clamp( reach.Length / length, size, size * stretch );
		var turned = Turned( view, bone );
		turned = Rotation.FromToRotation( turned * way.Normal, reach.Normal ) * turned;
		var start = end - reach.Normal * length * scale;
		body[bone.Bone] = new( start, turned, scale );
		return start;
	}

	/// <summary>Where the rest of the body goes, at no size: between the shoulders.</summary>
	internal Transform Nowhere( ReadOnlySpan<Transform> body ) => new( (body[_arms[0].Upper.Bone].Position + body[_arms[1].Upper.Bone].Position) / 2, Rotation.Identity, 0 );
}

/// <summary>The setting for whose arms are on the weapons, and the time in a frame when a player's own are put there.</summary>
public sealed class ViewModelArms : GameObjectSystem<ViewModelArms>
{
	[Title( "Your Own Arms" ), Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_own_arms", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "Military Conflict: Vietnam weapons show the hands and arms of your own player model in first person, instead of a soldier's. Someone in one of the game's uniforms keeps the soldier's." )]
	public static bool UsesOwn { get; set; }

	// After the engine has posed the weapons, and before the camera's lens stretches them.
	public ViewModelArms( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 60, Pose, nameof( ViewModelArms ) );

	void Pose()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var view in Scene.GetAll<WeaponViewModel>() ) view.PoseOwnArms();
	}
}
