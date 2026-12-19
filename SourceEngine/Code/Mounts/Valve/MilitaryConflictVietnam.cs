using System;

namespace Source1.Valve;

internal sealed class MilitaryConflictMapFormat : LaterMapFormat
{
	/// <summary>Static prop version 12 is CS:GO's version 11 followed by the prop's LOD distance scale.</summary>
	internal override PropLayout StaticProps( int version ) => version == 12
		? new( 84, TintOffset: 64, ScaleOffset: 76 ) : base.StaticProps( version );

	/// <summary>The trigger flag is also on thousands of ordinary walls and floors, up to two in five of a map's surfaces.</summary>
	internal override bool IsTriggerSurface( string material ) => material.StartsWith( "tools/toolstrigger", StringComparison.OrdinalIgnoreCase )
		|| material.Equals( "tools/toolsocclusion", StringComparison.OrdinalIgnoreCase );
}

/// <summary>Military Conflict: Vietnam, built on a 2018 branch of CS:GO.</summary>
public sealed partial class MilitaryConflictVietnam : ValveGameMount
{
	internal override BspFormat CreateMapFormat() => new MilitaryConflictMapFormat();
	internal override string ResolveShader( string shader ) => shader == "character" ? "vertexlitgeneric" : base.ResolveShader( shader );
	internal override bool HasVtxTopology => true;

	/// <summary>Objectives draw their own models, which nothing else in the map places.</summary>
	internal override bool IsMapProp( string className ) => className is "vietnam_conquest_point" or "vietnam_ctf_point"
		or "vietnam_demolition_target" or "vietnam_demolition_controller";
	internal override bool HoldsTemplates => true;

	/// <summary>
	/// The game draws its sky and clouds live from env_sky and ignores skyname, which mostly names skies that don't exist. Every
	/// env_sky also names a picture of its finished sky, which the game shows in its place when mat_sky_force_static is on.
	/// </summary>
	internal override string SkyPanorama( BspFile bsp, string contentRoot ) =>
		new[] { "env_sky", "env_atmosphere" }.SelectMany( name => bsp.Entities.Where( e => e.Get( "classname" ) == name ) )
			.Select( e => e.Get( "staticskytexpath" ) ).Where( path => !string.IsNullOrWhiteSpace( path ) )
			.Select( path => VmtFile.NormalizePath( path, ".vmt" ) ).FirstOrDefault( path => GetContentPath( path, contentRoot ) is not null );

	/// <summary>
	/// The Sandbox game's spawn menu leaves out weapon models named v_*, because viewmodels don't work as props. Here are ones
	/// that do, under a name it shows: models/weapons/view_models/view_v_ak47.
	/// </summary>
	private protected override void MountModels( MountContext context, IEnumerable<string> models )
	{
		const string weapons = "models/weapons/", view = weapons + "v_";
		// The folder in there holds the soldiers' arms, and the fists are an empty model for those.
		foreach ( var path in models.Where( path => path.StartsWith( view, StringComparison.OrdinalIgnoreCase ) && path.IndexOf( '/', view.Length ) < 0
			&& !path.Equals( view + "fist.mdl", StringComparison.OrdinalIgnoreCase ) ) )
			context.Add( ResourceType.Model, $"{weapons}view_models/view_{path[weapons.Length..]}", new ViewModelPropLoader( path ) );
	}

	internal override IEnumerable<string> PlayerStartClasses => ["info_player_usa", "info_player_vc"];

	/// <summary>
	/// Several soldiers still name the uniforms they had before each was merged into one texture: usnew_body_tops_jungle
	/// and usnew_body_bottom_jungle are now both usnew_body_jungle.
	/// </summary>
	internal override string ReplacementMaterial( string name )
	{
		name = MaterialName( name );
		if ( name.StartsWith( "usnew_body_", StringComparison.Ordinal ) && name.Split( '_', 4 ) is [_, _, "tops" or "topl" or "bottom", var pattern] )
			return $"usnew_body_{pattern}";
		return name switch
		{
			"usbody_greenl" => "usnew_body_green",
			"usbody_tigerl" => "usnew_body_tiger",
			"vcbody_greenl" or "vcbody_greens" => "vcnew_body_green",
			"vcbody_brownl" or "vcbody_browns" => "vcnew_body_brown",
			"vcbody_blackl" or "vcbody_blacks" => "vcnew_body_black",
			"vcbody_greyl" => "vcnew_body_urban",
			"vcbody_parachutel" => "vcnew_body_parachute",
			// Others are only kept in another folder than the model looks in.
			_ => FindModelMaterial( name )
		};
	}

	/// <summary>The RPG-7's rocket ships with textures but no material. It is the RPG-2's with those textures.</summary>
	internal override Material LoadExternalMaterial( string name )
	{
		if ( MaterialName( name ) is not ("rpg7_missile" or "rpg7rocket") ) return null;
		lock ( _rocketLock )
		{
			if ( _rocket is { IsValid: true } ) return _rocket;
			const string folder = "models/weapons/shells/";
			var bindings = new SourceMaterialOverrides();
			foreach ( var (input, texture) in new[] { ("g_tColor", "diffuse"), ("g_tNormal", "normal"), ("g_tPhongExponent", "exponent") } )
				bindings.Textures[input] = GetSourceTexture( $"{folder}rpg7rocket_{texture}" ).GetFrame( 0 );
			return _rocket = CreateMaterialVariant( LoadContentMaterial( $"materials/{folder}rpg2rocket.vmt" ), $"source1/{Ident}/materials/{folder}rpg7rocket.vmat", bindings );
		}
	}
	Material _rocket;
	readonly object _rocketLock = new();

	public override string Ident => "mcv";
	public override string Title => "Military Conflict: Vietnam";
	public override long AppId => 1012110;
	protected override string ContentDirectory => "vietnam";

	// Add-ons and server downloads are separate content roots, not folders of the game's own.
	private protected override IEnumerable<ContentSource> FindContent( InitializeContext context ) =>
		base.FindContent( context )?.Select( source => source with { Include = IsGameFile } );

	static bool IsGameFile( string path ) => !path.StartsWith( "custom/", StringComparison.OrdinalIgnoreCase )
		&& !path.StartsWith( "download/", StringComparison.OrdinalIgnoreCase );
}
