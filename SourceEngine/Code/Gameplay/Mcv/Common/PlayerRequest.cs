namespace Source1.Mcv;

/// <summary>Checks for the host when a player's machine asks to use something, in an [Rpc.Host] method.</summary>
internal static class PlayerRequest
{
	/// <summary>The player that a request is for, or null if someone asks in another player's name.</summary>
	/// <param name="source">The object that pressed use, as in <see cref="Component.IPressable.Event"/>.</param>
	internal static PlayerController FindSender( GameObject source )
	{
		var player = source?.Root.GetComponent<PlayerController>();
		return player.IsValid() && (Rpc.Caller is null || player.Network.Owner == Rpc.Caller) ? player : null;
	}

	/// <summary>Whether a player's eye is near enough to an object to use it.</summary>
	/// <param name="tolerance">Inches to add to the player's reach.</param>
	internal static bool IsInReach( PlayerController player, GameObject target, float tolerance = 0 )
	{
		var eye = player.EyeTransform.Position;
		return eye.Distance( target.GetBounds().ClosestPoint( eye ) ) <= player.ReachLength + tolerance;
	}
}
