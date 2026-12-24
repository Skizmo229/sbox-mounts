using System;
using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>Builds the model of a soldier for the spawn menu's picture.</summary>
	internal sealed class SoldierPictureLoader( SoldierPicture picture ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SourceModelBuilder.BuildSoldier( (MilitaryConflictVietnam)Host, picture, Path );
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>
		/// Puts a soldier, what they wear and their weapon together in one model that needs no animation. The soldier
		/// stands as in the first frame of the pose that they hold the weapon in. Everything else goes where the bones that
		/// it has in common with the soldier are.
		/// </summary>
		internal static Model BuildSoldier( MilitaryConflictVietnam mount, SoldierPicture who, string name )
		{
			var section = who.Army.Section;
			var loadouts = mount.UsualLoadoutsOf( who.Army );
			var body = mount.ReadSourceModel( who.Face, animated: true );
			var weapon = mount.FindWeaponScript( null, null, null, $"weapon_{who.Weapon}" ) as ScriptWeapon;
			MdlFile.ImportedAnimation Clip( string hold ) => hold is null ? null : body.Animations?.Clips
				.FirstOrDefault( clip => clip.Name.Equals( $"{hold}_aim_idle", StringComparison.OrdinalIgnoreCase ) );
			// A frame has the model's own bones first, and behind those some that the animation places the
			// feet with, which aren't needed here.
			var pose = (Clip( weapon?.PlayerAnimationExtension ) ?? Clip( "rifle" ))?.ReadFrames().Frames is [var frame, ..]
				? frame[..body.Source.Mdl.Bones.Length] : null;

			var builder = Model.Builder.WithName( name );
			// The places of all vertices, for the size of the model.
			var bounds = new List<Vector3>();
			var meshes = new List<Mesh>();
			var bones = GetBoneTransforms( body.Source.Mdl, pose );
			// Where each of the soldier's bones is, by its name.
			var places = new Dictionary<string, Transform>( StringComparer.OrdinalIgnoreCase );
			for ( var i = 0; i < bones.Length; i++ ) places.TryAdd( body.Source.Mdl.GetBoneName( i ), bones[i] );

			var equipment = loadouts?.Equipment( section, who.Role, [$"weapon_{who.Weapon}", $"weapon_{who.Equipment}"], false ) ?? 0;
			Add( who.Face, body, bones, who.Uniform is null ? 0 : loadouts?.UniformSkin( section, who.Uniform ) ?? 0,
				part => part.Equals( "equipment", StringComparison.OrdinalIgnoreCase ) ? equipment : 0 );
			if ( who.Hat is not null && loadouts?.Hat( section, who.Hat ) is { } hat
				&& loadouts.HatSkin( section, who.Hat, who.Uniform ) is >= 0 and var skin ) Wear( hat, skin, _ => 0 );
			if ( weapon?.WorldModel is { } held )
				Wear( held, weapon.Skin, part => weapon.Parts.GetValueOrDefault( part ) );

			var space = BBox.FromPoints( bounds );
			// The soldier stands on their own feet, even if the soles reach a little below them.
			space.Mins.z = 0;
			// The spawn menu turns a model that is longer than it is wide, and the soldier would face sideways. So the box is made wider.
			if ( (space.Size.x - space.Size.y) / 2 + 1 is > 0 and var room )
			{
				space.Mins.y -= room;
				space.Maxs.y += room;
			}
			return Create( builder, meshes, space );

			// Adds a model that hangs on the soldier's bones, if the game has it.
			void Wear( string path, int skin, Func<string, int> choice )
			{
				if ( mount.GetContentPath( path ) is null ) return;
				var source = mount.ReadSourceModel( path );
				Add( path, source, MergeBones( source.Source.Mdl, places ), skin, choice );
			}

			void Add( string path, SourceModel source, Transform[] at, int skin, Func<string, int> choice ) =>
				meshes.AddRange( new SourceModelBuilder( mount, path ).ReadPosed( source, at, skin, choice, bounds ) );
		}

		/// <summary>Makes one model of meshes that don't move.</summary>
		private static Model Create( ModelBuilder builder, List<Mesh> meshes, BBox space )
		{
			// The engine takes a model to be no bigger than the space between its bones, and draws none of it when that space isn't in
			// view. So the box's corners get bones too.
			builder.AddBones( [new( "root", null, Vector3.Zero, Rotation.Identity ),
				.. space.Corners.Select( ( corner, i ) =>
					new ModelBuilder.Bone( $"corner_{i + 1}", "root", corner, Rotation.Identity ) )] );
			foreach ( var mesh in meshes )
			{
				mesh.Bounds = space;
				builder.AddMesh( mesh );
			}
			builder.WithViewBounds( space );
			return builder.Create();
		}

		/// <summary>
		/// Finds where the bones of a worn model go: to the wearer's bone of the same name, or else where they are
		/// at rest relative to their parent bone.
		/// </summary>
		private static Transform[] MergeBones( MdlFile mdl, IReadOnlyDictionary<string, Transform> wearer )
		{
			var rest = GetBoneTransforms( mdl, null );
			var merged = new Transform[rest.Length];
			for ( var i = 0; i < rest.Length; i++ )
			{
				var parent = mdl.Bones[i].Parent;
				merged[i] = wearer.TryGetValue( mdl.GetBoneName( i ), out var place ) ? place
					: parent < 0 || parent >= i ? rest[i]
					: merged[parent].ToWorld( rest[parent].ToLocal( rest[i] ) );
			}
			return merged;
		}

		/// <summary>
		/// Reads the meshes of a model's most detailed form in a pose. They hang on the one bone that the finished model has, so their
		/// vertices are moved to where the model's own bones would put them.
		/// </summary>
		/// <param name="bones">Where the model's own bones are in this pose.</param>
		/// <param name="skin">The number of the model's skin.</param>
		/// <param name="choice">Says which choice of a part to take, by the part's name.</param>
		/// <param name="points">The places of all vertices are added to this.</param>
		private List<Mesh> ReadPosed( SourceModel source, Transform[] bones, int skin, Func<string, int> choice, List<Vector3> points )
		{
			var (mdl, vtx, _) = source.Source;
			var result = new List<Mesh>();
			if ( vtx is null ) return result;
			var skinning = GetPoseSkinning( mdl, bones );
			var materials = new MaterialSlots( this, mdl, vtx );
			for ( var part = 0; part < mdl.BodyPartCount; part++ )
			{
				var choices = mdl.GetBodyPart( part ).NumModels;
				if ( choices == 0 ) continue;
				var chosen = Math.Clamp( choice( mdl.GetBodyPartName( part ) ), 0, choices - 1 );
				var meshCount = mdl.GetModel( part, chosen ).NumMeshes;
				for ( var i = 0; i < meshCount; i++ )
					if ( ReadPosedMesh( mdl, vtx, (part, chosen, i), skinning, materials, skin, points ) is { } mesh ) result.Add( mesh );
			}
			return result;
		}

		/// <summary>How each bone moves the vertices that hang on it, from where the model file has them to a pose.</summary>
		private static VertexTransform[] GetPoseSkinning( MdlFile mdl, Transform[] bones )
		{
			var skinning = new VertexTransform[bones.Length];
			for ( var i = 0; i < bones.Length; i++ )
			{
				var matrix = mdl.Bones[i].PoseToBone;
				var bone = bones[i];
				skinning[i] = new VertexTransform(
					bone.Rotation * new Vector3( matrix.M11, matrix.M21, matrix.M31 ),
					bone.Rotation * new Vector3( matrix.M12, matrix.M22, matrix.M32 ),
					bone.Rotation * new Vector3( matrix.M13, matrix.M23, matrix.M33 ),
					bone.PointToWorld( new Vector3( matrix.M14, matrix.M24, matrix.M34 ) ) );
			}
			return skinning;
		}

		/// <summary>Reads one mesh in a pose, or null if it has no triangles.</summary>
		private static Mesh ReadPosedMesh( MdlFile mdl, VtxFile vtx, (int Part, int Choice, int Mesh) place, VertexTransform[] skinning,
			MaterialSlots materials, int skin, List<Vector3> points )
		{
			var (part, choice, index) = place;
			var mesh = mdl.GetMesh( part, choice, index );
			if ( mesh.NumVertices == 0 ) return null;
			var indices = new int[vtx.GetIndexCount( part, choice, 0, index )];
			if ( indices.Length < 3 ) return null;
			vtx.GetIndices( part, choice, 0, index, indices );
			// The engine wants the corners of a triangle the other way around.
			for ( var corner = 0; corner < indices.Length; corner += 3 )
				(indices[corner + 1], indices[corner + 2]) = (indices[corner + 2], indices[corner + 1]);

			var from = vtx.GetVertices( part, choice, 0, index );
			var tangents = vtx.GetTangents( part, choice, 0, index );
			var vertices = new SkinnedVertex[from.Length];
			var moves = new VertexTransform[from.Length];
			for ( var v = 0; v < vertices.Length; v++ )
			{
				// Every vertex hangs on the finished model's one bone.
				vertices[v] = new SkinnedVertex( from[v].Position, from[v].Normal, tangents.IsEmpty ? default : tangents[v],
					new Vector2( from[v].TexCoordX, from[v].TexCoordY ), default, new Color32( 255, 0, 0, 0 ) );
				moves[v] = GetVertexTransform( from[v].BoneWeights, skinning );
				points.Add( moves[v].Point( from[v].Position ) );
			}

			var slot = InSkin( mdl, mesh.Material, skin );
			var made = new Mesh( materials.Get( slot, 0 ) );
			const int eyeMesh = 1;
			if ( mesh.MaterialType == eyeMesh )
			{
				var eye = mdl.GetEyeball( part, choice, mesh.MaterialParam );
				var eyeIndex = mdl.GetModel( part, choice ).EyeBallIndex + mesh.MaterialParam;
				var eyes = CreateEyeVertices( vertices, eye, mdl.Bones[eye.Bone].PoseToBone, eyeIndex, moves );
				made.CreateVertexBuffer<EyeVertex>( eyes.Length, eyes );
			}
			else if ( materials.UsesShader( slot, 0, "shaders/source1/teeth.shader" ) )
			{
				var teeth = CreateTeethVertices( vertices, mdl, moves, skinning );
				made.CreateVertexBuffer<TeethVertex>( teeth.Length, teeth );
			}
			else
			{
				for ( var v = 0; v < vertices.Length; v++ ) vertices[v] = TransformVertex( vertices[v], moves[v] );
				made.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
			}
			made.CreateIndexBuffer( indices.Length, indices );
			return made;
		}

		/// <summary>
		/// Finds the slot that has the same material in the model's first skin as the given slot has in the given skin, because
		/// <see cref="MaterialSlots"/> goes by the first skin.
		/// </summary>
		private static int InSkin( MdlFile mdl, int slot, int skin )
		{
			if ( skin <= 0 || skin >= mdl.SkinFamilyCount ) return slot;
			var material = mdl.GetSkinMaterial( slot, skin );
			return Enumerable.Range( 0, mdl.SkinReferenceCount )
				.FirstOrDefault( other => mdl.GetSkinMaterial( other, 0 ) == material, slot );
		}
	}
}
