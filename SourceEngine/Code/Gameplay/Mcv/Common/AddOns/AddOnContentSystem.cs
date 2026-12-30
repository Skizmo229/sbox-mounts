namespace Source1.Mcv;

/// <summary>Tells the mount which add-ons a game has when it starts, before the game's scene loads anything.</summary>
public sealed class AddOnContentSystem : GameObjectSystem<AddOnContentSystem>
{
	public AddOnContentSystem( Scene scene ) : base( scene ) => MilitaryConflictVietnam.UseAddOns( FileSystem.Mounted );
}
