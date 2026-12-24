namespace Source1.Mcv;

/// <summary>
/// A barracks locker with uniforms of one of the game's armies. Whoever presses use on it can choose how to look as one of its soldiers, or
/// put their own clothes back on. Players who come back from the dead still wear their uniform.
/// </summary>
[Title( "MCV Uniform Locker" ), Category( "Source Engine" ), Icon( "checkroom" )]
public sealed class UniformLocker : SoldierStand
{
	private protected override void Open( PlayerController player ) => StandMenu.Toggle<UniformMenu>( this, player );

	private protected override IPressable.Tooltip Prompt =>
		new( $"{Army?.Title} Uniforms", "checkroom", "Choose your uniform and appearance" );

	/// <summary>Puts a uniform on the player.</summary>
	/// <param name="face">The model of the soldier that the player has chosen.</param>
	/// <param name="clothes">The chosen <see cref="Outfit"/> in JSON.</param>
	[Rpc.Host]
	internal void Wear( GameObject source, string face, string clothes )
	{
		if ( Caller( source ) is not { } player || Army is not { } army || Look.Read( face, clothes ) is not { } look ) return;
		PlayerSoldier.PutOn( player, army, look );
		Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	/// <summary>Gives the player their own clothes back.</summary>
	[Rpc.Host]
	internal void TakeOff( GameObject source )
	{
		if ( Caller( source ) is not { } player || PlayerSoldier.Of( player.GameObject ) is null ) return;
		PlayerSoldier.TakeOff( player );
		Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	/// <summary>The game's model of the locker.</summary>
	const string Model = "models/props_furniture/barrack_lockers_1.mdl";
	/// <summary>
	/// Where that model goes in the entity. Its origin is halfway up the locker's back, and its doors are to the right. This moves the
	/// locker onto the ground, with the doors toward whoever spawns it.
	/// </summary>
	static readonly Transform Place = new( new Vector3( -10, 0, 32.1f ), Rotation.FromYaw( 90 ) );

	/// <summary>The path of the model that the spawn menu shows: the locker and a soldier in one of its uniforms.</summary>
	internal static string PictureOf( Army army ) => $"models/props_furniture/uniforms_{army.Id.ToLowerInvariant()}_picture";

	/// <summary>Makes that model.</summary>
	internal sealed class PictureLoader( SoldierPicture soldier ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SourceModelBuilder.BuildSoldier( (MilitaryConflictVietnam)Host, soldier, Path,
			at: new( 0, -34, 0 ), beside: (Model, Place) );
	}

	/// <summary>A locker for the spawn menu.</summary>
	internal static EntityDefinition Definition( string mount, Army army ) =>
		new( mount, EntityKind.Building, $"uniforms_{army.Id.ToLowerInvariant()}", $"Uniform Locker: {army.Title}",
			PictureOf( army ), null )
		{
			ModelPath = Model,
			Description = "Press use to choose a uniform and how you look in it, or to take it off",
			Build = p =>
			{
				p.Root.NetworkMode = NetworkMode.Object;
				p.Root.Tags.Add( "removable" );
				var locker = new GameObject( p.Root, true, "Locker" ) { LocalTransform = Place };
				p.AddModel( locker );
				p.Model.Collider = locker.AddComponent<ModelCollider>();
				p.Root.AddComponent<UniformLocker>().Side = army.Id;
				(MenuPicture.Being with { Zoom = 1.15f }).Set( p.Root );
			}
		};
}
