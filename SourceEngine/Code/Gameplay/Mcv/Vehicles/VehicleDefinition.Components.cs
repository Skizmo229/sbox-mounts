namespace Source1.Mcv;

/// <summary>What the rest of this class uses to add objects, models and components to a vehicle.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>Path that one of this mount's models is loaded from.</summary>
	static string ModelPath( string mount, string path ) => $"mount://{mount}/{path}.vmdl";

	/// <summary>Adds an empty object at a place on its parent.</summary>
	static GameObject AddPoint( GameObject parent, string name, Transform place ) => new( parent, true, name ) { LocalTransform = place };

	/// <summary>Draws one of the mount's models on an object.</summary>
	static SkinnedModelRenderer AddRenderer( GameObject holder, string model )
	{
		var renderer = holder.AddComponent<SkinnedModelRenderer>();
		renderer.Model = Model.Load( model );
		renderer.UseAnimGraph = false;
		return renderer;
	}

	/// <summary>A part of the vehicle that moves by itself, with a model of its own.</summary>
	/// <param name="Renderer">What draws the model.</param>
	/// <param name="Bones">The object of each bone, by the bone's name.</param>
	/// <param name="Rest">Where each bone rests on the vehicle.</param>
	sealed record MovingModel( SkinnedModelRenderer Renderer, Dictionary<string, GameObject> Bones, Dictionary<string, Vector3> Rest )
	{
		/// <summary>Adds an empty object at a place on the vehicle that goes along with a bone.</summary>
		public GameObject AddPoint( string bone, string name, Vector3 place ) =>
			VehicleDefinition.AddPoint( Bones[bone], name, new( place - Rest[bone] ) );
	}

	/// <summary>Adds a part that moves by itself.</summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="name">Name of the object that gets the model.</param>
	/// <param name="shape">The bones of the model, each after the one that it hangs from.</param>
	/// <param name="model">Path that the model is loaded from.</param>
	static MovingModel AddMovingModel( GameObject root, string name, VehicleShape.Bone[] shape, string model )
	{
		var holder = AddPoint( root, name, Transform.Zero );
		// The renderer takes these objects on as the bones of its model, because they are there before it is.
		var bones = new Dictionary<string, GameObject>();
		var rest = shape.ToDictionary( bone => bone.Name, bone => bone.Rest.Position );
		foreach ( var bone in shape )
		{
			var (parent, origin) = bone.Parent is null ? (holder, Vector3.Zero) : (bones[bone.Parent], rest[bone.Parent]);
			bones[bone.Name] = AddPoint( parent, bone.Name, new( bone.Rest.Position - origin ) );
		}
		var renderer = AddRenderer( holder, model );
		renderer.CreateBoneObjects = true;
		return new( renderer, bones, rest );
	}

	/// <summary>Adds a box that shots hit and that nothing else touches.</summary>
	/// <param name="root">The vehicle, which takes the damage.</param>
	/// <param name="box">The box on the vehicle.</param>
	/// <param name="on">The part that the box moves with, if it isn't the vehicle itself.</param>
	/// <param name="rest">Where that part rests on the vehicle.</param>
	static void AddTarget( GameObject root, BBox box, GameObject on = null, Vector3 rest = default )
	{
		var target = AddPoint( on ?? root, "target", new( box.Center - rest ) ).AddComponent<ManualHitbox>();
		target.Shape = ManualHitbox.HitboxShape.Box;
		target.CenterB = box.Size;
		target.Target = root;
	}

	/// <summary>A component of an object that is being put together. All its components count as switched off until that is done.</summary>
	static T Own<T>( GameObject root ) where T : Component => root.Components.Get<T>( FindMode.EverythingInSelf );

	/// <summary>A component of the Sandbox game on an object that is being put together, by its name.</summary>
	static Component Find( GameObject root, string name ) => Game.TypeLibrary.GetType<Component>( name ) is { } type
		? root.Components.Get( type.TargetType, FindMode.EverythingInSelf ) : null;

	/// <summary>
	/// Sets a property of an object of the Sandbox game, or one of an object that a property holds, such as Steering.DegreesFast.
	/// </summary>
	static void Set( object target, string path, object value )
	{
		var names = path.Split( '.' );
		foreach ( var name in names[..^1] ) target = target is null ? null : Game.TypeLibrary.GetPropertyValue( target, name );
		if ( target is not null && !Game.TypeLibrary.SetProperty( target, names[^1], value ) )
			Log.Trace( $"There is no {path} to set." );
	}

	/// <summary>
	/// A component of the Sandbox game that is added to a vehicle by its name. Nothing happens for one that the running game doesn't have.
	/// </summary>
	sealed class Part
	{
		readonly TypeDescription _type;
		public Component Component { get; }

		public Part( GameObject owner, string name )
		{
			_type = Game.TypeLibrary.GetType<Component>( name );
			if ( _type is not null ) Component = owner.Components.Create( _type );
		}

		/// <summary>Sets a property, or one of an object that a property holds, such as Engine.MaxSpeed.</summary>
		public Part Set( string path, object value )
		{
			if ( Component is null ) return this;
			object target = Component;
			var names = path.Split( '.' );
			foreach ( var name in names[..^1] ) target = Game.TypeLibrary.GetPropertyValue( target, name );
			if ( target is not null && !Game.TypeLibrary.SetProperty( target, names[^1], value ) )
				Log.Trace( $"{_type.Name} has no {path} to set." );
			return this;
		}

		/// <summary>Moves something that the driver does to another button. Without a name, no button does it.</summary>
		public void SetButton( string input, string action )
		{
			if ( Component is null || Game.TypeLibrary.GetPropertyValue( Component, input ) is not { } button ) return;
			// The button is a struct, so the changed one has to be put back.
			Game.TypeLibrary.SetProperty( button, "Action", action );
			Game.TypeLibrary.SetProperty( Component, input, button );
		}

		/// <summary>Copies every setting from the same component of another object, except for some.</summary>
		public Part CopyFrom( GameObject other, params string[] except )
		{
			if ( Component is null ) return this;
			if ( other?.Components.Get( _type.TargetType, FindMode.EverythingInSelf ) is not { } source ) return this;
			var settings = _type.Properties.Where( property => !except.Contains( property.Name )
				&& property.HasAttribute<PropertyAttribute>() && property.CanRead && property.CanWrite );
			foreach ( var property in settings ) property.SetValue( Component, property.GetValue( source ) );
			return this;
		}
	}
}
