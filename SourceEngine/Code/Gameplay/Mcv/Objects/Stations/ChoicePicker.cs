using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Two lists side by side in a menu: the categories, each with what is chosen of it, and the choices of the category that is open.
/// </summary>
internal sealed class ChoicePicker<T>( Panel parent ) where T : class
{
	internal const string Style = """
		.shelves { flex-direction: column; width: 390px; flex-shrink: 0; overflow-y: scroll; }
		.group { font-size: 13px; font-weight: 700; opacity: 0.6; margin-top: 10px; margin-bottom: 4px; margin-left: 10px; flex-shrink: 0; }
		.shelf { flex-direction: row; align-items: center; height: 38px; flex-shrink: 0; padding-left: 10px; padding-right: 10px;
			border-radius: 6px; cursor: pointer; }
		.shelf:hover, .choice:hover { background-color: rgba( 255, 255, 255, 0.1 ); }
		.shelf.open { background-color: rgba( 255, 255, 255, 0.18 ); }
		.kind { font-size: 15px; width: 110px; flex-shrink: 0; opacity: 0.7; }
		.worn-now { font-size: 15px; font-weight: 600; flex-grow: 1; flex-shrink: 1;
			white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
		.choices { flex-direction: column; width: 330px; flex-shrink: 0; margin-left: 12px; padding: 6px; overflow-y: scroll;
			border-radius: 6px; background-color: rgba( 0, 0, 0, 0.35 ); }
		.choice { font-size: 15px; height: 34px; flex-shrink: 0; align-items: center; padding-left: 12px; padding-right: 8px;
			border-radius: 6px; cursor: pointer; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
		.choice.worn { font-weight: 700; color: #1a1d16; background-color: #c8d29a; }
		""";

	readonly Panel _categoryList = new( parent, "shelves" );
	readonly Panel _choiceList = new( parent, "choices" );
	readonly List<(Panel Row, Label Chosen)> _categoryRows = [];
	readonly List<Label> _choiceLabels = [];

	ChoiceCategory<T>[] _categories = [];
	/// <summary>What there is now.</summary>
	T _selected;
	string _openTitle;
	// What the two lists were last filled with.
	string _shownCategories, _shownChoices;

	internal Action<T> OnChosen { get; init; }
	internal Action<ChoiceCategory<T>> OnOpened { get; init; }

	internal ChoiceCategory<T> OpenCategory => _categories.First( category => category.Title == _openTitle );

	internal void Show( IEnumerable<ChoiceCategory<T>> categories, T selected )
	{
		(_categories, _selected) = ([.. categories], selected);
		if ( !_categories.Any( category => category.Title == _openTitle ) ) _openTitle = _categories[0].Title;
		RefreshCategories();
		RefreshChoices();
	}

	void Open( string title )
	{
		_openTitle = title;
		RefreshCategories();
		RefreshChoices();
		OnOpened?.Invoke( OpenCategory );
	}

	/// <summary>Only makes new rows if the categories have changed, so that they don't move under the mouse.</summary>
	void RefreshCategories()
	{
		var titles = string.Join( "\n", _categories.Select( category => category.Title ) );
		if ( _shownCategories != titles )
		{
			_shownCategories = titles;
			_categoryList.DeleteChildren( true );
			_categoryRows.Clear();
			string group = null;
			foreach ( var category in _categories )
			{
				if ( category.Group != group ) StationMenu.AddLabel( _categoryList, "group", (group = category.Group).ToUpperInvariant() );
				var row = new Panel( _categoryList, "shelf" );
				StationMenu.AddLabel( row, "kind", category.Title );
				_categoryRows.Add( (row, StationMenu.AddLabel( row, "worn-now", "" )) );
				row.AddEventListener( "onclick", () => Open( category.Title ) );
			}
		}
		for ( var i = 0; i < _categories.Length; i++ )
		{
			_categoryRows[i].Row.SetClass( "open", _categories[i].Title == _openTitle );
			_categoryRows[i].Chosen.Text = _categories[i].Choices.FirstOrDefault( choice => Equals( choice.Item, _selected ) ).Title;
		}
	}

	/// <summary>Only makes new rows if the choices have changed, so that the list stays where it was scrolled to.</summary>
	void RefreshChoices()
	{
		var choices = OpenCategory.Choices;
		var titles = string.Join( "\n", choices.Select( choice => $"{choice.Group} {choice.Title}" ).Prepend( _openTitle ) );
		if ( _shownChoices != titles )
		{
			_shownChoices = titles;
			_choiceList.DeleteChildren( true );
			_choiceList.ScrollOffset = 0;
			_choiceLabels.Clear();
			string group = null;
			for ( var i = 0; i < choices.Length; i++ )
			{
				if ( choices[i].Group is { } title && title != group )
					StationMenu.AddLabel( _choiceList, "group", (group = title).ToUpperInvariant() );
				var label = StationMenu.AddLabel( _choiceList, "choice", choices[i].Title );
				// The choice is looked up when it is clicked, because its item can have changed by then.
				var index = i;
				label.AddEventListener( "onclick", () => OnChosen?.Invoke( OpenCategory.Choices[index].Item ) );
				_choiceLabels.Add( label );
			}
		}
		for ( var i = 0; i < choices.Length; i++ ) _choiceLabels[i].SetClass( "worn", Equals( choices[i].Item, _selected ) );
	}
}
