using System;
using System.Globalization;

namespace Source1;

// How the entities affect each other: outputs that fire, and the inputs that they send.
public sealed partial class MapTrains
{
	readonly record struct PendingInput( float Time, OutputConnection Connection, string Value );

	readonly HashSet<TrainEntity> _disabled = [];
	readonly Dictionary<TrainEntity, float> _counterValues = [];
	/// <summary>Seconds until each timer's next output.</summary>
	readonly Dictionary<TrainEntity, float> _timerRemaining = [];
	/// <summary>Connections that fire once and have done so.</summary>
	readonly HashSet<OutputConnection> _firedConnections = [];
	readonly List<PendingInput> _pendingInputs = [];

	void SendPendingInputs()
	{
		for ( var i = 0; i < _pendingInputs.Count; i++ )
		{
			var (time, connection, value) = _pendingInputs[i];
			if ( time > _simulatedTime ) continue;
			_pendingInputs.RemoveAt( i-- );
			SendInput( connection, value );
		}
	}

	void RunTimers( float seconds )
	{
		foreach ( var timer in _timerRemaining.Keys.ToArray() )
		{
			if ( _disabled.Contains( timer ) || (_timerRemaining[timer] -= seconds) > 0 ) continue;
			_timerRemaining[timer] += MathF.Max( timer.Interval, MaxTimeStep );
			FireOutput( timer, "OnTimer" );
		}
	}

	void FireOutput( TrainEntity entity, string output, string value = "" )
	{
		foreach ( var connection in entity.Connections )
		{
			if ( !connection.Output.Equals( output, StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( connection.FiresOnce && !_firedConnections.Add( connection ) ) continue;
			var parameter = string.IsNullOrEmpty( connection.Parameter ) ? value : connection.Parameter;
			if ( connection.Delay > 0 ) _pendingInputs.Add( new( _simulatedTime + connection.Delay, connection, parameter ) );
			else SendInput( connection, parameter );
		}
	}

	void SendInput( OutputConnection connection, string value )
	{
		var input = connection.Input.ToLowerInvariant();
		float.TryParse( value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number );
		foreach ( var entity in Entities )
			if ( IsNamed( entity, connection.Target ) ) SendInput( entity, input, number );
		if ( input == "setparent" ) MoveToTrain( connection.Target, value );
	}

	/// <summary>Props of this name go on with another train, from where they are.</summary>
	void MoveToTrain( string propName, string trainName )
	{
		if ( !_trains.TryGetValue( trainName, out var train ) || _attachments is null ) return;
		for ( var i = 0; i < CarriedProps.Count; i++ )
		{
			if ( !propName.Equals( CarriedProps[i].Name, StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( _attachments[i].Train is { } previous )
				_attachments[i] = new( train, train.Transform.ToLocal( previous.Transform.ToWorld( _attachments[i].Offset ) ) );
		}
	}

	void SendInput( TrainEntity entity, string input, float number )
	{
		if ( input == "disable" ) _disabled.Add( entity );
		else if ( input == "enable" )
		{
			if ( _disabled.Remove( entity ) && entity.Kind == TrainEntityKind.Timer ) _timerRemaining[entity] = entity.Interval;
		}
		else if ( entity.Kind == TrainEntityKind.Train ) ApplyTrainInput( entity, input, number );
		else if ( _disabled.Contains( entity ) ) return;
		else if ( entity.Kind == TrainEntityKind.Relay && input == "trigger" ) FireOutput( entity, "OnTrigger" );
		else if ( entity.Kind == TrainEntityKind.Counter ) ApplyCounterInput( entity, input, number );
		else if ( entity.Kind == TrainEntityKind.Sound && input == "playsound" ) PlaySound( entity );
	}

	void ApplyTrainInput( TrainEntity entity, string input, float number )
	{
		if ( !_trains.TryGetValue( entity.Name, out var train ) ) return;
		train.Speed = input switch
		{
			"startforward" => entity.MaxSpeed,
			"startbackward" => -entity.MaxSpeed,
			"stop" => 0,
			// Both take a fraction of the full speed. Only the second one can turn the train around.
			"setspeed" => entity.MaxSpeed * number.Clamp( 0, 1 ) * (train.Speed < 0 ? -1 : 1),
			"setspeeddir" => entity.MaxSpeed * number.Clamp( -1, 1 ),
			_ => train.Speed
		};
	}

	void ApplyCounterInput( TrainEntity entity, string input, float number )
	{
		var value = input switch
		{
			"add" => _counterValues[entity] + number,
			"subtract" => _counterValues[entity] - number,
			"setvalue" => number,
			_ => float.NaN
		};
		if ( float.IsNaN( value ) ) return;
		_counterValues[entity] = entity.Max > entity.Min ? value.Clamp( entity.Min, entity.Max ) : value;
		FireOutput( entity, "OutValue", _counterValues[entity].ToString( CultureInfo.InvariantCulture ) );
	}

	/// <summary>Silent while a loaded scene catches up.</summary>
	void PlaySound( TrainEntity entity )
	{
		if ( ElapsedTime - _simulatedTime < 1 && SoundFile.Load( entity.SoundPath ) is { } sound ) Sound.PlayFile( sound );
	}
}
