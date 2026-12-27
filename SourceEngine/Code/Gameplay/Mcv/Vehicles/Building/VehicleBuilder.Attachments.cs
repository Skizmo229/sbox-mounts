namespace Source1.Mcv;

/// <summary>Adds the spade of a self-propelled gun and the lift of a forklift.</summary>
internal sealed partial class VehicleBuilder
{
	/// <summary>
	/// Adds the spade that holds the vehicle while it fires. This comes after the turret and the tracks, which have to know of it.
	/// </summary>
	void AddSpade()
	{
		var shape = _shape.Spade;
		var moving = AddMovingModel( "spade", shape.Bones, shape.Path );
		var spade = _root.AddComponent<VehicleSpade>();
		spade.MountName = _mountName;
		spade.Vehicle = _vehicle.Component;
		spade.Crew = _crew;
		spade.Blade = moving.Bones[SpadeShape.BladeBone];
		spade.Cylinders = [.. SpadeShape.CylinderBones.Select( bone => moving.Bones[bone] )];
		spade.Rods = [.. SpadeShape.RodBones.Select( bone => moving.Bones[bone] )];
		spade.Hinge = shape.Hinge;
		spade.CylinderPivot = shape.CylinderPivot;
		spade.RodPin = shape.RodPin;
		spade.LoweredAngle = shape.LoweredAngle;
		spade.LoweredEdge = shape.LoweredEdge;
		foreach ( var part in shape.Solids )
		{
			AddHitbox( part, spade.Blade, shape.Hinge );
			var solid = AddPoint( _root, "spade_solid", new( part.Center ) ).AddComponent<BoxCollider>();
			solid.Scale = part.Size;
			spade.Solids.Add( solid );
		}
		if ( _root.Components.Get<VehicleTurret>( FindMode.EverythingInSelf ) is { } turret )
		{
			spade.Turret = turret;
			turret.Spade = spade;
		}
		if ( _tracks is not null ) _tracks.Spade = spade;
	}

	/// <summary>Adds the forks and the mast of a forklift.</summary>
	void AddLift()
	{
		var shape = _shape.Lift;
		var moving = AddMovingModel( "lift", shape.Bones, shape.Path );
		var lift = _root.AddComponent<VehicleLift>();
		lift.Crew = _crew;
		lift.Forks = moving.Bones[LiftShape.ForkBone];
		lift.Mast = moving.Bones[LiftShape.MastBone];
		lift.MaxHeight = shape.MaxHeight;
		// All solid boxes but the last one are the tines. A load is right on top of them.
		var tines = BBox.FromPoints( shape.Solids.SkipLast( 1 ).SelectMany( part => part.Corners ) );
		lift.LoadSpace = new( tines.Mins.WithZ( tines.Maxs.z ), tines.Maxs + Vector3.Up * 3 );
		foreach ( var part in shape.Solids )
			moving.AddPoint( LiftShape.ForkBone, "fork_solid", part.Center ).AddComponent<BoxCollider>().Scale = part.Size;
	}
}
