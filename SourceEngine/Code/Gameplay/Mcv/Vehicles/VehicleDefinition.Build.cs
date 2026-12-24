using System;

namespace Source1.Mcv;

/// <summary>Puts a vehicle, a trailer or a gun by itself together as an entity that players can place.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>The entity of the vehicle's guns alone, with their seats, to be put on something else. It isn't listed anywhere.</summary>
	internal EntityDefinition GunEntity( string mount ) => new( mount, EntityKind.Building, Name, Title, Shape.Path, null )
	{
		Build = p =>
		{
			var around = new BBox( new Vector3( -40, -40, 0 ), new Vector3( 40, 40, 60 ) );
			for ( var i = 0; i < Mounts.Length; i++ ) AddMount( p.Root, mount, i, around );
			VehicleGunSettings.AddTo( p.Root );
		}
	};

	/// <summary>The entity of the vehicle. A game that can't drive it only gets it parked.</summary>
	internal EntityDefinition Entity( string mount ) => new( mount, EntityKind.Building, Name, Title, Shape.Whole.Path, null )
	{
		Build = p =>
		{
			if ( CanDrive )
			{
				Build( p.Root, mount );
				FinishBike( p.Root, mount );
			}
			else p.Root.AddComponent<Prop>().Model = Model.Load( ModelPath( mount, Shape.Whole.Path ) );
			(MenuPicture.Vehicle with { Zoom = PictureZoom }).Set( p.Root );
		}
	};

	/// <summary>Puts a vehicle together that can be driven.</summary>
	void Build( GameObject root, string mount )
	{
		if ( Shape.Trailer is not null )
		{
			BuildTrailer( root, mount );
			return;
		}
		root.NetworkMode = NetworkMode.Object;
		// The renderer takes these objects on as the model's bones if they are there before it is. What is in them moves along with the
		// bones.
		var steering = AddPoint( AddPoint( root, VehicleShape.Body, Transform.Zero ), VehicleShape.Steering, Transform.Zero );
		var model = Model.Load( ModelPath( mount, Shape.Path ) );
		// The wheels can hang lower than the ground.
		var bounds = model.Bounds;
		AddBody( root, model );

		var crew = root.AddComponent<VehicleCrew>();
		var cycle = Shape.Cycle is { } half ? AddMovingModel( root, "cycle", half.Bones, ModelPath( mount, half.Path ) ) : null;
		// Whoever steers a long-tail walks its tiller around as it swings, so their place goes with the motor.
		var swinging = Shape.Motor is { } motorShape ? AddPoint( root, "motor", new( motorShape.Pivot ) ) : cycle?.Bones[CycleShape.Frame];
		AddSeats( root, mount, crew, swinging, bounds );
		AddPaint( root, mount );
		var health = AddHealth( root, mount, crew );

		var stock = GameObject.GetPrefab( Stock );
		var vehicle = new Part( root, Vehicle );
		AddTuning( vehicle );
		vehicle.Set( "Seat", crew.Driver );
		// The boost is set to nothing. It gets no button either, so that nothing comes of it when somebody turns it up in the settings.
		vehicle.SetButton( "Boost", "" );
		var hull = Shape.Hull is null ? null : AddHull( root, vehicle, mount );
		var (motor, hands) = Oars is not null ? (null, AddOars( root, hull, mount ))
			: Shape.Motor is not null ? AddMotor( root, swinging, hull, mount )
			: default;
		if ( Shape.Tracks is not null ) AddTracks( root, vehicle, mount );
		else if ( hull is null ) AddRunningGear( root, vehicle );
		if ( Shape.Spade is not null ) AddSpade( root, vehicle, crew, mount );
		if ( Shape.Lift is not null ) AddLift( root, crew, mount );
		AddDisplay( root, vehicle, crew, health, hull );
		AddGrips( vehicle, root, steering, hands );
		AddTandem( root );
		AddCamera( root, stock, bounds );

		// Oars only make a sound where they go in and out of the water, and nothing on a rowed boat gives light.
		if ( Oars is not null ) return;
		var sounds = AddSounds( root, stock, vehicle );
		if ( cycle is not null )
		{
			FinishCycle( root, cycle );
			return;
		}
		AddEngine( root, mount, vehicle, hull );
		if ( Exhaust is { } pipe ) AddExhaust( root, mount, pipe, vehicle, sounds, hull, motor );
		// The Sandbox game's button for the horn fires the guns here.
		if ( Turret is not null || Mounts.Length > 0 ) sounds.SetButton( "Horn", "Reload" );
		if ( !IsDark ) AddLights( root, stock, vehicle );
	}

	/// <summary>Puts a trailer together, which has no engine and nobody to drive it, only wheels and something to pull it by.</summary>
	void BuildTrailer( GameObject root, string mount )
	{
		root.NetworkMode = NetworkMode.Object;
		var model = Model.Load( ModelPath( mount, Shape.Path ) );
		var renderer = AddBody( root, model );
		var health = AddHealth( root, mount, crew: null );
		if ( Shape.Trailer.IsFixed )
		{
			AddGunCrew( root, mount, health, model.Bounds );
			return;
		}

		var trailer = root.AddComponent<VehicleTrailer>();
		trailer.MassCenter = MassCenter;
		var isSingle = Shape.FrontWheel == Shape.RearWheel;
		trailer.Axles = isSingle ? [Shape.RearWheel] : [Shape.FrontWheel, Shape.RearWheel];
		trailer.Bones = isSingle ? ["wheel_rl", "wheel_rr"] : ["wheel_fl", "wheel_fr", "wheel_rl", "wheel_rr"];
		(trailer.Radius, trailer.Width) = (Shape.WheelRadius, Shape.WheelWidth);
		(trailer.Eye, trailer.IsSemi) = (Shape.Trailer.Eye, Shape.Trailer.IsSemi);
		(trailer.Body, trailer.Title) = (renderer, Load is null ? Title : $"{Title}, {Load}");
		trailer.TowHeight = Shape.Trailer.TowHeight > 0 ? Shape.Trailer.TowHeight : Shape.Trailer.Eye.z;
		if ( Shape.Trailer.FoldsPath is { } folds )
		{
			var legs = AddMovingModel( root, "legs", Shape.Trailer.FoldBones, ModelPath( mount, folds ) );
			trailer.Legs = [.. Shape.Trailer.Folds.Select( ( _, i ) => legs.Bones[TrailerShape.FoldBone( i )] )];
			trailer.Folds = [.. Shape.Trailer.Folds.Select( fold => new Vector4( fold.Axis, fold.Degrees ) )];
			trailer.Feet = [.. Shape.Trailer.Feet];
			trailer.Raises = [.. Shape.Trailer.Folds.Select( fold => fold.Up )];
		}
		AddGunCrew( root, mount, health, model.Bounds );
		if ( Shape.Trailer.Path is { } path )
		{
			var drawbar = AddMovingModel( root, "drawbar_model", Shape.Trailer.Bones, ModelPath( mount, path ) );
			trailer.Drawbar = drawbar.Bones[TrailerShape.DrawbarBone];
		}
	}

	/// <summary>Adds the guns of something that is towed or only stands there, and the seats of whoever is at them.</summary>
	void AddGunCrew( GameObject root, string mount, VehicleHealth health, BBox bounds )
	{
		if ( Turret is null && Mounts.Length == 0 ) return;
		var crew = root.AddComponent<VehicleCrew>();
		crew.Passengers =
		[
			.. Turret is null ? [] : AddTurret( root, mount, null, bounds ),
			.. Mounts.Select( ( _, i ) => AddMount( root, mount, i, bounds ) )
		];
		health.Crew = crew;
		VehicleGunSettings.AddTo( root );
	}

	/// <summary>Adds the body's model, which is drawn, solid, and has the vehicle's mass.</summary>
	/// <returns>What draws the model.</returns>
	SkinnedModelRenderer AddBody( GameObject root, Model model )
	{
		root.AddComponent<Prop>().Model = model;
		var renderer = root.AddComponent<SkinnedModelRenderer>();
		renderer.Model = model;
		renderer.UseAnimGraph = false;
		renderer.CreateBoneObjects = true;
		var solid = root.AddComponent<ModelCollider>();
		solid.Model = model;
		// Wet and smooth, a boat slides back off a bank that it ran up.
		if ( IsBoat ) solid.Friction = 0.05f;
		var body = root.AddComponent<Rigidbody>();
		body.MassOverride = Shape.Mass;
		if ( Shape.Trailer is null ) body.EnhancedCcd = true;
		return renderer;
	}

	/// <summary>Adds what the vehicle takes damage with.</summary>
	VehicleHealth AddHealth( GameObject root, string mount, VehicleCrew crew )
	{
		root.AddComponent<PropDamage>();
		var health = root.AddComponent<VehicleHealth>();
		health.Crew = crew;
		health.WreckYaw = Shape.Yaw;
		health.Charred = [.. Shape.Wreck.Where( piece => piece.Charred ).Select( piece => ModelPath( mount, piece.Path ) )];
		return health;
	}

	/// <summary>Adds the seats and guns, and says where the vehicle can tow something.</summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="mount">Name of the mount.</param>
	/// <param name="crew">Gets the seats.</param>
	/// <param name="swinging">The part that the driver's seat swings around with, or null if it doesn't.</param>
	/// <param name="bounds">Box around the vehicle.</param>
	void AddSeats( GameObject root, string mount, VehicleCrew crew, GameObject swinging, BBox bounds )
	{
		var driverHolder = swinging is null ? null
			: AddPoint( swinging, "driver_seat", new( -(Shape.Cycle?.Pivot ?? Shape.Motor.Pivot) ) );
		crew.Driver = AddSeat( root, "driver_seat", "Drive", Driver, bounds, on: driverHolder );
		crew.Passengers =
		[
			.. Turret is null ? [] : AddTurret( root, mount, crew.Driver, bounds ),
			.. Mounts.Select( ( _, i ) => AddMount( root, mount, i, bounds ) ),
			.. Passengers.Select( ( seat, i ) => AddSeat( root, $"passenger_seat_{i + 1}", "Ride", seat, bounds ) )
		];
		VehicleGunSettings.AddTo( root );
		crew.Inside =
		[
			.. Inside.Select( ( seat, i ) => AddSeat( root, $"inside_seat_{i + 1}", "Ride inside", seat, bounds, isInside: true ) )
		];
		crew.Hatch = Hatch;
		// Anything with four wheels or tracks can tow something. Its frame ends where the vehicle does.
		crew.CanTow = !IsBoat && Bike is null && Shape.Cycle is null;
		crew.FifthWheel = FifthWheel;
		crew.Hitch = new( bounds.Mins.x - 1, 0, 0 );
	}

	/// <summary>Adds the paint whose color a player can change.</summary>
	void AddPaint( GameObject root, string mount )
	{
		if ( Shape.Paint is not { } coat ) return;
		var paint = root.AddComponent<VehiclePaint>();
		paint.PaintColor = paint.Own = coat.Own;
		paint.Base = coat.Base;
		paint.Material = coat.Panels.Length > 0 ? coat.Material + VehiclePaint.PanelSuffix : coat.Material;
		paint.Repainted = coat.Repainted is null ? null : $"mount://{mount}/materials/models/props_vehicles/{coat.Repainted}.vmt.vmat";
	}

	/// <summary>Adds what the crew sees of the vehicle on their screens.</summary>
	void AddDisplay( GameObject root, Part vehicle, VehicleCrew crew, VehicleHealth health, VehicleHull hull )
	{
		var display = root.AddComponent<VehicleDisplay>();
		display.Vehicle = vehicle.Component;
		display.Crew = crew;
		display.Health = health;
		display.Name = Title;
		display.Facts = Facts;
		display.MaxRpm = MaxRpm;
		display.RedLine = ShiftRpm;
		display.Hull = hull;
	}

	/// <summary>Adds what moves the wheels of two rear axles.</summary>
	void AddTandem( GameObject root )
	{
		if ( Shape.TandemWheels is not { Length: > 0 } wheels ) return;
		var tandem = root.AddComponent<VehicleTandem>();
		tandem.Radius = Shape.WheelRadius;
		tandem.Wheels = wheels.ToDictionary( wheel => wheel.Name, wheel => wheel.Hub );
	}

	/// <summary>
	/// Adds the Sandbox game's camera. Its settings are for the size of a jeep, so it goes further back for anything longer or higher.
	/// </summary>
	void AddCamera( GameObject root, GameObject stock, BBox bounds )
	{
		var longer = MathF.Max( bounds.Size.x - 150, 0 );
		var higher = MathF.Max( (Roof > 0 ? Roof : bounds.Maxs.z) - 76, 0 );
		new Part( root, Camera ).CopyFrom( stock )
			.Set( "Distance", 230 + longer )
			.Set( "Height", 120 + higher + longer * 0.2f )
			.Set( "LookHeight", 75 + higher * 0.6f );
	}
}
