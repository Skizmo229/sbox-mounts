using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>Something to choose, and how everything would be with it.</summary>
/// <param name="Group">What it's listed under, if anything.</param>
internal readonly record struct Choice<T>( string Title, T Item, string Group = null );

/// <summary>Things of one kind, of which there is one at a time. That one is the choice whose item is what there is now.</summary>
/// <param name="OnHead">Whether they are best seen from close by.</param>
internal sealed record Shelf<T>( string Title, string Group, bool OnHead, Choice<T>[] Choices );

/// <summary>Two lists next to each other in a menu: the kinds of things there are, with what is chosen of each, and the choices of the one that is open.</summary>
internal sealed class ChoiceLists<T>( Panel parent ) where T : class
{
	internal const string Style = """
		.shelves { flex-direction: column; width: 390px; flex-shrink: 0; overflow-y: scroll; }
		.group { font-size: 13px; font-weight: 700; opacity: 0.6; margin-top: 10px; margin-bottom: 4px; margin-left: 10px; flex-shrink: 0; }
		.shelf { flex-direction: row; align-items: center; height: 38px; flex-shrink: 0; padding-left: 10px; padding-right: 10px; border-radius: 6px; cursor: pointer; }
		.shelf:hover, .choice:hover { background-color: rgba( 255, 255, 255, 0.1 ); }
		.shelf.open { background-color: rgba( 255, 255, 255, 0.18 ); }
		.kind { font-size: 15px; width: 110px; flex-shrink: 0; opacity: 0.7; }
		.worn-now { font-size: 15px; font-weight: 600; flex-grow: 1; flex-shrink: 1; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
		.choices { flex-direction: column; width: 330px; flex-shrink: 0; margin-left: 12px; padding: 6px; overflow-y: scroll; border-radius: 6px; background-color: rgba( 0, 0, 0, 0.35 ); }
		.choice { font-size: 15px; height: 34px; flex-shrink: 0; align-items: center; padding-left: 12px; padding-right: 8px; border-radius: 6px; cursor: pointer; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
		.choice.worn { font-weight: 700; color: #1a1d16; background-color: #c8d29a; }
		""";

	readonly Panel _kinds = new( parent, "shelves" ), _choices = new( parent, "choices" );
	readonly List<(Panel Row, Label Now)> _rows = [];
	readonly List<Label> _marks = [];
	Shelf<T>[] _shelves = [];
	T _now;
	string _open, _listedKinds, _listedChoices;

	/// <summary>Someone has picked a choice.</summary>
	internal Action<T> Chosen { get; init; }
	/// <summary>Someone has opened a kind.</summary>
	internal Action<Shelf<T>> Opened { get; init; }

	/// <summary>The kind that is open.</summary>
	internal Shelf<T> Open => _shelves.First( shelf => shelf.Title == _open );

	/// <summary>Shows what there is to choose, with what there is now marked.</summary>
	internal void Show( IEnumerable<Shelf<T>> shelves, T now )
	{
		(_shelves, _now) = ([.. shelves], now);
		if ( !_shelves.Any( shelf => shelf.Title == _open ) ) _open = _shelves[0].Title;
		ListKinds();
		ListChoices();
	}

	void Press( string title )
	{
		_open = title;
		ListKinds();
		ListChoices();
		Opened?.Invoke( Open );
	}

	/// <summary>The rows only change places when there are others.</summary>
	void ListKinds()
	{
		var names = string.Join( "\n", _shelves.Select( shelf => shelf.Title ) );
		if ( _listedKinds != names )
		{
			_listedKinds = names;
			_kinds.DeleteChildren( true );
			_rows.Clear();
			string group = null;
			foreach ( var shelf in _shelves )
			{
				if ( shelf.Group != group ) StandMenu.Write( _kinds, "group", (group = shelf.Group).ToUpperInvariant() );
				var row = new Panel( _kinds, "shelf" );
				StandMenu.Write( row, "kind", shelf.Title );
				_rows.Add( (row, StandMenu.Write( row, "worn-now", "" )) );
				row.AddEventListener( "onclick", () => Press( shelf.Title ) );
			}
		}
		for ( var i = 0; i < _shelves.Length; i++ )
		{
			_rows[i].Row.SetClass( "open", _shelves[i].Title == _open );
			_rows[i].Now.Text = _shelves[i].Choices.FirstOrDefault( choice => Equals( choice.Item, _now ) ).Title;
		}
	}

	/// <summary>A list that stays the same keeps its place.</summary>
	void ListChoices()
	{
		var choices = Open.Choices;
		var names = string.Join( "\n", choices.Select( choice => $"{choice.Group} {choice.Title}" ).Prepend( _open ) );
		if ( _listedChoices != names )
		{
			_listedChoices = names;
			_choices.DeleteChildren( true );
			_choices.ScrollOffset = 0;
			_marks.Clear();
			string group = null;
			for ( var i = 0; i < choices.Length; i++ )
			{
				var place = i;
				if ( choices[i].Group is { } title && title != group ) StandMenu.Write( _choices, "group", (group = title).ToUpperInvariant() );
				var mark = StandMenu.Write( _choices, "choice", choices[i].Title );
				mark.AddEventListener( "onclick", () => Chosen?.Invoke( Open.Choices[place].Item ) );
				_marks.Add( mark );
			}
		}
		for ( var i = 0; i < choices.Length; i++ ) _marks[i].SetClass( "worn", Equals( choices[i].Item, _now ) );
	}
}
