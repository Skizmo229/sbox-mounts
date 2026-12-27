namespace Source1.Mcv;

/// <summary>Adds what floats a vehicle and pushes it through the water: the hull, oars, or the motor of a long-tail boat.</summary>
internal sealed partial class VehicleBuilder
{
	/// <summary>Adds the hull and its wake.</summary>
	void AddHull()
	{
		var shape = _shape.Hull;
		_root.Tags.Add( VehicleHull.NoWaterTag );
		_hull = _root.AddComponent<VehicleHull>();
		_hull.Vehicle = _vehicle.Component;
		_hull.Sections = [.. shape.Sections];
		_hull.Nozzles = [.. shape.Nozzles];
		_hull.Intake = shape.Intake;
		_hull.IsPlaningHull = shape.IsPlaningHull;
		_hull.LateralDragScale = shape.LateralDragScale;
		_hull.FormDragScale = shape.FormDragScale;
		_hull.HasKeel = shape.HasKeel;
		_hull.IsAmphibious = !_definition.IsBoat;
		_hull.WaterSpeedMph = _definition.WaterSpeedMph;
		_hull.ModelScale = shape.ModelScale;
		_hull.Horsepower = _definition.Horsepower;
		_hull.MaxRpm = _definition.MaxRpm;
		_hull.DragArea = _definition.DragArea;
		if ( _definition.Jets is { } jets )
		{
			_hull.PumpFlow = jets.PumpFlow;
			_hull.PumpEfficiency = jets.PumpEfficiency;
			_hull.MaxDeflection = jets.MaxDeflection;
			_hull.AsternThrustFraction = jets.AsternThrustFraction;
			_hull.CanTurnInPlace = jets.CanTurnInPlace;
		}
		if ( _definition.Oars is { } rowing )
		{
			var oars = _shape.Oars;
			_hull.RowingPower = rowing.PowerWatts;
			_hull.StrokeRate = rowing.StrokeRate;
			_hull.Blades = [.. new[] { 0, 1 }.Select( side =>
				oars.PivotPosition( side ) + oars.RestRotation( side ).Forward * oars.PivotToBlade )];
		}
		var wake = _root.AddComponent<VehicleWake>();
		wake.Hull = _hull;
		wake.MountName = _mountName;
	}

	/// <summary>Adds the oars, and the grips on them.</summary>
	/// <returns>The left hand, which rows the right oar, and the right hand, which rows the left one.</returns>
	(GameObject Left, GameObject Right) AddOars()
	{
		var shape = _shape.Oars;
		var oars = _root.AddComponent<VehicleOars>();
		oars.Hull = _hull;
		oars.Wake = _root.GetComponent<VehicleWake>();
		oars.MountName = _mountName;
		oars.Sweep = _definition.Oars.Sweep;
		oars.Lift = _definition.Oars.Lift;
		oars.TipDistance = shape.Length - shape.PivotToHandleEnd;
		foreach ( var side in new[] { 0, 1 } )
		{
			var rest = shape.RestRotation( side );
			var oar = AddPoint( _root, side == 0 ? "oar_left" : "oar_right", new( shape.PivotPosition( side ), rest ) );
			AddRenderer( oar, shape.Path );
			oars.Oars.Add( oar );
			oars.RestRotations.Add( rest );
			oars.InboardLengths.Add( shape.InboardLength( side ) );
			var hand = new Transform( shape.HandPosition( side ), OverhandGrip );
			oars.Hands.Add( AddPoint( _root, side == 0 ? "hand_right" : "hand_left", hand ) );
		}
		return (oars.Hands[1], oars.Hands[0]);
	}

	/// <summary>Adds a long-tail boat's motor and propeller.</summary>
	/// <returns>The grips on its tiller.</returns>
	(GameObject Left, GameObject Right) AddLongTailMotor()
	{
		var shape = _shape.LongTailMotor;
		AddRenderer( _motor, shape.Path );
		var propellerPlace = new Transform( shape.PropellerCenter - shape.Pivot, Rotation.LookAt( shape.ShaftDirection ) );
		var propeller = AddPoint( _motor, "propeller", propellerPlace );
		AddRenderer( propeller, shape.PropellerPath );
		var motor = _root.AddComponent<VehicleLongTailMotor>();
		motor.Hull = _hull;
		motor.Motor = _motor;
		motor.Propeller = propeller;
		motor.PropellerCenter = shape.PropellerCenter;
		if ( shape.FuelHose is { } hose ) AddFuelHose( hose );
		var left = AddPoint( _motor, "hand_left", new( shape.LeftHand - shape.Pivot, OverhandGrip ) );
		var right = AddPoint( _motor, "hand_right", new( shape.RightHand - shape.Pivot, OverhandGrip ) );
		return (left, right);
	}

	/// <summary>Adds the hose that brings fuel to a long-tail boat's motor.</summary>
	void AddFuelHose( HoseShape shape )
	{
		var holder = new GameObject( _root, true, "fuel_hose" );
		var line = holder.AddComponent<LineRenderer>();
		line.UseVectorPoints = true;
		line.VectorPoints = [shape.Start, shape.End];
		// The width of a line is measured from its middle to either side.
		line.Width = shape.Thickness / 2;
		line.Color = shape.Color;
		line.Opaque = true;
		line.CastShadows = true;
		line.Face = SceneLineObject.FaceMode.Camera;
		var hose = holder.AddComponent<VehicleHose>();
		hose.StartObject = _motor;
		hose.Start = shape.Start - _shape.LongTailMotor.Pivot;
		hose.StartDirection = shape.StartDirection;
		hose.End = shape.End;
		hose.EndDirection = shape.EndDirection;
		hose.Length = shape.Length;
	}
}
