namespace Source1.Mcv;

/// <summary>
/// A component of the Sandbox game that is added to a vehicle by its name. If the running game doesn't have it, nothing happens.
/// </summary>
internal sealed class SandboxComponent
{
	readonly TypeDescription _type;

	/// <summary>Null if the running game doesn't have it.</summary>
	internal Component Component { get; }

	internal SandboxComponent( GameObject owner, string typeName )
	{
		_type = Game.TypeLibrary.GetType<Component>( typeName );
		if ( _type is not null ) Component = owner.Components.Create( _type );
	}

	/// <summary>Sets a property.</summary>
	/// <param name="path">Name of the property, or the path to one of an object that a property holds, such as Engine.MaxSpeed.</param>
	internal SandboxComponent Set( string path, object value )
	{
		if ( Component is null ) return this;
		object target = Component;
		var names = path.Split( '.' );
		foreach ( var name in names[..^1] ) target = target is null ? null : Game.TypeLibrary.GetPropertyValue( target, name );
		if ( target is not null && !Game.TypeLibrary.SetProperty( target, names[^1], value ) )
			Log.Trace( $"{_type.Name} has no {path} to set." );
		return this;
	}

	internal void Disable()
	{
		if ( Component is not null ) Component.Enabled = false;
	}

	/// <summary>Moves something that the driver does to another button.</summary>
	/// <param name="property">The property that holds the button.</param>
	/// <param name="action">The input action, or an empty text for none.</param>
	internal void SetButton( string property, string action )
	{
		if ( Component is null || Game.TypeLibrary.GetPropertyValue( Component, property ) is not { } button ) return;
		// The button is a boxed struct, so the changed one has to be put back.
		Game.TypeLibrary.SetProperty( button, "Action", action );
		Game.TypeLibrary.SetProperty( Component, property, button );
	}

	/// <summary>Copies every setting from the same component of another object.</summary>
	/// <param name="except">Names of properties to leave as they are.</param>
	internal SandboxComponent CopyFrom( GameObject other, params string[] except )
	{
		if ( Component is null ) return this;
		if ( other?.Components.Get( _type.TargetType, FindMode.EverythingInSelf ) is not { } source ) return this;
		var settings = _type.Properties.Where( property => !except.Contains( property.Name )
			&& property.HasAttribute<PropertyAttribute>() && property.CanRead && property.CanWrite );
		foreach ( var property in settings ) property.SetValue( Component, property.GetValue( source ) );
		return this;
	}
}
