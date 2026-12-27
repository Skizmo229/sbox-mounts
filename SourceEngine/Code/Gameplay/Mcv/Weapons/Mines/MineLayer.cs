namespace Source1.Mcv;

/// <summary>
/// A tripwire mine in the hand. The first use sets up the stake, and the second one the mine. The wire between the two can be of any
/// length from <see cref="MinWireLength"/> up.
/// </summary>
public sealed class MineLayer : UsableItem
{
	/// <summary>Cosine of the steepest slope that takes a mine, 30 degrees.</summary>
	const float MinGroundNormalZ = 0.8660254f;
	/// <summary>Up to this speed the owner counts as standing still.</summary>
	const float MaxPlacingSpeed = 140;
	const float MinWireLength = 26;
	/// <summary>How far the owner may move while the animation plays.</summary>
	const float MaxPlacingMovement = 24;

	/// <summary>The stake that still waits for its mine, or null.</summary>
	[Property, Sync( SyncFlags.FromHost )] MineStake Stake { get; set; }
	/// <summary>Where the owner stood when the use began.</summary>
	Vector3 _placingStart;

	protected override string SelectActivity( bool alternate ) => Stake.IsValid() ? "ACT_VM_PLACEMINE" : "ACT_VM_PLACESTICK";
	protected override string EffectEvent => "AE_WPN_PLACEMINE";

	protected override bool CanUse( bool alternate )
	{
		_placingStart = Owner.WorldPosition;
		return !alternate && FindProblem() is null;
	}

	protected override void ExplainRefusal( bool alternate )
	{
		if ( !alternate ) Hint.ShowTo( Owner, FindProblem() );
	}

	/// <summary>Why nothing can be placed here, as a hint for the owner. Null if it can.</summary>
	string FindProblem()
	{
		if ( !Owner.IsOnGround || Owner.Velocity.Length > MaxPlacingSpeed ) return "Stand still to set up a mine";
		if ( FindGround() is not { Hit: true } ground ) return "A mine can't go there";
		if ( !Stake.IsValid() ) return null;
		var isTooClose = ground.EndPosition.Distance( Stake.WorldPosition + Vector3.Down * MineStake.Height ) < MinWireLength;
		return isTooClose ? "That's too close to the stake: the wire runs from it to the mine" : null;
	}

	/// <summary>The level ground within reach that the owner looks at. An empty result if there is none.</summary>
	SceneTraceResult FindGround()
	{
		var aim = Owner.EyeTransform.ForwardRay;
		var ground = Scene.Trace.Ray( aim, 128 ).IgnoreGameObjectHierarchy( Owner.GameObject )
			.WithoutTags( TraceTags.NonTarget ).Run();
		return ground.Hit && ground.Normal.z >= MinGroundNormalZ && !Npcs.IsCharacter( ground.GameObject ) ? ground : default;
	}

	protected override bool TryUse( bool alternate )
	{
		if ( Script is not { } script ) return false;
		if ( Owner.WorldPosition.Distance( _placingStart ) > MaxPlacingMovement || FindProblem() is not null )
		{
			Hint.ShowTo( Owner, FindProblem() ?? "Stand still to set up a mine" );
			return false;
		}
		var ground = FindGround();
		var mount = MountContent.OfWeapon( this );
		var facing = Rotation.FromYaw( Owner.EyeAngles.yaw );
		if ( !Stake.IsValid() )
		{
			var stakePosition = ground.EndPosition + Vector3.Up * MineStake.Height;
			Stake = Projectile.Spawn<MineStake>( Owner.GameObject, mount, stakePosition, Vector3.Zero, 0, 0,
				script.WorldModel, null, this, Rotation.FromPitch( 180 ) );
			Hint.ShowTo( Owner, "Now place the mine at the other end of the wire" );
			return false;
		}
		var minePosition = ground.EndPosition + Vector3.Down * Mine.BuriedDepth;
		var mine = Projectile.Spawn<Mine>( Owner.GameObject, mount, minePosition, Vector3.Zero,
			script.ExplosionDamage, script.ExplosionRadius, script.WorldModel, null, this, facing );
		if ( !mine.TryConnect( Stake ) )
		{
			mine.GameObject.Destroy();
			Stake.GameObject.Destroy();
			Stake = null;
			Hint.ShowTo( Owner, "Something is in the wire's way. Start again with the stake" );
			return false;
		}
		mine.ModelVariant = script.Parts.GetValueOrDefault( "mine" );
		Stake = null;
		return true;
	}

	protected override void OnDestroy()
	{
		if ( Networking.IsHost && Stake.IsValid() ) Stake.GameObject.Destroy();
		base.OnDestroy();
	}
}
