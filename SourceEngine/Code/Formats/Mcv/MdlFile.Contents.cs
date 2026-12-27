namespace Source1;

// What the mount asks of a model's header.
internal sealed partial class MdlFile
{
	/// <summary>How many materials each skin lists.</summary>
	internal int SkinReferenceCount => _header.NumSkinRef;

	/// <summary>Whether a model's $contents stop people or bullets (MASK_PLAYERSOLID and MASK_SHOT). Reads only the header.</summary>
	internal static bool HasSolidContents( Stream stream )
	{
		const int solid = 0x1;
		const int window = 0x2;
		const int grate = 0x8;
		const int moveable = 0x4000;
		const int playerClip = 0x10000;
		const int monster = 0x2000000;
		const int debris = 0x4000000;
		const int hitbox = 0x40000000;
		const int mask = solid | window | grate | moveable | playerClip | monster | debris | hitbox;
		// Respawn's version has another header, so its models all count as solid
		return PeekVersion( stream ) == 53 || (LumpReader<Header>.ReadSingleFromStream( stream ).Contents & mask) != 0;
	}
}
