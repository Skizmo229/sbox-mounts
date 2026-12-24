namespace Source1.Mcv;

/// <summary>What pushes a boat or a swimming vehicle through the water, and how that is added.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>
	/// The water jets of a boat, or the propeller or the tracks that push it as they do. <see cref="HullShape"/> says where they are.
	/// </summary>
	public sealed record JetDrive
	{
		/// <summary>How many engines there are.</summary>
		public required int Engines { get; init; }
		/// <summary>The share of the push that is left going astern.</summary>
		public float Astern { get; init; } = 0.45f;
		/// <summary>Whether a steering key by itself turns the boat where it is.</summary>
		public bool TurnsWhereItIs { get; init; } = true;
		/// <summary>What the facts say drives the boat, for one without water jets.</summary>
		public string Kind { get; init; }
		/// <summary>What the facts say about how the boat stops.</summary>
		public string Stopping { get; init; } = "A few boat lengths";
		/// <summary>What the facts say about how the boat turns.</summary>
		public string Turning { get; init; } = "In its own length";
		/// <summary>How much water all jets move together at full power, in cubic meters per second.</summary>
		public required float Flow { get; init; }
		/// <summary>The share of the engines' power that ends up in that water.</summary>
		public required float PumpShare { get; init; }
		/// <summary>Degrees that the jets turn to steer.</summary>
		public required float Deflection { get; init; }
		/// <summary>How deep the real boat is in the water with all its load, in feet.</summary>
		public required float Draft { get; init; }
	}

	/// <summary>The oars of a boat, and whoever rows them. <see cref="OarShape"/> says where they are.</summary>
	public sealed record Rowing
	{
		/// <summary>Power that the rower can keep up, in watts.</summary>
		public required float Watts { get; init; }
		/// <summary>Strokes per minute that this power takes.</summary>
		public required float StrokeRate { get; init; }
		/// <summary>Degrees that the oars swing back and forth in a stroke.</summary>
		public float Sweep { get; init; } = 15;
		/// <summary>Degrees that the oars tip to lift the blades out of the water.</summary>
		public float Lift { get; init; } = 11;
		/// <summary>How deep the real boat is in the water with all its load, in feet.</summary>
		public required float Draft { get; init; }
	}

	/// <summary>Adds what floats the vehicle and pushes it through the water, and the wake that it leaves.</summary>
	VehicleHull AddHull( GameObject root, Part vehicle, string mount )
	{
		root.Tags.Add( VehicleHull.NoWaterTag );
		var hull = root.AddComponent<VehicleHull>();
		hull.Vehicle = vehicle.Component;
		hull.Sections = [.. Shape.Hull.Sections];
		hull.Nozzles = [.. Shape.Hull.Nozzles];
		hull.Intake = Shape.Hull.Intake;
		(hull.Skims, hull.Grip, hull.FormDrag, hull.Keel) = (Shape.Hull.Skims, Shape.Hull.Grip, Shape.Hull.FormDrag, Shape.Hull.Keel);
		(hull.IsAmphibious, hull.WaterSpeed, hull.ModelScale) = (!IsBoat, WaterSpeed, Shape.Hull.ModelScale);
		(hull.Horsepower, hull.MaxRpm, hull.DragArea) = (Horsepower, MaxRpm, DragArea);
		if ( Jets is { } jets )
		{
			(hull.Flow, hull.PumpShare, hull.Deflection) = (jets.Flow, jets.PumpShare, jets.Deflection);
			(hull.AsternShare, hull.TurnsWhereItIs) = (jets.Astern, jets.TurnsWhereItIs);
		}
		if ( Oars is { } oars )
		{
			var shape = Shape.Oars;
			(hull.RowingPower, hull.StrokeRate) = (oars.Watts, oars.StrokeRate);
			hull.Blades = [.. new[] { 0, 1 }.Select( side => shape.Turning( side ) + shape.Lying( side ).Forward * shape.Reach )];
		}
		var wake = root.AddComponent<VehicleWake>();
		wake.Hull = hull;
		wake.MountName = mount;
		return hull;
	}

	/// <summary>Adds the oars, and the hands that row them.</summary>
	/// <returns>The left hand, which rows the right oar, and the right hand, which rows the left one.</returns>
	(GameObject Left, GameObject Right) AddOars( GameObject root, VehicleHull hull, string mount )
	{
		var shape = Shape.Oars;
		var model = Model.Load( ModelPath( mount, shape.Path ) );
		var oars = root.AddComponent<VehicleOars>();
		(oars.Hull, oars.Wake, oars.MountName) = (hull, root.GetComponent<VehicleWake>(), mount);
		(oars.Sweep, oars.Lift, oars.Tip) = (Oars.Sweep, Oars.Lift, shape.Length - shape.Back);
		foreach ( var side in new[] { 0, 1 } )
		{
			var rest = shape.Lying( side );
			var oar = AddPoint( root, side == 0 ? "oar_left" : "oar_right", new( shape.Turning( side ), rest ) );
			var renderer = oar.AddComponent<SkinnedModelRenderer>();
			renderer.Model = model;
			renderer.UseAnimGraph = false;
			oars.Oars.Add( oar );
			oars.Rest.Add( rest );
			oars.Inboard.Add( shape.Inboard( side ) );
			var hand = new Transform( shape.Holding( side ), GripFromAbove );
			oars.Hands.Add( AddPoint( root, side == 0 ? "hand_right" : "hand_left", hand ) );
		}
		return (oars.Hands[1], oars.Hands[0]);
	}

	/// <summary>Adds a long-tail's motor, its propeller, and the hands on its tiller.</summary>
	/// <param name="root">The boat.</param>
	/// <param name="motor">The object that swings around on the stern.</param>
	/// <param name="hull">What drives the boat.</param>
	/// <param name="mount">Name of the mount.</param>
	/// <returns>The object that swings around, and where the hands are.</returns>
	(GameObject Motor, (GameObject Left, GameObject Right) Hands) AddMotor(
		GameObject root, GameObject motor, VehicleHull hull, string mount )
	{
		var shape = Shape.Motor;
		AddRenderer( motor, ModelPath( mount, shape.Path ) );
		var propeller = AddPoint( motor, "propeller", new( shape.Hub - shape.Pivot, Rotation.LookAt( shape.Shaft ) ) );
		AddRenderer( propeller, ModelPath( mount, shape.PropellerPath ) );
		var turning = root.AddComponent<VehicleMotor>();
		(turning.Hull, turning.Motor, turning.Propeller, turning.Hub) = (hull, motor, propeller, shape.Hub);
		if ( shape.Fuel is { } fuel ) AddHose( root, motor, fuel );
		var left = AddPoint( motor, "hand_left", new( shape.LeftHand - shape.Pivot, GripFromAbove ) );
		var right = AddPoint( motor, "hand_right", new( shape.RightHand - shape.Pivot, GripFromAbove ) );
		return (motor, (left, right));
	}

	/// <summary>Adds the hose that brings fuel to a long-tail's motor.</summary>
	void AddHose( GameObject root, GameObject motor, Hose fuel )
	{
		var hose = new GameObject( root, true, "fuel_hose" );
		var line = hose.AddComponent<LineRenderer>();
		line.UseVectorPoints = true;
		line.VectorPoints = [fuel.Start, fuel.End];
		// The width of a line is the distance from its middle to either side.
		line.Width = fuel.Thickness / 2;
		line.Color = fuel.Color;
		line.Opaque = true;
		line.CastShadows = true;
		line.Face = SceneLineObject.FaceMode.Camera;
		var sagging = hose.AddComponent<VehicleHose>();
		(sagging.From, sagging.Start, sagging.Leaving) = (motor, fuel.Start - Shape.Motor.Pivot, fuel.Leaving);
		(sagging.End, sagging.Entering, sagging.Length) = (fuel.End, fuel.Entering, fuel.Length);
	}
}
