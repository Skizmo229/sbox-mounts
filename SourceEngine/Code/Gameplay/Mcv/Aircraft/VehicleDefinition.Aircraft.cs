namespace Source1.Mcv;

internal sealed partial record VehicleDefinition
{
	/// <summary>One kind of gun, rocket or bomb of an aircraft: the button that fires it, and where each of its barrels ends. They fire one after another, and point ahead.</summary>
	public readonly record struct Fixed( Gun Gun, string Action, params Vector3[] Muzzles );

	/// <summary>What is fixed to an aircraft, to be put at the aircraft's own origin. It isn't listed anywhere. A part that isn't on the aircraft's model can go with it.</summary>
	internal static EntityDefinition ArmamentEntity( string mount, string name, string part, Vector3 at, params Fixed[] guns ) => new( mount, EntityKind.Building, name, name, null, null )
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
