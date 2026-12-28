using System;

namespace Source1.Mcv;

/// <summary>What the holder's stance and movement do to the gun's spread and crosshair, and what the gun does to their speed.</summary>
public partial class Firearm
{
	/// <summary>
	/// Share of the walking speed that is left with the sights up. The aimed walk clips are made for speeds up to 130 inches per second,
	/// and those from the hip for up to 276.
	/// </summary>
	const float AimedMoveScale = 130 / 276f;
	/// <summary>
	/// Soldiers fire from the hip, but about as accurately as with the sights half up. With this scale as many of their shots hit a soldier
	/// as if the box they walk in stopped bullets too. The body alone would catch half as many.
	/// </summary>
	const float SoldierSpreadScale = 0.65f;
	/// <summary>In inches per second.</summary>
	const float MinMovingSpeed = 20;

	/// <summary>Added to the spread scale after a jump or fall. On the ground it drops to a tenth every 0.1 s.</summary>
	float _airborneSpread;

	bool IsSprintHeld => Input.Down( Owner.AltMoveButton ) != Owner.RunByDefault;
	/// <summary>Whether a key has just started a sprint. For a player who runs by default, that is letting go of the key for walking.</summary>
	bool WasSprintKeyUsed => Owner.RunByDefault ? Input.Released( Owner.AltMoveButton ) : Input.Pressed( Owner.AltMoveButton );
	bool IsSprinting => IsSprintHeld && Owner.IsOnGround && !Owner.IsDucking && IsMoving;
	bool IsMoving => HorizontalSpeed > MinMovingSpeed;
	float HorizontalSpeed => Owner.Velocity.WithZ( 0 ).Length;

	/// <summary>Full angle of the spread cone of the next shot, in degrees.</summary>
	public override Vector2 CurrentSpread
	{
		get
		{
			if ( NpcControlled ) return base.CurrentSpread * SoldierSpreadScale;
			if ( !HasOwner || ActiveScript is not { } script ) return base.CurrentSpread;
			// A rifle grenade is as accurate as the weapon that is only that grenade, whatever fire mode the rifle is in.
			var mode = !GrenadeMode ? FireMode : script.Modes is [var first, ..] ? first : FireModes.Semi;
			return Vector2.One * (script.GetSpread( mode, AimFraction, BipodDown ) * MovementSpreadScale( script ) * SpreadScale);
		}
	}

	void UpdateAirborneSpread( WeaponScriptData script ) =>
		_airborneSpread = Owner.IsOnGround ? _airborneSpread * MathF.Pow( 0.1f, Time.Delta / 0.1f ) : 1 + script.JumpSpreadScale;

	/// <summary>What the script's spread is multiplied by for the holder's stance and movement.</summary>
	float MovementSpreadScale( WeaponScriptData script )
	{
		if ( !Owner.IsOnGround )
		{
			// Vertical speed adds spread by its square root: nothing below a quarter of the root of the jump speed, and at most twice what
			// the jump speed itself adds. The game's jump speed is 302.
			const float jumpSpeedRoot = 17.4f;
			var verticalSpeedFraction = MathF.Sqrt( MathF.Abs( Owner.Velocity.z ) )
				.Remap( jumpSpeedRoot * 0.25f, jumpSpeedRoot, 0, 1, false );
			return 1 + _airborneSpread + Math.Clamp( verticalSpeedFraction, 0, 2 ) * script.JumpSpreadScale;
		}
		if ( IsSprinting ) return (script.MoveSpreadScale + _airborneSpread) * 2;
		float stance;
		if ( Owner.IsDucking ) stance = IsMoving ? script.CrouchMoveSpreadScale : script.CrouchSpreadScale;
		else if ( !IsMoving ) stance = 1;
		else stance = Input.Down( "walk" ) ? script.SneakSpreadScale : script.MoveSpreadScale;
		return _airborneSpread + stance;
	}

	public override void DrawCrosshair( Painter painter, Vector2 center )
	{
		if ( AimFraction >= 0.5f || ActiveScript is not { } script ) return;
		// The script's values are in pixels of a screen with 480 lines.
		var gap = script.CrosshairGap * CrosshairGapScale + _crosshairGrowth;
		Crosshair.Draw( painter, center, CanPrimaryAttack(), (gap * Screen.Height / 480 - 16) / 32 );
	}

	float CrosshairGapScale
	{
		get
		{
			if ( !HasOwner ) return 1;
			if ( !Owner.IsOnGround ) return 2;
			if ( Owner.IsDucking ) return 0.5f;
			return HorizontalSpeed > 100 ? 1.5f : 1;
		}
	}

	/// <summary>Slows the holder by the gun's weight, and more while they aim or sneak. A gun on its bipod keeps them in place.</summary>
	void UpdateMoveSpeed( WeaponScriptData script )
	{
		var (walk, run) = MovementSlowdown.ComputeCarryScales( script.Mass );
		var handlingScale = BipodDown ? 0
			: MathX.Lerp( 1, AimedMoveScale, AimFraction ) * (Input.Down( "walk" ) ? MovementSlowdown.SneakScale : 1);
		_slowdown.Apply( Owner, walk * handlingScale, run * handlingScale );
	}
}
