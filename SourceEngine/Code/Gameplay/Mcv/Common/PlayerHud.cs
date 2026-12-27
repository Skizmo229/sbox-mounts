using System;

namespace Source1.Mcv;

/// <summary>What the Sandbox game shows on screen. That game is asked by name, because other games don't have its types.</summary>
internal static class PlayerHud
{
	/// <summary>
	/// Whether the game hides its health display, for example while its camera takes a picture. Displays of this mount hide with it.
	/// </summary>
	internal static bool IsHidden
	{
		get
		{
			var isVisible = Game.TypeLibrary.GetType( "Hud" )?.Methods.FirstOrDefault( method => method.Name == "IsVisible" );
			if ( isVisible is not { IsStatic: true, Parameters: [{ ParameterType.IsEnum: true } element] } ) return false;
			return Enum.TryParse( element.ParameterType, "Vitals", out var vitals ) && !isVisible.InvokeWithReturn<bool>( null, [vitals] );
		}
	}
}
