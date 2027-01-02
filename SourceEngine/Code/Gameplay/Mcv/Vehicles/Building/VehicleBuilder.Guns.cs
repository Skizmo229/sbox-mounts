using System;

namespace Source1.Mcv;

/// <summary>
/// Adds turrets and guns, each with the seat of its gunner. The host turns and fires them, and every machine draws where they point.
/// </summary>
internal sealed partial class VehicleBuilder
{
	/// <summary>How far ahead the lines of a turret's many barrels cross, in inches.</summary>
	const float ConvergenceDistance = 6000;

	/// <summary>
	/// Adds the turret with its guns, and the seats of everybody in it. The driver aims it while no player is its gunner.
	/// </summary>
	/// <returns>The seats of the gunners, and then those of the others.</returns>
	VehicleSeat[] AddTurret()
	{
		var (shape, definition) = (_shape.Turret, _definition.Turret);
		var moving = AddMovingModel( "turret", shape.Bones, shape.Path );
		var bones = moving.Bones;

		var turret = _root.AddComponent<VehicleTurret>();
		var gunnerHolder = moving.AddPoint( TurretShape.TraverseBone, "gunner_seat", Vector3.Zero );
		turret.Gunner = AddGunnerSeat( "gunner_seat", definition.Gunner, turret, gunnerHolder );
		turret.FallbackGunner = _crew.Driver;
		turret.TraverseBone = bones[TurretShape.TraverseBone];
		turret.ElevationBone = bones[TurretShape.ElevationBone];
		turret.BarrelBone = bones[TurretShape.BarrelBone];
		turret.TraverseSpeed = definition.TraverseSpeed;
		turret.ElevationSpeed = definition.ElevationSpeed;
		turret.PitchRange = definition.PitchRange;
		turret.YawRange = definition.YawRange;
		turret.RearSectorYaw = definition.RearSectorYaw;
		turret.RearMinPitch = definition.RearMinPitch;
		turret.FrontSectorYaw = definition.FrontSectorYaw;
		turret.FrontMinPitch = definition.FrontMinPitch;
		turret.RecoilLength = definition.RecoilLength;
		turret.RecoilReturnTime = definition.RecoilReturnTime;
		turret.BoreHeight = shape.Muzzle.z - shape.Trunnion.z;
		if ( shape.Tray is not null )
		{
			turret.TrayBone = bones[TurretShape.TrayBone];
			turret.TrayStowedYaw = definition.TrayStowedYaw;
		}
		turret.Sight = moving.AddPoint( TurretShape.ElevationBone, "sight", definition.Sight );
		turret.Zoom = definition.Zoom;
		if ( !definition.IsOpenSight ) turret.HiddenWhileSighting = moving.Renderer;
		turret.ThirdPersonDistance = 380;
		(_bulletMarks.Turret, _bulletMarks.TurretRadius) = (turret.TraverseBone, shape.DomeProfile.Max( ring => ring.Radius ) + 3);
		AddMainGun( turret, moving );
		foreach ( var plate in shape.ArmorPlates ) AddHitbox( plate, turret.TraverseBone, shape.RingCenter );
		if ( definition.CoaxialGun is { } coaxial )
		{
			var muzzle = moving.AddPoint( TurretShape.ElevationBone, "muzzle_beside", shape.CoaxialMuzzle );
			AddGun( turret, coaxial, muzzle, "attack2" );
		}

		var seats = new List<VehicleSeat> { turret.Gunner };
		if ( shape.RoofGun is not null && definition.RoofGun is not null ) seats.Add( AddRoofGun( moving ) );
		for ( var i = 0; i < definition.Crew.Length; i++ )
		{
			var name = $"crew_seat_{i + 1}";
			var holder = moving.AddPoint( TurretShape.TraverseBone, name, Vector3.Zero );
			seats.Add( AddSeat( name, "Ride", definition.Crew[i], parent: holder ) );
		}
		return [.. seats];
	}

	/// <summary>Adds the main gun of a turret, with all its barrels.</summary>
	void AddMainGun( VehicleTurret turret, MovingModel moving )
	{
		var shape = _shape.Turret;
		var muzzle = moving.AddPoint( TurretShape.BarrelBone, "muzzle", shape.Muzzle );
		var gun = AddGun( turret, _definition.Turret.MainGun, muzzle, "attack1" );
		if ( shape.SecondMuzzle is { } second )
		{
			turret.SecondBarrelBone = moving.Bones[TurretShape.SecondBarrelBone];
			gun.SecondMuzzle = moving.AddPoint( TurretShape.SecondBarrelBone, "other_muzzle", second );
		}
		gun.Barrels = [.. shape.Muzzles.Select( ( end, i ) => moving.AddPoint( TurretShape.ElevationBone, $"muzzle_{i + 1}", end ) )];
		// Many barrels converge. Otherwise, shots of the outer ones would pass what is between them.
		var target = shape.Muzzle + Vector3.Forward * ConvergenceDistance;
		foreach ( var barrel in gun.Barrels )
			barrel.LocalRotation = Rotation.LookAt( target - (barrel.LocalPosition + shape.Trunnion) );
	}

	/// <summary>Adds the machine gun on a turret's roof, which its gunner pushes around by hand.</summary>
	/// <returns>The gunner's seat.</returns>
	VehicleSeat AddRoofGun( MovingModel moving )
	{
		var (shape, definition, bones) = (_shape.Turret.RoofGun, _definition.Turret, moving.Bones);
		var turret = _root.AddComponent<VehicleTurret>();
		var gunnerHolder = moving.AddPoint( TurretShape.RoofGunTraverseBone, "top_gunner_seat", Vector3.Zero );
		turret.Gunner = AddGunnerSeat( "top_gunner_seat", definition.RoofGunner, turret, gunnerHolder );
		turret.TraverseBone = bones[TurretShape.RoofGunTraverseBone];
		turret.ElevationBone = bones[TurretShape.RoofGunElevationBone];
		turret.LidBone = bones[TurretShape.LidBone];
		turret.TraverseSpeed = 90;
		turret.ElevationSpeed = 60;
		turret.PitchRange = definition.RoofGunPitchRange;
		turret.YawRange = definition.RoofGunYawRange;
		turret.BoreHeight = shape.Muzzle.z - shape.Trunnion.z;
		turret.ArmLength = definition.RoofGunnerArmLength;
		turret.GunnerFloor = definition.RoofGunnerFloor.Translate( -_shape.Turret.RingCenter );
		AddHands( turret, moving, TurretShape.RoofGunElevationBone, shape.LeftHand, shape.RightHand );
		var muzzle = moving.AddPoint( TurretShape.RoofGunElevationBone, "muzzle_top", shape.Muzzle );
		var gun = AddGun( turret, definition.RoofGun, muzzle, "attack1" );
		gun.Ejector = moving.AddPoint( TurretShape.RoofGunElevationBone, "ejector_top", shape.Ejector );
		gun.Ejector.LocalRotation = Rotation.FromYaw( -90 );
		gun.Belt = AddBelt( moving, shape.ElevatingPieces, 0, shape.Trunnion );
		return turret.Gunner;
	}

	/// <summary>Adds a gun out in the open. The driver can't aim it from where they are.</summary>
	/// <returns>The gunner's seat.</returns>
	VehicleSeat AddMount( int index )
	{
		var (shape, definition, name) = (_shape.Mounts[index], _definition.Mounts[index], $"mount_{index + 1}");
		var moving = AddMovingModel( name, shape.Bones, shape.Path );
		var turret = _root.AddComponent<VehicleTurret>();
		var gunnerHolder = definition.IsGunnerFixed ? null : moving.AddPoint( MountShape.TraverseBone, $"{name}_seat", Vector3.Zero );
		turret.Gunner = AddGunnerSeat( $"{name}_seat", definition.Gunner, turret, gunnerHolder );
		turret.TraverseBone = moving.Bones[MountShape.TraverseBone];
		turret.ElevationBone = moving.Bones[MountShape.ElevationBone];
		turret.TraverseSpeed = definition.TraverseSpeed;
		turret.ElevationSpeed = definition.ElevationSpeed;
		turret.PitchRange = definition.PitchRange;
		turret.YawRange = definition.YawRange;
		turret.FrontSectorYaw = definition.FrontSectorYaw;
		turret.FrontMinPitch = definition.FrontMinPitch;
		turret.BoreHeight = shape.Muzzle.z - shape.Trunnion.z;
		turret.RearSectorYaw = definition.RearSectorYaw;
		turret.RearMinPitch = definition.RearMinPitch;
		turret.RestYaw = shape.ModelYaw;
		turret.ArmLength = definition.ArmLength;
		turret.GunnerFloor = definition.GunnerFloor;
		if ( definition.IsHeldByGunner ) AddHands( turret, moving, MountShape.ElevationBone, shape.LeftHand, shape.RightHand );
		if ( definition.Sight is { } sight )
		{
			turret.Sight = moving.AddPoint( MountShape.ElevationBone, "sight", sight );
			turret.Zoom = definition.Zoom;
			turret.HiddenWhileSighting = moving.Renderer;
		}
		AddMountGun( turret, shape, definition, moving );
		if ( definition.CoaxialGun is { } coaxial )
		{
			var muzzle = moving.AddPoint( MountShape.ElevationBone, "muzzle_beside", shape.CoaxialMuzzle );
			AddGun( turret, coaxial, muzzle, "attack2" );
		}
		foreach ( var shield in shape.Shields ) AddHitbox( shield, turret.TraverseBone, shape.Pivot );
		return turret.Gunner;
	}

	/// <summary>Adds the main gun of a mount, with its barrels, missiles and belts, and what slides on it.</summary>
	void AddMountGun( VehicleTurret turret, MountShape shape, VehicleDefinition.MountDefinition definition, MovingModel moving )
	{
		var hasRecoilingBarrel = shape.RecoilingParts.Length > 0;
		if ( hasRecoilingBarrel )
		{
			turret.BarrelBone = moving.Bones[MountShape.BarrelBone];
			turret.RecoilLength = definition.RecoilLength;
			turret.RecoilReturnTime = definition.RecoilReturnTime;
		}
		var muzzle = moving.AddPoint( hasRecoilingBarrel ? MountShape.BarrelBone : MountShape.ElevationBone, "muzzle", shape.Muzzle );
		var gun = AddGun( turret, definition.MainGun, muzzle, "attack1" );
		if ( shape.SecondMuzzle is { } second ) gun.SecondMuzzle = moving.AddPoint( MountShape.ElevationBone, "other_muzzle", second );
		if ( shape.RodParts.Length > 0 )
		{
			turret.RodBone = moving.Bones[MountShape.RodBone];
			turret.RodAttachment = shape.RodAttachment - shape.Trunnion;
			turret.RodModelPitch = shape.ModelPitch;
		}
		if ( shape.Missiles is { } missiles )
		{
			gun.Barrels = [.. missiles.NoseTips.Select( ( tip, i ) =>
				moving.AddPoint( MountShape.ElevationBone, $"missile_{i + 1}", tip ) )];
			gun.Missiles = [.. gun.Barrels.Select( rail =>
			{
				var missile = rail.AddComponent<ModelRenderer>();
				missile.Model = LoadModel( missiles.Path );
				return missile;
			} )];
		}
		gun.Ejector = moving.AddPoint( MountShape.ElevationBone, "ejector", shape.Ejector );
		gun.Ejector.LocalRotation = Rotation.FromYaw( -90 );
		gun.Belt = AddBelt( moving, shape.ElevatingPieces, 0, shape.Trunnion, shape.ModelYaw, shape.Pivot );
		gun.SecondBelt = AddBelt( moving, shape.ElevatingPieces, 1, shape.Trunnion, shape.ModelYaw, shape.Pivot );
	}

	/// <summary>Adds what moves the rounds of a gun's belt.</summary>
	/// <param name="guns">The guns on the moving part.</param>
	/// <param name="index">Number of the gun among those.</param>
	/// <param name="facing">Yaw of the gun in the vehicle's model.</param>
	/// <param name="axis">A point on the axis that the gun turns about.</param>
	/// <returns>Null if there is no such gun, or if it has no belt that moves.</returns>
	VehicleGunBelt AddBelt(
		MovingModel moving, VehicleShape.Piece[] guns, int index, Vector3 trunnion, float facing = 0, Vector3 axis = default )
	{
		if ( index >= guns.Length || guns[index].BeltBones is not { } bones ) return null;
		var place = guns[index].GetTransformFacingAhead( facing, axis );
		var belt = _root.AddComponent<VehicleGunBelt>();
		belt.MountName = _mountName;
		belt.GunModel = guns[index].Path;
		belt.SourceBones = [.. bones];
		belt.LinkBones = [.. bones.Select( ( _, link ) => moving.Bones[VehicleShape.GetBeltBoneName( index, link )] )];
		belt.SourceTransform = place.WithPosition( place.Position - trunnion );
		return belt;
	}

	/// <summary>Adds the grips for a gunner's hands, turned as those of the game's own gunners are on its guns.</summary>
	static void AddHands( VehicleTurret turret, MovingModel moving, string bone, Vector3 left, Vector3 right )
	{
		turret.LeftHand = moving.AddPoint( bone, "hand_left", left );
		turret.LeftHand.LocalRotation = Rotation.FromYaw( 74 );
		turret.RightHand = moving.AddPoint( bone, "hand_right", right );
		turret.RightHand.LocalRotation = Rotation.FromYaw( 109 );
	}

	VehicleGun AddGun( VehicleTurret turret, VehicleDefinition.GunDefinition definition, GameObject muzzle, string action )
	{
		var gun = AddGun( _root, _mountName, definition, muzzle, action );
		gun.Turret = turret;
		turret.Guns.Add( gun );
		return gun;
	}

	/// <summary>Adds a gun without a turret, such as one that is fixed to an aircraft.</summary>
	/// <param name="muzzle">The end of the barrel.</param>
	/// <param name="action">The button that fires it.</param>
	internal static VehicleGun AddGun(
		GameObject root, string mountName, VehicleDefinition.GunDefinition definition, GameObject muzzle, string action )
	{
		var gun = root.AddComponent<VehicleGun>();
		gun.MountName = mountName;
		gun.Muzzle = muzzle;
		gun.Action = action;
		gun.Title = definition.Title;
		gun.FireSound = definition.FireSound;
		gun.BoomSound = definition.BoomSound;
		gun.LoopSound = definition.LoopSound;
		gun.StopSound = definition.StopSound;
		gun.LoadSound = definition.LoadSound;
		gun.MuzzleFlash = definition.MuzzleFlash;
		gun.Tracer = definition.Tracer;
		gun.Casings = definition.Casings;
		gun.Capacity = definition.Capacity;
		gun.RoundsPerLoad = definition.RoundsPerLoad;
		gun.ReloadTime = definition.ReloadTime;
		gun.FireRate = definition.FireRate;
		gun.Damage = definition.Damage;
		gun.Spread = definition.Spread;
		gun.RecoilImpulse = definition.RecoilImpulse;
		gun.FlameReach = definition.FlameReach;
		gun.BlastRadius = definition.BlastRadius;
		gun.ShellSpeed = definition.ShellSpeed * Units.InchesPerMeter;
		gun.ShellsFall = definition.ShellsFall;
		gun.PiercingDamage = definition.PiercingDamage;
		gun.ShellModel = definition.ShellModel;
		gun.ShellTrail = definition.ShellTrail;
		gun.ExplosionType = definition.ExplosionType;
		gun.ShellsGlow = definition.ShellsGlow;
		gun.MissileAcceleration = definition.MissileAcceleration * Units.InchesPerMeter;
		gun.BurnTime = definition.BurnTime;
		return gun;
	}
}
