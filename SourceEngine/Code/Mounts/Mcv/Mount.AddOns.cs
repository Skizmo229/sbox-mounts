using System;

namespace Source1.Mcv;

/// <summary>
/// Reads weapons that an s&amp;box add-on brings in this game's own formats. The add-on has a folder mcv_content with VPK archives, named
/// *_dir.vpk like the game's. Their files add to the game's, and never replace one. An archive's sounds are listed in
/// scripts/[archive's name]_sounds.txt, in the format of the game's sound scripts. See Docs/AddOns.md in the gameplay's folder.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	const string AddOnFolder = "mcv_content";
	const string ArchiveEnding = "_dir.vpk";

	/// <param name="Files">The files of the running game, which include those of its add-ons.</param>
	/// <param name="Archives">Paths of the archives in them.</param>
	sealed record AddOnContent( BaseFileSystem Files, string[] Archives );

	/// <summary>What the add-ons of the running game have for this mount. Null until a game with such an add-on has started.</summary>
	static AddOnContent _addOns;
	/// <summary>What the mount's current index was made with.</summary>
	AddOnContent _indexedAddOns;
	bool _isIndexStarted;

	/// <summary>
	/// Finds the content of the add-ons that a game starts with. The menu may have used the mount before that game, or a game with other
	/// add-ons. In that case the mount starts over, which is safe as long as the game's scene hasn't loaded anything yet.
	/// </summary>
	internal static void UseAddOns( BaseFileSystem files )
	{
		string[] archives = files.DirectoryExists( AddOnFolder )
			? [.. files.FindFile( AddOnFolder, "*" + ArchiveEnding ).Order( StringComparer.OrdinalIgnoreCase ).Select( name => $"{AddOnFolder}/{name}" )]
			: [];
		// Scenes of the menu run beside the game's and don't see its add-ons, which are still in use then.
		if ( archives.Length == 0 && (_addOns is null || _addOns.Archives.All( _addOns.Files.FileExists )) ) return;
		if ( _addOns?.Files == files && archives.SequenceEqual( _addOns.Archives ) ) return;
		_addOns = archives.Length > 0 ? new( files, archives ) : null;
		if ( Mounted is { _isIndexStarted: true } mount && mount._indexedAddOns != _addOns ) _ = mount.RefreshInternal();
	}

	/// <summary>Only runs once the mount is indexed, which is the first time that something needs it.</summary>
	IEnumerable<ContentSource> FindAddOnContent()
	{
		_isIndexStarted = true;
		_indexedAddOns = _addOns;
		foreach ( var path in _indexedAddOns?.Archives ?? [] )
			yield return new( _indexedAddOns.Files, path, IsArchive: true );
	}

	private protected override IEnumerable<string> AdditionalSoundScripts => _indexedAddOns?.Archives.Select( path =>
		$"scripts/{path[(AddOnFolder.Length + 1)..^ArchiveEnding.Length]}_sounds.txt" ) ?? [];
}
