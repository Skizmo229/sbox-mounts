namespace Source1.Mcv;

internal sealed partial record VehicleDefinition
{
	/// <summary>One kind of gun, rocket or bomb that is fixed to an aircraft.</summary>
	/// <param name="Action">The button that fires it.</param>
	/// <param name="Muzzles">Where its barrels end. They point ahead and fire one after another.</param>
	public readonly record struct FixedWeapon( GunDefinition Gun, string Action, params Vector3[] Muzzles );

	/// <summary>The prefab of an aircraft's fixed weapons, to be put at the aircraft's origin. It isn't in the spawn menu.</summary>
	/// <param name="mount">Name of the game's mount.</param>
	/// <param name="extraModel">Path of a model to show with them, for a gun that the aircraft's own model doesn't have.</param>
	internal static EntityDefinition CreateArmamentEntity(
		string mount, string name, FixedWeapon[] weapons, string extraModel = null, Vector3 extraModelPosition = default ) =>
		new( mount, EntityKind.Building, name, name, null, null )
		{
			Build = p =>
			{
				var armament = p.Root.AddComponent<AircraftArmament>();
				foreach ( var (weapon, i) in weapons.Select( ( weapon, i ) => (weapon, i) ) )
				{
					var muzzles = weapon.Muzzles
						.Select( ( muzzle, barrel ) =>
							VehicleBuilder.AddPoint( p.Root, $"muzzle_{i + 1}_{barrel + 1}", new( muzzle ) ) )
						.ToList();
					var gun = VehicleBuilder.AddGun( p.Root, mount, weapon.Gun, muzzles[0], weapon.Action );
					gun.Barrels = muzzles;
					armament.Guns.Add( gun );
				}
				if ( extraModel is null ) return;
				var renderer = VehicleBuilder.AddPoint( p.Root, "part", new( extraModelPosition ) ).AddComponent<ModelRenderer>();
				renderer.Model = Model.Load( $"mount://{mount}/{extraModel}.vmdl" );
			}
		};
}
