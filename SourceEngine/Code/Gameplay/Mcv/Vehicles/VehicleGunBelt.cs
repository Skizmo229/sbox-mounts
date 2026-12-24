namespace Source1.Mcv;

/// <summary>
/// The belt of a machine gun on a vehicle, which goes into the gun a round at a time as it fires. The gun is one of those that the game has
/// on tripods, and this moves its rounds as the gun's own firing clip does.
/// </summary>
[Title( "Vehicle Gun Belt" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleGunBelt : Component
{
	/// <summary>Name of the mount that has the gun's model.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>Path of the model that the gun is from.</summary>
	[Property] public string Gun { get; set; }
	/// <summary>Names of the bones in that model that the rounds hang from, starting at the gun.</summary>
	[Property] public List<string> Bones { get; set; } = [];
	/// <summary>The bones that the same rounds hang from here.</summary>
	[Property] public List<GameObject> Links { get; set; } = [];
	/// <summary>
	/// Where that model would be for its gun to be where this one is, seen from the point that this one goes up and down about.
	/// </summary>
	[Property] public Transform Place { get; set; }

	/// <summary>How the rounds move with a shot.</summary>
	GunClip _clip;
	/// <summary>How long ago the last shot was.</summary>
	TimeSince _fired = 100;
	/// <summary>Whether the rounds were still in the last frame.</summary>
	bool _isResting;

	/// <summary>Starts to move the belt for a shot.</summary>
	internal void Fire() => _fired = 0;

	/// <summary>How far the last shot throws the barrel up now, in degrees.</summary>
	internal float Jolt => _clip?.Jolt( _fired ) ?? 0;

	protected override void OnEnabled()
	{
		foreach ( var link in Links ) link.Flags |= GameObjectFlags.ProceduralBone;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Sandbox.Mounting.Directory.Get( MountName ) is not SourceGameMount mount ) return;
		_clip ??= GunClip.Of( mount, Gun, [.. Bones] );
		if ( _clip is null ) return;
		var isResting = _fired > _clip.Duration;
		if ( isResting && _isResting ) return;
		_isResting = isResting;
		for ( var i = 0; i < Links.Count; i++ )
			if ( Links[i].IsValid() ) Links[i].LocalTransform = Moved( _clip.Move( i, _fired ) );
	}

	/// <summary>How something that moves in the space of the gun's own file moves here.</summary>
	Transform Moved( Transform move )
	{
		var turn = Place.Rotation * move.Rotation * Place.Rotation.Inverse;
		return new( Place.Position - turn * Place.Position + Place.Rotation * move.Position * Place.UniformScale, turn );
	}
}
