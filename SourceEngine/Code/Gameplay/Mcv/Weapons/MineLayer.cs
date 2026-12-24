namespace Source1.Mcv;

/// <summary>
/// The mine in a player's hands. They set up a tripwire in two steps: first a stake, then the mine, with a wire from one to the other
/// however far apart they are.
/// </summary>
public sealed class MineLayer : Tool
{
	/// <summary>The least upward part of the ground's normal for the ground to count as level. It is the cosine of 30 degrees.</summary>
	const float Level = 0.8660254f;
	/// <summary>The highest speed at which the owner counts as standing still, in units a second.</summary>
	const float Fastest = 140;
	/// <summary>The least distance between the stake and the mine, in units.</summary>
	const float Closest = 26;
	/// <summary>How far the owner may move while they set something up, in units.</summary>
	const float Step = 24;
	/// <summary>The stake that has been set up and has no mine yet, or null.</summary>
	[Property, Sync( SyncFlags.FromHost )] MineStake Stake { get; set; }
	/// <summary>Where the owner stood when they began to set something up.</summary>
	Vector3 _from;

	protected override string Activity( bool alternate ) => Stake.IsValid() ? "ACT_VM_PLACEMINE" : "ACT_VM_PLACESTICK";
	protected override string MomentEvent => "AE_WPN_PLACEMINE";

	protected override bool CanUse( bool alternate )
	{
		_from = Owner.WorldPosition;
		Teams.TellHost();
		return !alternate && Problem() is null;
	}

	protected override void Refuse( bool alternate )
	{
		if ( !alternate ) Hint.Tell( Owner, Problem() );
	}

	/// <summary>Why the owner can't set up the stake or the mine here, in words for them, or null if they can.</summary>
	string Problem()
	{
		if ( !Owner.IsOnGround || Owner.Velocity.Length > Fastest ) return "Stand still to set up a mine";
		if ( Spot() is not { Hit: true } spot ) return "A mine can't go there";
		if ( !Stake.IsValid() ) return null;
		var isTooClose = spot.EndPosition.Distance( Stake.WorldPosition + Vector3.Down * MineStake.Height ) < Closest;
		return isTooClose ? "That's too close to the stake: the wire runs from it to the mine" : null;
	}

	/// <summary>The level ground that the owner looks at within reach, or an empty result if there is none.</summary>
	SceneTraceResult Spot()
	{
		var aim = Owner.EyeTransform.ForwardRay;
		var ground = Scene.Trace.Ray( aim, 128 ).IgnoreGameObjectHierarchy( Owner.GameObject )
			.WithoutTags( "trigger", "projectile", "playerclip" ).Run();
		return ground.Hit && ground.Normal.z >= Level && !Npcs.IsCharacter( ground.GameObject ) ? ground : default;
	}

	protected override bool Use( bool alternate )
	{
		if ( Script is not { } script ) return false;
		if ( Owner.WorldPosition.Distance( _from ) > Step || Problem() is not null )
		{
			Hint.Tell( Owner, Problem() ?? "Stand still to set up a mine" );
			return false;
		}
		var spot = Spot();
		var mount = MountContent.OfWeapon( this );
		var facing = Rotation.FromYaw( Owner.EyeAngles.yaw );
		if ( !Stake.IsValid() )
		{
			var knot = spot.EndPosition + Vector3.Up * MineStake.Height;
			Stake = Projectile.Spawn<MineStake>( Owner.GameObject, mount, knot, Vector3.Zero, 0, 0,
				script.WorldModel, null, this, Rotation.FromPitch( 180 ) );
			Hint.Tell( Owner, "Now place the mine at the other end of the wire" );
			return false;
		}
		var buried = spot.EndPosition + Vector3.Down * Mine.Depth;
		var mine = Projectile.Spawn<Mine>( Owner.GameObject, mount, buried, Vector3.Zero, script.ExplosionDamage, script.ExplosionRadius,
			script.WorldModel, null, this, facing );
		if ( !mine.Wire( Stake ) )
		{
			mine.GameObject.Destroy();
			Stake.GameObject.Destroy();
			Stake = null;
			Hint.Tell( Owner, "Something is in the wire's way. Start again with the stake" );
			return false;
		}
		mine.Choice = script.Parts.GetValueOrDefault( "mine" );
		Stake = null;
		return true;
	}

	protected override void OnDestroy()
	{
		if ( Networking.IsHost && Stake.IsValid() ) Stake.GameObject.Destroy();
		base.OnDestroy();
	}
}
