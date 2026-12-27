namespace Source1.Mcv;

/// <summary>A page of the Sandbox game's spawn menu with some of what this mount has.</summary>
/// <param name="Name">The page's file name, without an extension.</param>
/// <param name="Icon">The name of a Material icon.</param>
internal sealed record SpawnPage( string Name, string Title, string Description, string Icon, SpawnSection[] Sections );

/// <summary>A heading on a page, and what is under it.</summary>
internal sealed record SpawnSection( string Title, SpawnItem[] Items );

/// <summary>Something to spawn, by the path of its prefab.</summary>
internal readonly record struct SpawnItem( string Title, string Path );
