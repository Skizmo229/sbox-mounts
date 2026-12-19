namespace Source1;

internal class BspFormat
{
	internal static readonly BspFormat Default = new();
	internal readonly record struct PropLayout( int Stride, int FlagsOffset = -1, int TintOffset = -1, int ScaleOffset = -1 );

	internal virtual int MaxVersion => 21;
	internal virtual bool VersionFirstLumps => false;
	internal virtual int? MultiblendLump => null;
	/// <summary>Whether a surface that is flagged as a trigger is one, and so isn't drawn.</summary>
	internal virtual bool IsTriggerSurface( string material ) => true;
	internal virtual PropLayout StaticProps( int version ) => version switch
	{
		4 => new( 56 ),
		5 => new( 60 ),
		6 => new( 64 ),
		10 => new( 72, FlagsOffset: 64 ),
		_ => default
	};

	internal virtual void IndexMap( string path, IReadOnlyDictionary<string, SourceGameMount.SourceFile> files ) { }
	internal virtual void BindCubemap( Material material, string path ) { }

	internal virtual void ReadVertexLighting( SourceGameMount mount, StaticPropLighting lighting, int index, int checksum, bool hdr )
		=> lighting.ReadVertices( mount, hdr ? $"sp_hdr_{index}.vhv" : $"sp_{index}.vhv", checksum );
}
