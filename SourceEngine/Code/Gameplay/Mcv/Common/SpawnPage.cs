namespace Source1.Mcv;

/// <summary>A page of the Sandbox game's spawn menu with some of what this mount has, sorted under headings.</summary>
/// <param name="Name">The name of the page's file, without an extension.</param>
/// <param name="Title">What the menu calls the page.</param>
/// <param name="Description">What is on the page.</param>
/// <param name="Icon">The name of a Material icon.</param>
/// <param name="Sections">The headings in the order of the page, each with what is under it.</param>
internal sealed record SpawnPage( string Name, string Title, string Description, string Icon, SpawnSection[] Sections );

/// <summary>A heading on a page of the spawn menu, and what is under it.</summary>
internal sealed record SpawnSection( string Title, SpawnItem[] Items );

/// <summary>Something to spawn: its name on the page, and the path of its prefab.</summary>
internal readonly record struct SpawnItem( string Title, string Path );
