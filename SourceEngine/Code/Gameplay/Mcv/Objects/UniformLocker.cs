namespace Source1.Mcv;

/// <summary>
/// A barracks locker with uniforms of one of the game's armies. Whoever presses use on it chooses how to look as one of its soldiers, or
/// takes their own clothes back. They stay in uniform when they come back from the dead.
/// </summary>
[Title( "MCV Uniform Locker" ), Category( "Source Engine" ), Icon( "checkroom" )]
public sealed class UniformLocker : SoldierStand
{
	private protected override void Open( PlayerController player ) => StandMenu.Toggle<UniformMenu>( this, player );

	private protected override IPressable.Tooltip Prompt => new( $"{Army?.Title} Uniforms", "checkroom", "Choose your uniform and appearance" );

	[Rpc.Host]
	internal void Wear( GameObject source, string face, string clothes )
	{
		if ( Caller( source ) is not { } player || Army is not { } army || Look.Read( face, clothes ) is not { } look ) return;
		PlayerSoldier.PutOn( player, army, look );
		Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	[Rpc.Host]
	internal void TakeOff( GameObject source )
	{
		if ( Caller( source ) is not { } player || PlayerSoldier.Of( player.GameObject ) is null ) return;
		PlayerSoldier.TakeOff( player );
		Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	internal static EntityDefinition Definition( string mount, Army army, string picture ) =>
		new( mount, EntityKind.Building, $"uniforms_{army.Id.ToLowerInvariant()}", $"{army.Title} Uniform Locker", picture, null )
		{
			ModelPath = "models/props_furniture/barrack_lockers_1.mdl",
			Description = "Press use to choose a uniform and how you look in it, or to take it off",
			Build = p =>
			{
				p.Root.NetworkMode = NetworkMode.Object;
				p.Root.Tags.Add( "removable" );
				// Its file has it around a point halfway up its back, with its doors to the right. The spawn menu goes by the size of its picture, which stands
				// on the ground and looks at whoever spawns it.
				var locker = new GameObject( p.Root, true, "Locker" ) { LocalPosition = new( -10, 0, 32.1f ), LocalRotation = Rotation.FromYaw( 90 ) };
				p.AddModel( locker );
				p.Model.Collider = locker.AddComponent<ModelCollider>();
				p.Root.AddComponent<UniformLocker>().Side = army.Id;
			}
		};
}
