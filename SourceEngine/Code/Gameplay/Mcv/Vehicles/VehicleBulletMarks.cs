namespace Source1.Mcv;

/// <summary>
/// Keeps bullet marks on a vehicle where they were made. The engine hangs a mark on the nearest bone of what was hit. On a vehicle that is
/// mostly a wheel, so the mark would go up and down with the wheel's spring, or around with the wheel. Nothing but the body and the turret
/// stops bullets, so every mark belongs on one of those.
/// </summary>
[Title( "Vehicle Bullet Marks" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleBulletMarks : Component
{
	/// <summary>Draws the body. The engine hangs the marks on its bones.</summary>
	[Property] public SkinnedModelRenderer Body { get; set; }
	/// <summary>What the turret turns on. None for a vehicle without a turret.</summary>
	[Property] public GameObject Turret { get; set; }
	/// <summary>How far from its middle the turret reaches, in inches.</summary>
	[Property] public float TurretRadius { get; set; }

	/// <summary>Holds the marks on the body.</summary>
	GameObject _bodyMarks;
	GameObject[] _bones = [];
	Model _bonesOf;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || !Body.IsValid() || Body.Model is not { IsError: false } model ) return;
		if ( _bonesOf != model || _bones.Any( bone => !bone.IsValid() ) )
		{
			_bones = [.. model.Bones.AllBones.Select( bone => Body.GetBoneObject( bone.Name ) ).Where( bone => bone.IsValid() )];
			_bonesOf = model;
		}
		foreach ( var bone in _bones )
			for ( var i = bone.Children.Count - 1; i >= 0; i-- )
				if ( IsMark( bone.Children[i] ) ) Move( bone.Children[i] );
	}

	/// <summary>Whether an object on a bone is a mark. Every machine makes its own.</summary>
	static bool IsMark( GameObject child ) => child.IsValid() && child.Flags.Contains( GameObjectFlags.NotNetworked )
		&& !child.Flags.Contains( GameObjectFlags.Bone ) && child.GetComponentInChildren<Decal>( true ).IsValid();

	void Move( GameObject mark )
	{
		if ( Turret.IsValid() && Turret.WorldTransform.PointToLocal( mark.WorldPosition ) is { z: > 1 } place
			&& place.WithZ( 0 ).Length <= TurretRadius )
		{
			mark.SetParent( Turret, true );
			return;
		}
		if ( !_bodyMarks.IsValid() )
		{
			_bodyMarks = new GameObject( GameObject, true, "bullet_marks" ) { NetworkMode = NetworkMode.Never };
			_bodyMarks.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		}
		mark.SetParent( _bodyMarks, true );
	}
}
