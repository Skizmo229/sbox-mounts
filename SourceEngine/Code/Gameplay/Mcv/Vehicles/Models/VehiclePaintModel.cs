using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Tells the painted panels of a vehicle from the rest, for textures that don't mark their paint.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Gives painted panels a material of their own, so that <see cref="VehiclePaint"/> can tint them without the rest.</summary>
	private static List<VehicleMesh> SeparatePanels( SourceGameMount mount, List<VehicleMesh> meshes, PaintShape paint )
	{
		var islands = new MeshIslands( meshes );
		var islandBounds = islands.ComputeBounds( meshes, _ => true );
		var separated = new List<VehicleMesh>();
		Material panels = null;
		for ( var i = 0; i < meshes.Count; i++ )
		{
			var mesh = meshes[i];
			var material = System.IO.Path.GetFileNameWithoutExtension( mesh.Material.Name );
			if ( !material.Equals( paint.MaterialName, StringComparison.OrdinalIgnoreCase ) )
			{
				separated.Add( mesh );
				continue;
			}

			// The middle of a triangle in the texture says what it shows.
			bool IsPanel( int corner )
			{
				var (a, b, c) = (mesh.Indices[corner], mesh.Indices[corner + 1], mesh.Indices[corner + 2]);
				var middle = (mesh.Vertices[a].texcoord + mesh.Vertices[b].texcoord + mesh.Vertices[c].texcoord) / 3;
				var (x, y) = (middle.x - MathF.Floor( middle.x ), middle.y - MathF.Floor( middle.y ));
				var size = islandBounds.TryGetValue( islands.GetIsland( i, a ), out var box )
					? MathF.Max( box.Size.x, MathF.Max( box.Size.y, box.Size.z ) ) : 0;
				bool IsIn( Vector4 area ) => x >= area.x && y >= area.y && x <= area.z && y <= area.w;
				return !paint.UnpaintedAreas.Any( IsIn ) && paint.Panels.Any( panel => size >= panel.Size && IsIn( panel.Area ) );
			}
			var corners = Enumerable.Range( 0, mesh.Indices.Length / 3 ).Select( triangle => triangle * 3 ).ToLookup( IsPanel );
			VehicleMesh Triangles( bool arePanels ) => mesh with
			{
				Indices = [.. corners[arePanels].SelectMany( corner => mesh.Indices.Skip( corner ).Take( 3 ) )]
			};

			// Keeping all triangles still drops the vertices that none of them uses.
			if ( corners[false].Any() ) separated.Add( Triangles( false ).Filter( _ => true ) );
			if ( !corners[true].Any() ) continue;
			// Not a copy: the engine gives a copy a name of its own, and goes back to that once it has cleaned up its memory. VehiclePaint
			// finds the panels by the name.
			panels ??= mount.CreateMaterialVariant( mesh.Material, mesh.Material.Name.Replace(
				paint.MaterialName, $"{paint.MaterialName}{VehiclePaint.PanelSuffix}", StringComparison.OrdinalIgnoreCase ) );
			separated.Add( Triangles( true ).Filter( _ => true ) with { Material = panels } );
		}
		return separated;
	}
}
