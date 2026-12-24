using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>One thing that can be chosen in a menu.</summary>
/// <param name="Item">How everything would be with this choice, such as the whole outfit with another hat.</param>
/// <param name="Group">The heading that the choice is under, if any.</param>
internal readonly record struct Choice<T>( string Title, T Item, string Group = null );

/// <summary>
/// Things of one kind, of which exactly one is chosen, such as hats. That is the choice whose item is the same as what there is now.
/// </summary>
/// <param name="Group">The heading that the kind is under.</param>
/// <param name="OnHead">Whether these things are on the head, and are best seen from near.</param>
internal sealed record Shelf<T>( string Title, string Group, bool OnHead, Choice<T>[] Choices );

/// <summary>
/// Two lists side by side in a menu. The left one has the kinds of things, each with what is chosen of it. The right one has
/// the choices of the kind that is open.
/// </summary>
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

	/// <summary>The two lists.</summary>
	readonly Panel _kinds = new( parent, "shelves" ), _choices = new( parent, "choices" );
	/// <summary>The rows of the left list, each with the label that says what is chosen.</summary>
	readonly List<(Panel Row, Label Now)> _rows = [];
	/// <summary>The choices in the right list.</summary>
	readonly List<Label> _marks = [];
	Shelf<T>[] _shelves = [];
	/// <summary>What there is now.</summary>
	T _now;
	/// <summary>The title of the kind that is open, and the titles that the two lists were last filled with.</summary>
	string _open, _listedKinds, _listedChoices;

	/// <summary>Is called when someone picks a choice.</summary>
	internal Action<T> Chosen { get; init; }
	/// <summary>Is called when someone opens a kind.</summary>
	internal Action<Shelf<T>> Opened { get; init; }

	/// <summary>The kind that is open.</summary>
	internal Shelf<T> Open => _shelves.First( shelf => shelf.Title == _open );

	/// <summary>Fills the lists with what there is to choose, and marks what there is now.</summary>
	internal void Show( IEnumerable<Shelf<T>> shelves, T now )
	{
		(_shelves, _now) = ([.. shelves], now);
		if ( !_shelves.Any( shelf => shelf.Title == _open ) ) _open = _shelves[0].Title;
		ListKinds();
		ListChoices();
	}

	/// <summary>Opens a kind.</summary>
	void Press( string title )
	{
		_open = title;
		ListKinds();
		ListChoices();
		Opened?.Invoke( Open );
	}

	/// <summary>
	/// Fills the left list. Its rows are only made anew if there are other kinds than before, so that they don't move under the mouse.
	/// </summary>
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

	/// <summary>
	/// Fills the right list. A list with the same choices as before isn't made anew, so that it stays where it was scrolled to.
	/// </summary>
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
				// The listeners look the choice up when they are clicked, because its item can have changed by then.
				var place = i;
				if ( choices[i].Group is { } title && title != group )
					StandMenu.Write( _choices, "group", (group = title).ToUpperInvariant() );
				var mark = StandMenu.Write( _choices, "choice", choices[i].Title );
				mark.AddEventListener( "onclick", () => Chosen?.Invoke( Open.Choices[place].Item ) );
				_marks.Add( mark );
			}
		}
		for ( var i = 0; i < choices.Length; i++ ) _marks[i].SetClass( "worn", Equals( choices[i].Item, _now ) );
	}
}
