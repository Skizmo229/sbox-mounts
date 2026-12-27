namespace Source1.Mcv;

/// <summary>
/// The belt of a machine gun on a vehicle. The gun is one of the game's guns on tripods, and its own firing clip says how the rounds on the
/// belt move with a shot.
/// </summary>
[Title( "Vehicle Gun Belt" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleGunBelt : Component
{
	/// <summary>Name of the content mount that has the gun's model.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>Path of the game's model that the gun is from.</summary>
	[Property] public string GunModel { get; set; }
	/// <summary>Names of the bones in that model that the rounds hang from, starting at the gun.</summary>
	[Property] public List<string> SourceBones { get; set; } = [];
	/// <summary>The objects of the same rounds on the vehicle.</summary>
	[Property] public List<GameObject> LinkBones { get; set; } = [];
	/// <summary>Where the origin of the game's model is on the vehicle, relative to the trunnion.</summary>
	[Property] public Transform SourceTransform { get; set; }

	FiringClip _clip;
	TimeSince _sinceShot = 100;
	/// <summary>Whether the rounds already were at rest in the last frame.</summary>
	bool _isResting;

	internal void StartShot() => _sinceShot = 0;

	/// <summary>Degrees that the last shot throws the barrel up now.</summary>
	internal float MuzzleRise => _clip?.GetMuzzleRise( _sinceShot ) ?? 0;

	protected override void OnEnabled()
	{
		foreach ( var link in LinkBones ) link.Flags |= GameObjectFlags.ProceduralBone;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Sandbox.Mounting.Directory.Get( MountName ) is not SourceGameMount mount ) return;
		_clip ??= FiringClip.Load( mount, GunModel, [.. SourceBones] );
		if ( _clip is null ) return;
		var isResting = _sinceShot > _clip.Duration;
		if ( isResting && _isResting ) return;
		_isResting = isResting;
		for ( var i = 0; i < LinkBones.Count; i++ )
			if ( LinkBones[i].IsValid() ) LinkBones[i].LocalTransform = ConvertFromSource( _clip.GetLinkOffset( i, _sinceShot ) );
	}

	/// <summary>Turns a movement in the space of the gun's model file into one on the vehicle.</summary>
	Transform ConvertFromSource( Transform move )
	{
		var turn = SourceTransform.Rotation * move.Rotation * SourceTransform.Rotation.Inverse;
		return new(
			SourceTransform.Position - turn * SourceTransform.Position
				+ SourceTransform.Rotation * move.Position * SourceTransform.UniformScale,
			turn );
	}
}
