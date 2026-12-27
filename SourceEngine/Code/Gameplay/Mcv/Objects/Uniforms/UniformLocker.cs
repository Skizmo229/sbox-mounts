namespace Source1.Mcv;

/// <summary>
/// A barracks locker with uniforms of one of the game's armies. Whoever presses use on it can choose how to look as one of its soldiers, or
/// put their own clothes back on. Players who come back from the dead still wear their uniform.
/// </summary>
[Title( "MCV Uniform Locker" ), Category( "Source Engine" ), Icon( "checkroom" )]
public sealed class UniformLocker : EquipmentStation
{
	const string LockerModelPath = "models/props_furniture/barrack_lockers_1.mdl";
	/// <summary>
	/// Moves the model onto the ground, with the doors toward whoever spawns it. Its origin is halfway up the locker's back, and its doors
	/// are to the right.
	/// </summary>
	static readonly Transform LockerTransform = new( new Vector3( -10, 0, 32.1f ), Rotation.FromYaw( 90 ) );

	private protected override IPressable.Tooltip Prompt =>
		new( $"{Army?.Title} Uniforms", "checkroom", "Choose your uniform and appearance" );

	private protected override void ToggleMenu( PlayerController player ) => StationMenu.Toggle<UniformMenu>( this, player );

	/// <param name="modelPath">The chosen soldier.</param>
	/// <param name="outfitJson">The chosen <see cref="Outfit"/>.</param>
	[Rpc.Host]
	internal void Wear( GameObject source, string modelPath, string outfitJson )
	{
		if ( GetValidCaller( source ) is not { } player || Army is not { } army
			|| SoldierLook.Parse( modelPath, outfitJson ) is not { } look ) return;
		PlayerSoldier.Dress( player, army, look );
		SupplyRules.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	[Rpc.Host]
	internal void TakeOff( GameObject source )
	{
		if ( GetValidCaller( source ) is not { } player || PlayerSoldier.FindDressed( player.GameObject ) is null ) return;
		PlayerSoldier.Undress( player );
		SupplyRules.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	/// <summary>For the spawn menu's picture: the locker, and a soldier in one of its uniforms.</summary>
	internal static string GetThumbnailModelPath( Army army ) => $"models/props_furniture/uniforms_{army.Id.ToLowerInvariant()}_picture";

	internal sealed class ThumbnailModelLoader( SoldierPicture soldier ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SourceModelBuilder.BuildSoldierPicture( (MilitaryConflictVietnam)Host, soldier, Path,
			position: new( 0, -34, 0 ), beside: (LockerModelPath, LockerTransform) );
	}

	internal static EntityDefinition CreateDefinition( string mount, Army army ) =>
		new( mount, EntityKind.Building, $"uniforms_{army.Id.ToLowerInvariant()}", $"Uniform Locker: {army.Title}",
			GetThumbnailModelPath( army ), null )
		{
			ModelPath = LockerModelPath,
			Description = "Press use to choose a uniform and how you look in it, or to take it off",
			Build = p =>
			{
				PlaceablePrefab.AddBody( p, new GameObject( p.Root, true, "Locker" ) { LocalTransform = LockerTransform } );
				p.Root.AddComponent<UniformLocker>().ArmyId = army.Id;
				ThumbnailView.Character.AddTo( p.Root );
			}
		};
}
