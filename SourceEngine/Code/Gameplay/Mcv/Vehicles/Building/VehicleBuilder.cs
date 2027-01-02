using System;

namespace Source1.Mcv;

/// <summary>
/// Makes the prefab of a vehicle, a trailer or a gun with its seats from a <see cref="VehicleDefinition"/>. The Sandbox game's own vehicle
/// does the driving: it finds the ground under each wheel, and has the engine, gears, brakes, steering, lights, sounds, and the driver's
/// hands and feet. Other games load this mount without having any of that, so its components are only added by name, through
/// <see cref="SandboxComponent"/>. This mount adds the rest: seats, guns, tracks, boats, bikes.
/// </summary>
internal sealed partial class VehicleBuilder
{
	// Components of the Sandbox game that a vehicle is made of.

	const string VehicleTypeName = "FourWheelVehicle";
	const string CameraTypeName = "VehicleCamera";
	const string SoundsTypeName = "VehicleSounds";
	const string LightsTypeName = "VehicleLights";
	/// <summary>
	/// The vehicle that the Sandbox game comes with. Its camera, lights and sounds are copied: the horn, the tires and what it bumps into,
	/// but not the engine.
	/// </summary>
	const string StockPrefab = "vehicles/buggy/buggy.prefab";
	/// <summary>The button for the horn of a vehicle whose driver needs the mouse buttons for something else.</summary>
	internal const string HornAction = "Reload";

	readonly VehicleDefinition _definition;
	readonly VehicleShape _shape;
	readonly GameObject _root;
	/// <summary>Name of the content mount that the models, sounds and particles come from.</summary>
	readonly string _mountName;

	// What has been added so far, for the parts that refer to it. Null for a vehicle without it.

	/// <summary>Box around the body's model. It reaches below the ground, for wheels that hang down.</summary>
	BBox _bounds;
	SkinnedModelRenderer _renderer;
	VehicleBulletMarks _bulletMarks;
	GameObject _bodyBone, _steeringBone;
	VehicleCrew _crew;
	VehicleHealth _health;
	SandboxComponent _vehicle, _camera, _sounds, _lights;
	VehicleHull _hull;
	/// <summary>The long-tail motor, which swings around on the stern.</summary>
	GameObject _motor;
	VehicleTracks _tracks;
	VehicleExhaust _exhaust;

	/// <summary>Whether the game that is running has the components that a vehicle is driven with. Only the Sandbox game does.</summary>
	internal static bool CanBuild => Game.TypeLibrary.GetType<Component>( VehicleTypeName ) is not null;

	internal VehicleBuilder( VehicleDefinition definition, GameObject root, string mountName )
	{
		_definition = definition;
		_shape = definition.Shape;
		_root = root;
		_mountName = mountName;
	}

	/// <summary>Adds only the model of the whole vehicle, for a game that can't drive it.</summary>
	internal void BuildParked() => _root.AddComponent<Prop>().Model = LoadModel( _shape.Whole.Path );

	/// <summary>Adds only the guns out in the open, with their seats.</summary>
	internal void BuildGuns()
	{
		_bounds = new( new Vector3( -40, -40, 0 ), new Vector3( 40, 40, 60 ) );
		for ( var i = 0; i < _definition.Mounts.Length; i++ ) AddMount( i );
		VehicleGunSettings.AddTo( _root );
	}

	/// <summary>Builds a vehicle that can be driven, or a trailer.</summary>
	internal void Build()
	{
		if ( _shape.Trailer is not null )
		{
			BuildTrailer();
			return;
		}
		_root.NetworkMode = NetworkMode.Object;
		// The renderer takes objects that are there before it is as the model's bones, so whatever is in them moves along.
		_bodyBone = AddPoint( _root, VehicleShape.BodyBone, Transform.Zero );
		_steeringBone = AddPoint( _bodyBone, VehicleShape.SteeringWheelBone, Transform.Zero );
		AddBody();

		_crew = _root.AddComponent<VehicleCrew>();
		var cyclo = _shape.Cyclo is { } half ? AddMovingModel( "cycle", half.Bones, half.Path ) : null;
		_motor = _shape.LongTailMotor is { } motor ? AddPoint( _root, "motor", new( motor.Pivot ) ) : null;
		AddSeats( _motor ?? cyclo?.Bones[CycloShape.FrameBone] );
		AddPaint();
		AddHealth();

		var stock = GameObject.GetPrefab( StockPrefab );
		_vehicle = new SandboxComponent( _root, VehicleTypeName );
		TuneVehicle();
		_vehicle.Set( "Seat", _crew.Driver );
		// The boost is set to nothing. Without a button, nothing comes of it when somebody turns it up in the settings.
		_vehicle.SetButton( "Boost", "" );
		if ( _shape.Hull is not null ) AddHull();
		var hands = _definition.Oars is not null ? AddOars() : _motor is not null ? AddLongTailMotor() : default;
		if ( _shape.Tracks is not null ) AddTracks();
		else if ( _hull is null ) AddDrivetrain();
		if ( _shape.Spade is not null ) AddSpade();
		if ( _shape.Lift is not null ) AddLift();
		AddDisplay();
		AddDriverGrips( hands );
		AddTandemAxles();
		AddCamera( stock );

		// Oars only make a sound where they go in and out of the water, and nothing on a rowed boat gives light.
		if ( _definition.Oars is not null ) return;
		AddSounds( stock );
		if ( cyclo is not null )
		{
			FinishCyclo( cyclo );
			return;
		}
		AddEngineSound();
		if ( _definition.Exhaust is { } pipe ) AddExhaust( pipe );
		// The Sandbox game's button for the horn fires the guns or raises the forks here.
		if ( _definition.Turret is not null || _definition.Mounts.Length > 0 || _shape.Lift is not null )
			_sounds.SetButton( "Horn", HornAction );
		if ( !_definition.HasNoLights ) AddLights( stock );
		if ( _definition.Bike is { } bike ) FinishBike( bike );
	}

	/// <summary>Builds a trailer or a towed gun, which has no engine and no driver.</summary>
	void BuildTrailer()
	{
		_root.NetworkMode = NetworkMode.Object;
		AddBody();
		AddHealth();
		var shape = _shape.Trailer;
		if ( shape.IsFixed )
		{
			AddGunsAndCrew();
			return;
		}

		var trailer = _root.AddComponent<VehicleTrailer>();
		trailer.MassCenter = _definition.MassCenter;
		var hasOneAxle = _shape.FrontWheel == _shape.RearWheel;
		trailer.Axles = hasOneAxle ? [_shape.RearWheel] : [_shape.FrontWheel, _shape.RearWheel];
		trailer.WheelBones = hasOneAxle ? ["wheel_rl", "wheel_rr"] : ["wheel_fl", "wheel_fr", "wheel_rl", "wheel_rr"];
		trailer.WheelRadius = _shape.WheelRadius;
		trailer.WheelWidth = _shape.WheelWidth;
		trailer.TowEye = shape.TowEye;
		trailer.IsSemi = shape.IsSemi;
		trailer.Renderer = _renderer;
		trailer.Title = _definition.Cargo is null ? _definition.Title : $"{_definition.Title}, {_definition.Cargo}";
		trailer.TowHeight = shape.TowHeight > 0 ? shape.TowHeight : shape.TowEye.z;
		if ( shape.LegsPath is { } legsPath )
		{
			var legs = AddMovingModel( "legs", shape.LegBones, legsPath );
			trailer.Legs = [.. shape.Legs.Select( ( _, i ) => legs.Bones[TrailerShape.LegBone( i )] )];
			trailer.LegFolds = [.. shape.Legs.Select( leg => new Vector4( leg.Axis, leg.Degrees ) )];
			trailer.LegFeet = [.. shape.Feet];
			trailer.LegRaises = [.. shape.Legs.Select( leg => leg.Raise )];
		}
		// The legs of a gun and the tips of some drawbars have no collision, so whoever looks there would be looking at nothing.
		var towEye = AddPoint( _root, "tow_eye", new( shape.TowEye ) ).AddComponent<BoxCollider>();
		towEye.IsTrigger = true;
		towEye.Scale = VehicleTrailer.LookTolerance * 1.5f;
		AddGunsAndCrew();
		if ( shape.DrawbarPath is { } drawbarPath )
			trailer.Drawbar = AddMovingModel( "drawbar_model", shape.DrawbarBones, drawbarPath ).Bones[TrailerShape.DrawbarBone];
	}

	/// <summary>Adds the guns of something that is towed or only stands there, and their seats.</summary>
	void AddGunsAndCrew()
	{
		if ( _definition.Turret is null && _definition.Mounts.Length == 0 ) return;
		_crew = _root.AddComponent<VehicleCrew>();
		_crew.Passengers =
		[
			.. _definition.Turret is null ? [] : AddTurret(),
			.. _definition.Mounts.Select( ( _, i ) => AddMount( i ) )
		];
		_health.Crew = _crew;
		VehicleGunSettings.AddTo( _root );
	}

	/// <summary>Adds the body, which is drawn, solid, and has the vehicle's mass.</summary>
	void AddBody()
	{
		var model = LoadModel( _shape.Path );
		_bounds = model.Bounds;
		_root.AddComponent<Prop>().Model = model;
		_renderer = _root.AddComponent<SkinnedModelRenderer>();
		_renderer.Model = model;
		_renderer.UseAnimGraph = false;
		_renderer.CreateBoneObjects = true;
		_bulletMarks = _root.AddComponent<VehicleBulletMarks>();
		_bulletMarks.Body = _renderer;
		var solid = _root.AddComponent<ModelCollider>();
		solid.Model = model;
		// Wet and smooth: a boat slides back off a bank that it ran up.
		if ( _definition.IsBoat ) solid.Friction = 0.05f;
		var body = _root.AddComponent<Rigidbody>();
		body.MassOverride = _shape.Mass;
		if ( _shape.Trailer is null ) body.EnhancedCcd = true;
	}

	/// <summary>Adds what the vehicle takes damage with.</summary>
	void AddHealth()
	{
		_root.AddComponent<PropDamage>();
		_health = _root.AddComponent<VehicleHealth>();
		_health.Crew = _crew;
		_health.WreckYaw = _shape.Yaw;
		_health.CharredModels = [.. _shape.Wreck.Where( piece => piece.NeedsCharring ).Select( piece => ModelPath( piece.Path ) )];
	}

	void AddPaint()
	{
		if ( _shape.Paint is not { } shape ) return;
		var paint = _root.AddComponent<VehiclePaint>();
		paint.PaintColor = paint.OriginalColor = shape.OriginalColor;
		paint.TextureColor = shape.TextureColor;
		paint.MaterialName = shape.Panels.Length > 0 ? shape.MaterialName + VehiclePaint.PanelSuffix : shape.MaterialName;
		paint.RepaintMaterial = shape.RepaintMaterial is null ? null
			: $"mount://{_mountName}/materials/models/props_vehicles/{shape.RepaintMaterial}.vmt.vmat";
	}

	/// <summary>Adds what the crew sees of the vehicle on their screens.</summary>
	void AddDisplay()
	{
		var display = _root.AddComponent<VehicleDisplay>();
		display.Vehicle = _vehicle.Component;
		display.Crew = _crew;
		display.Health = _health;
		display.VehicleName = _definition.Title;
		display.Facts = VehicleFacts.For( _definition );
		display.MaxRpm = _definition.MaxRpm;
		display.RedlineRpm = _definition.ShiftRpm;
		display.Hull = _hull;
	}

	/// <summary>
	/// Adds the Sandbox game's camera. Its settings are for the size of a jeep, so it goes farther back for anything longer or higher.
	/// </summary>
	void AddCamera( GameObject stock )
	{
		var extraLength = MathF.Max( _bounds.Size.x - 150, 0 );
		var extraHeight = MathF.Max( (_definition.RoofHeight > 0 ? _definition.RoofHeight : _bounds.Maxs.z) - 76, 0 );
		_camera = new SandboxComponent( _root, CameraTypeName ).CopyFrom( stock )
			.Set( "Distance", 230 + extraLength )
			.Set( "Height", 120 + extraHeight + extraLength * 0.2f )
			.Set( "LookHeight", 75 + extraHeight * 0.6f );
	}

	/// <summary>Path that one of the mount's models is loaded from.</summary>
	string ModelPath( string path ) => $"mount://{_mountName}/{path}.vmdl";

	Model LoadModel( string path ) => Model.Load( ModelPath( path ) );

	/// <summary>Draws one of the mount's models on an object.</summary>
	SkinnedModelRenderer AddRenderer( GameObject holder, string path )
	{
		var renderer = holder.AddComponent<SkinnedModelRenderer>();
		renderer.Model = LoadModel( path );
		renderer.UseAnimGraph = false;
		return renderer;
	}

	/// <summary>Adds a part that moves by itself.</summary>
	/// <param name="name">Name of the object that gets the model.</param>
	MovingModel AddMovingModel( string name, VehicleShape.Bone[] bones, string path )
	{
		var holder = AddPoint( _root, name, Transform.Zero );
		var moving = new MovingModel( holder, bones );
		// The bones have to be there before the renderer, which then takes them as the bones of its model.
		moving.Renderer = AddRenderer( holder, path );
		moving.Renderer.CreateBoneObjects = true;
		return moving;
	}

	/// <summary>Adds an empty object at a place on its parent.</summary>
	internal static GameObject AddPoint( GameObject parent, string name, Transform place ) =>
		new( parent, true, name ) { LocalTransform = place };

	/// <summary>Adds a box that shots hit and that nothing else touches. The damage goes to the vehicle.</summary>
	/// <param name="box">The box on the vehicle.</param>
	/// <param name="parent">The part that the box moves with, if it isn't the vehicle itself.</param>
	/// <param name="parentRest">Where that part rests on the vehicle.</param>
	void AddHitbox( BBox box, GameObject parent = null, Vector3 parentRest = default )
	{
		var hitbox = AddPoint( parent ?? _root, "target", new( box.Center - parentRest ) ).AddComponent<ManualHitbox>();
		hitbox.Shape = ManualHitbox.HitboxShape.Box;
		hitbox.CenterB = box.Size;
		hitbox.Target = _root;
	}

	GameObject FindChild( string name ) => _root.Children.FirstOrDefault( child => child.Name == name );
}
