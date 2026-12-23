using System;
using Source1.Mcv;

namespace Source1.Mcv
{
	/// <summary>
	/// A soldier as the spawn menu shows them. The real ones dress themselves once they are there, which a picture is too early for,
	/// so this is one of the ways they can turn out: a face, a uniform, a hat, a weapon, and the equipment for what they carry.
	/// </summary>
	internal sealed record SoldierPicture( Army Army, string Role, string Face, string Uniform, string Hat, string Weapon, string Equipment = null )
	{
		static readonly Dictionary<string, (string Uniform, string Hat, string Weapon, string Equipment)> Outfits = new()
		{
			["us_assault"] = ("jungle_us", "hat_helmetus", "m16a1", null),
			["us_medic"] = ("jungle_us", "hat_helmetus_peace", "m3a1", "medicbox_us"),
			["us_gunner"] = ("tiger_us", "hat_Bandana1", "m60", "ammobox_us"),
			["us_sniper"] = ("beogam_us", "hat_Boonie", "m40", null),
			["us_engineer"] = ("jungle_us", "hat_helmetus_war", "m870", "m9a1"),
			["us_radioman"] = ("greenhigh_us", "hat_patrol", "car15", "binoculars_us"),
			["vc_assault"] = ("green_vc", "hat_nva1", "ak47", null),
			["vc_medic"] = ("color_vc", "hat_commie", "sks", "medicbox_vc"),
			["vc_gunner"] = ("jungle_vc", "hat_Bandana1", "rpd", "ammobox_vc"),
			["vc_sniper"] = ("tiger_vc", "hat_vc2", "m91", null),
			["vc_engineer"] = ("jungle_vc", "hat_brp", "k50m", "rpg7"),
			["vc_radioman"] = ("green_vc", "hat_nva5", "type56", "binoculars_vc"),
			["ww2_us"] = (null, null, "m1g", null),
			["ww2_ger"] = (null, null, "mp40", null),
			["ww2_sov"] = (null, null, "ppsh41d", null)
		};

		/// <summary>What the soldier's prefab is called, by army and class.</summary>
		internal static string NameOf( Army army, string role ) => role is null ? army.Id.ToLowerInvariant() : $"{army.Id.ToLowerInvariant()}_{role}";

		/// <summary>The model that the picture is taken of.</summary>
		internal static string ModelOf( Army army, string role ) => $"models/player/{NameOf( army, role )}_equipped";

		internal static IEnumerable<SoldierPicture> All => Army.All.SelectMany( army => army.IsOlder ? [Of( army, null )] : Loadouts.Roles.Select( role => Of( army, role ) ) );

		static SoldierPicture Of( Army army, string role )
		{
			var (uniform, hat, weapon, equipment) = Outfits[NameOf( army, role )];
			return new( army, role, army.Faces[Math.Max( Array.IndexOf( Loadouts.Roles, role ), 0 ) % army.Faces.Length], uniform, hat, weapon, equipment );
		}
	}

	internal sealed class SoldierPictureLoader( SoldierPicture picture ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SourceModelBuilder.BuildSoldier( (MilitaryConflictVietnam)Host, picture, Path );
	}

	public sealed partial class MilitaryConflictVietnam
	{
		/// <summary>Registers the soldiers of the spawn menu's pictures, before the entities that show them.</summary>
		void MountSoldierPictures( Sandbox.Mounting.MountContext context )
		{
			foreach ( var picture in SoldierPicture.All.Where( picture => GetContentPath( picture.Face ) is not null ) )
				context.Add( Sandbox.Mounting.ResourceType.Model, SoldierPicture.ModelOf( picture.Army, picture.Role ),
					new SoldierPictureLoader( picture ) { Flags = Sandbox.Mounting.ResourceFlags.DeveloperOnly } );
		}
	}
}

namespace Source1
{
	internal sealed partial class SourceModelBuilder
	{
		/// <summary>
		/// A soldier, what they wear and their weapon in one model that needs no animation. They stand as in the first frame of the pose
		/// they hold the weapon in, and everything else goes where the bones it shares with them are.
		/// </summary>
		internal static Model BuildSoldier( MilitaryConflictVietnam mount, SoldierPicture who, string name )
		{
			var section = who.Army.Section;
			var loadouts = mount.UsualLoadoutsOf( who.Army );
			var body = mount.ReadSourceModel( who.Face, animated: true );
			var weapon = mount.FindWeaponScript( null, null, null, $"weapon_{who.Weapon}" ) as ScriptWeapon;
			MdlFile.ImportedAnimation Clip( string hold ) => hold is null ? null
				: body.Animations?.Clips.FirstOrDefault( clip => clip.Name.Equals( $"{hold}_aim_idle", StringComparison.OrdinalIgnoreCase ) );
			// Behind the model's own bones, a frame has those that its feet are placed with.
			var pose = (Clip( weapon?.PlayerAnimationExtension ) ?? Clip( "rifle" ))?.ReadFrames().Frames is [var frame, ..] ? frame[..body.Source.Mdl.Bones.Length] : null;

			var builder = Model.Builder.WithName( name );
			var bounds = new List<Vector3>();
			var meshes = new List<Mesh>();
			var bones = GetBoneTransforms( body.Source.Mdl, pose );
			var places = new Dictionary<string, Transform>( StringComparer.OrdinalIgnoreCase );
			for ( var i = 0; i < bones.Length; i++ ) places.TryAdd( body.Source.Mdl.GetBoneName( i ), bones[i] );

			var equipment = loadouts?.Equipment( section, who.Role, [$"weapon_{who.Weapon}", $"weapon_{who.Equipment}"], false ) ?? 0;
			Add( who.Face, body, bones, who.Uniform is null ? 0 : loadouts?.UniformSkin( section, who.Uniform ) ?? 0,
				part => part.Equals( "equipment", StringComparison.OrdinalIgnoreCase ) ? equipment : 0 );
			if ( who.Hat is not null && loadouts?.Hat( section, who.Hat ) is { } hat && loadouts.HatSkin( section, who.Hat, who.Uniform ) is >= 0 and var skin ) Wear( hat, skin, _ => 0 );
			if ( weapon?.WorldModel is { } held ) Wear( held, weapon.Skin, part => weapon.Parts.GetValueOrDefault( part ) );

			var space = BBox.FromPoints( bounds );
			// They stand on their own feet, whatever the soles do.
			space.Mins.z = 0;
			// The spawn menu turns whatever is longer than it is wide, and would have them face sideways.
			if ( (space.Size.x - space.Size.y) / 2 + 1 is > 0 and var room )
			{
				space.Mins.y -= room;
				space.Maxs.y += room;
			}
			return Create( builder, meshes, space );

			void Wear( string path, int skin, Func<string, int> choice )
			{
				if ( mount.GetContentPath( path ) is null ) return;
				var source = mount.ReadSourceModel( path );
				Add( path, source, MergeBones( source.Source.Mdl, places ), skin, choice );
			}

			void Add( string path, SourceModel source, Transform[] at, int skin, Func<string, int> choice ) =>
				meshes.AddRange( new SourceModelBuilder( mount, path ).ReadPosed( source, at, skin, choice, bounds ) );
		}

		/// <summary>A model of these, which don't move.</summary>
		private static Model Create( ModelBuilder builder, List<Mesh> meshes, BBox space )
		{
			// The engine takes a model to be no bigger than the space between its bones, and leaves out all of it when that isn't in view.
			builder.AddBones( [new( "root", null, Vector3.Zero, Rotation.Identity ),
				.. space.Corners.Select( ( corner, i ) => new ModelBuilder.Bone( $"corner_{i + 1}", "root", corner, Rotation.Identity ) )] );
			foreach ( var mesh in meshes )
			{
				mesh.Bounds = space;
				builder.AddMesh( mesh );
			}
			builder.WithViewBounds( space );
			return builder.Create();
		}

		/// <summary>Where a worn model's bones go: with those of the wearer that have the same name, or as they are to the bone they hang from.</summary>
		private static Transform[] MergeBones( MdlFile mdl, IReadOnlyDictionary<string, Transform> wearer )
		{
			var rest = GetBoneTransforms( mdl, null );
			var merged = new Transform[rest.Length];
			for ( var i = 0; i < rest.Length; i++ )
			{
				var parent = mdl.Bones[i].Parent;
				merged[i] = wearer.TryGetValue( mdl.GetBoneName( i ), out var place ) ? place
					: parent < 0 || parent >= i ? rest[i] : merged[parent].ToWorld( rest[parent].ToLocal( rest[i] ) );
			}
			return merged;
		}

		/// <summary>The meshes of a model's most detailed form in one skin, with one choice for each part, as its bones stand.</summary>
		private List<Mesh> ReadPosed( SourceModel source, Transform[] bones, int skin, Func<string, int> choice, List<Vector3> points )
		{
			var (mdl, vtx, _) = source.Source;
			var result = new List<Mesh>();
			if ( vtx is null ) return result;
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

			var materials = new MaterialSlots( this, mdl, vtx );
			for ( var part = 0; part < mdl.BodyPartCount; part++ )
			{
				var choices = mdl.GetBodyPart( part ).NumModels;
				if ( choices == 0 ) continue;
				var chosen = Math.Clamp( choice( mdl.GetBodyPartName( part ) ), 0, choices - 1 );
				var model = mdl.GetModel( part, chosen );
				for ( var i = 0; i < model.NumMeshes; i++ )
				{
					var mesh = mdl.GetMesh( part, chosen, i );
					if ( mesh.NumVertices == 0 ) continue;
					var indices = new int[vtx.GetIndexCount( part, chosen, 0, i )];
					if ( indices.Length < 3 ) continue;
					vtx.GetIndices( part, chosen, 0, i, indices );
					for ( var corner = 0; corner < indices.Length; corner += 3 )
						(indices[corner + 1], indices[corner + 2]) = (indices[corner + 2], indices[corner + 1]);

					var from = vtx.GetVertices( part, chosen, 0, i );
					var tangents = vtx.GetTangents( part, chosen, 0, i );
					var vertices = new SkinnedVertex[from.Length];
					var moves = new VertexTransform[from.Length];
					for ( var v = 0; v < vertices.Length; v++ )
					{
						// All of it hangs on the model's one bone.
						vertices[v] = new SkinnedVertex( from[v].Position, from[v].Normal, tangents.IsEmpty ? default : tangents[v],
							new Vector2( from[v].TexCoordX, from[v].TexCoordY ), default, new Color32( 255, 0, 0, 0 ) );
						moves[v] = GetVertexTransform( from[v].BoneWeights, skinning );
						points.Add( moves[v].Point( from[v].Position ) );
					}

					var slot = InSkin( mdl, mesh.Material, skin );
					var made = new Mesh( materials.Get( slot, 0 ) );
					if ( mesh.MaterialType == 1 )
					{
						var eye = mdl.GetEyeball( part, chosen, mesh.MaterialParam );
						var eyes = CreateEyeVertices( vertices, eye, mdl.Bones[eye.Bone].PoseToBone, model.EyeBallIndex + mesh.MaterialParam, moves );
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
					result.Add( made );
				}
			}
			return result;
		}

		/// <summary>The place of a model's first skin that has what another place has in this skin.</summary>
		private static int InSkin( MdlFile mdl, int slot, int skin )
		{
			if ( skin <= 0 || skin >= mdl.SkinFamilyCount ) return slot;
			var material = mdl.GetSkinMaterial( slot, skin );
			return Enumerable.Range( 0, mdl.SkinReferenceCount ).FirstOrDefault( other => mdl.GetSkinMaterial( other, 0 ) == material, slot );
		}
	}
}
