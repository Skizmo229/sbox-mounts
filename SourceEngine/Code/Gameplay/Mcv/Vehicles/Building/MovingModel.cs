namespace Source1.Mcv;

/// <summary>A part of a vehicle that moves by itself, such as a turret, with a model and an object for each of its bones.</summary>
internal sealed class MovingModel
{
	/// <summary>The bones' objects by the bones' names.</summary>
	internal readonly Dictionary<string, GameObject> Bones = [];
	/// <summary>Where the bones rest on the vehicle.</summary>
	readonly Dictionary<string, Vector3> _restPositions;

	internal SkinnedModelRenderer Renderer { get; set; }

	/// <summary>Adds the objects of the bones.</summary>
	/// <param name="holder">The object that gets the model.</param>
	/// <param name="bones">The bones, each after its parent.</param>
	internal MovingModel( GameObject holder, VehicleShape.Bone[] bones )
	{
		_restPositions = bones.ToDictionary( bone => bone.Name, bone => bone.Rest.Position );
		foreach ( var bone in bones )
		{
			var (parent, origin) = bone.Parent is null ? (holder, Vector3.Zero) : (Bones[bone.Parent], _restPositions[bone.Parent]);
			Bones[bone.Name] = VehicleBuilder.AddPoint( parent, bone.Name, new( bone.Rest.Position - origin ) );
		}
	}

	/// <summary>Adds an empty object that moves with a bone.</summary>
	/// <param name="place">Position on the vehicle while the part is at rest.</param>
	internal GameObject AddPoint( string bone, string name, Vector3 place ) =>
		VehicleBuilder.AddPoint( Bones[bone], name, new( place - _restPositions[bone] ) );
}
