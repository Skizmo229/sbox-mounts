namespace Source1.Mcv;

/// <summary>The guns, rockets and bombs that are fixed to an aircraft, as a prefab.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>One kind of gun, rocket or bomb of an aircraft. Its barrels point ahead and fire one after another.</summary>
	/// <param name="Action">The button that fires it.</param>
	/// <param name="Muzzles">Where each of its barrels ends.</param>
	public readonly record struct Fixed( Gun Gun, string Action, params Vector3[] Muzzles );

	/// <summary>
	/// The prefab of what is fixed to an aircraft, to be put at the aircraft's own origin. It isn't listed anywhere.
	/// </summary>
	/// <param name="mount">The name of the game's mount.</param>
	/// <param name="name">The name of the prefab.</param>
	/// <param name="part">The model of a part that isn't on the aircraft's own model, or null for none.</param>
	/// <param name="at">Where that part goes.</param>
	/// <param name="guns">All kinds of guns, rockets and bombs that the aircraft has.</param>
	internal static EntityDefinition ArmamentEntity( string mount, string name, string part, Vector3 at, params Fixed[] guns ) =>
		new( mount, EntityKind.Building, name, name, null, null )
		{
			Build = p =>
			{
				var armament = p.Root.AddComponent<AircraftArmament>();
				foreach ( var (gun, i) in guns.Select( ( gun, i ) => (gun, i) ) )
				{
					var ends = gun.Muzzles.Select( ( end, k ) => AddPoint( p.Root, $"muzzle_{i + 1}_{k + 1}", new( end ) ) ).ToList();
					var added = AddGun( p.Root, mount, null, gun.Gun, ends[0], gun.Action );
					added.Barrels = ends;
					armament.Guns.Add( added );
				}
				if ( part is null ) return;
				AddPoint( p.Root, "part", new( at ) ).AddComponent<ModelRenderer>().Model = Model.Load( $"mount://{mount}/{part}.vmdl" );
			}
		};
}
