using System;
using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>
	/// The brown paper shell that the old shotguns throw out. The game only has the red plastic one as a model of its own, and throws that
	/// out of every shotgun. This takes the shell that the player puts into the gun, from the gun's view model.
	/// </summary>
	internal sealed class PaperShellLoader : ResourceLoader<SourceGameMount>
	{
		/// <summary>Path of the finished model, for <see cref="WeaponScriptData.Shell"/>.</summary>
		internal const string ModelPath = "models/weapons/shells/shell_12g_paper";

		/// <summary>The shotguns whose view models have paper shells, by the files of those.</summary>
		static readonly string[] Shotguns = ["v_izh43", "v_izh43_sog", "v_dual_izh43", "v_m1897", "v_vcshotgun"];

		internal static bool IsFor( string viewModel ) => viewModel is not null
			&& Shotguns.Contains( System.IO.Path.GetFileNameWithoutExtension( viewModel ), StringComparer.OrdinalIgnoreCase );

		protected override object Load() => SourceModelBuilder.BuildPaperShell( Host, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>See <see cref="PaperShellLoader"/>.</summary>
		internal static Model BuildPaperShell( SourceGameMount mount, string name )
		{
			const string Gun = "models/weapons/v_izh43.mdl", Bone = "Shell01", ShellMaterial = "shells_big_additional";
			// The view model's shell is a little bigger than the game's empty one.
			const float Scale = 0.91f;
			var (mdl, vtx, _) = mount.ReadSourceModel( Gun ).Source;
			var bone = Enumerable.Range( 0, mdl.BoneCount ).First( i => mdl.GetBoneName( i ).Equals( Bone, StringComparison.OrdinalIgnoreCase ) );
			var materials = new MaterialSlots( new( mount, Gun ), mdl, vtx );
			var builder = Model.Builder.WithName( name );
			for ( var part = 0; part < mdl.BodyPartCount; part++ )
			{
				if ( mdl.GetBodyPart( part ).NumModels == 0 ) continue;
				for ( var i = 0; i < mdl.GetModel( part, 0 ).NumMeshes; i++ )
				{
					var slot = mdl.GetMesh( part, 0, i ).Material;
					var material = System.IO.Path.GetFileNameWithoutExtension( mdl.GetMaterialName( mdl.GetSkinMaterial( slot, 0 ) ) );
					if ( !material.Equals( ShellMaterial, StringComparison.OrdinalIgnoreCase ) ) continue;
					var (vertices, indices) = ReadRigidPart( vtx, part, i, bone );
					if ( indices.Length == 0 ) continue;
					var center = BBox.FromPoints( vertices.Select( vertex => vertex.position ) ).Center;
					for ( var v = 0; v < vertices.Length; v++ ) vertices[v].position = (vertices[v].position - center) * Scale;
					var bounds = BBox.FromPoints( vertices.Select( vertex => vertex.position ) );
					var mesh = new Mesh( materials.Get( slot, 0 ) ) { Bounds = bounds };
					mesh.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
					mesh.CreateIndexBuffer( indices.Length, indices );
					return CreateStillModel( builder, [mesh], bounds );
				}
			}
			throw new InvalidDataException( $"{Gun} has no shell." );
		}

		/// <summary>Reads the triangles that go with one bone, where the file has them.</summary>
		private static (SkinnedVertex[] Vertices, int[] Indices) ReadRigidPart( VtxFile vtx, int bodyPart, int mesh, int bone )
		{
			var all = new int[vtx.GetIndexCount( bodyPart, 0, 0, mesh )];
			if ( all.Length < 3 ) return ([], []);
			vtx.GetIndices( bodyPart, 0, 0, mesh, all );
			var source = vtx.GetVertices( bodyPart, 0, 0, mesh );
			var tangents = vtx.GetTangents( bodyPart, 0, 0, mesh );
			var kept = new Dictionary<int, int>();
			var vertices = new List<SkinnedVertex>();
			var indices = new List<int>();
			for ( var corner = 0; corner < all.Length; corner += 3 )
			{
				if ( source[all[corner]].BoneWeights.Bone0 != bone ) continue;
				// The engine wants the corners of a triangle in the opposite order.
				foreach ( var index in new[] { all[corner], all[corner + 2], all[corner + 1] } )
				{
					if ( !kept.TryGetValue( index, out var own ) )
					{
						kept.Add( index, own = vertices.Count );
						var vertex = source[index];
						// All weight is on bone 0.
						vertices.Add( new SkinnedVertex( vertex.Position, vertex.Normal, tangents.IsEmpty ? default : tangents[index],
							new Vector2( vertex.TexCoordX, vertex.TexCoordY ), default, new Color32( 255, 0, 0, 0 ) ) );
					}
					indices.Add( own );
				}
			}
			return ([.. vertices], [.. indices]);
		}
	}
}
