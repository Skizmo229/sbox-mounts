using System;

namespace Source1.Mcv;

/// <summary>Bullets: damage falloff over distance and by body part, penetration and ricochets.</summary>
public partial class Firearm
{
	const int MaxPenetrations = 4;
	/// <summary>Bullets with this much damage left, or less, don't ricochet.</summary>
	const float MinRicochetDamage = 30;
	/// <summary>Largest deviation from a mirror's reflection, along each axis of the unit direction.</summary>
	const float RicochetScatter = 0.04362f;

	protected override SceneTraceResult[] TraceVolley( int count, Vector2 spread )
	{
		if ( Script is not { } script ) return base.TraceVolley( count, spread );
		var hits = new SceneTraceResult[count];
		var laterImpacts = new List<ShotEffect>();
		var aim = NpcControlled ? GetNpcAim( AimRay ) : AimRay;
		for ( var i = 0; i < count; i++ )
			hits[i] = FireBullet( script, aim with { Forward = aim.Forward.WithAimCone( spread.x, spread.y ) }, laterImpacts );
		if ( laterImpacts.Count > 0 ) LaterImpactEffects( [.. laterImpacts] );
		AddHeat( script );
		return hits;
	}

	/// <summary>Fires one bullet. Returns its first hit and adds the others to <paramref name="laterImpacts"/>.</summary>
	SceneTraceResult FireBullet( WeaponScriptData script, Ray ray, List<ShotEffect> laterImpacts )
	{
		SceneTraceResult firstHit = default;
		var damage = Ballistics.Damage;
		var traveled = 0f;
		// Each character is hurt once, however many of their hitboxes are in the bullet's way.
		GameObject lastCharacter = null;
		for ( var penetrations = 0; ; penetrations++ )
		{
			// A line without a radius, as in the game. A trace with one can report a hit at distance 0 on a surface at exactly a right
			// angle.
			var trace = BulletTrace( ray, Ballistics.Range - traveled, 0 );
			var hit = (lastCharacter.IsValid() ? trace.IgnoreGameObjectHierarchy( lastCharacter ) : trace).Run();
			if ( penetrations == 0 ) firstHit = hit;
			else if ( hit.Hit ) laterImpacts.Add( MakeImpact( hit ) );
			if ( !hit.Hit ) return firstHit;

			traveled += hit.Distance;
			// As in the game, each hit applies the falloff for the whole distance so far, not just for the last stretch.
			damage *= MathF.Pow( script.RangeModifier ?? 1, traveled / 500 );
			if ( damage > MinRicochetDamage && TryRicochet( hit, ray.Forward, out var direction, out var sound ) )
			{
				// A ricochet doesn't hurt what turned the bullet. It ends at the next thing it hits.
				RicochetEffects( hit.HitPosition, sound );
				var last = BulletTrace( new Ray( hit.HitPosition + hit.Normal * 0.1f, direction ), Ballistics.Range - traveled, 0 ).Run();
				if ( !last.Hit ) return firstHit;
				laterImpacts.Add( MakeImpact( last ) );
				ShootBullet( last, damage * GetHitDamageScale( script, last ), Ballistics.Force );
				return firstHit;
			}
			ShootBullet( hit, damage * GetHitDamageScale( script, hit ), Ballistics.Force );
			if ( penetrations == MaxPenetrations ) return firstHit;
			if ( !TryPenetrate( script, hit, ray.Forward, out var exit, out var divisor ) ) return firstHit;
			if ( damage / divisor < 1 ) return firstHit;

			if ( Npcs.IsCharacter( hit.GameObject ) ) lastCharacter = hit.GameObject.Root;
			damage /= divisor;
			laterImpacts.Add( MakeImpact( exit ) );
			traveled += exit.HitPosition.Distance( hit.HitPosition );
			ray = new Ray( exit.HitPosition + ray.Forward * 0.1f, ray.Forward );
		}
	}

	/// <summary>Whether a bullet ricochets off what it hit, and in which direction. Even at a shallow angle few do.</summary>
	bool TryRicochet( in SceneTraceResult hit, Vector3 forward, out Vector3 direction, out string sound )
	{
		direction = default;
		sound = null;
		if ( hit.Distance <= 0 || hit.HasTag( "source1_sky" ) || Npcs.IsCharacter( hit.GameObject ) ) return false;
		// The sine of the angle between bullet and surface.
		var steepness = -forward.Dot( hit.Normal );
		if ( steepness is < 0 or >= BulletSurfaces.MaxSteepness ) return false;
		var ricochet = SourceWaterMap.IsUnderwater( Scene, hit.HitPosition ) ? BulletSurfaces.WaterRicochet
			: BulletSurfaces.GetRicochet( ContentMount?.SurfaceGameMaterial( ImpactSurface( hit ) ) );
		if ( steepness >= ricochet.MaxSteepness || Game.Random.Int( 0, 100 ) >= ricochet.Chance ) return false;
		float RandomScatter() => Game.Random.Float( -RicochetScatter, RicochetScatter );
		direction = (forward + hit.Normal * (2 * steepness) + new Vector3( RandomScatter(), RandomScatter(), RandomScatter() )).Normal;
		sound = ricochet.Sound;
		return true;
	}

	/// <summary>Finds where a bullet leaves what it hit. False if the material stops it or is too thick for its gun.</summary>
	/// <param name="divisor">What the bullet's damage is divided by on the way through.</param>
	bool TryPenetrate( WeaponScriptData script, in SceneTraceResult hit, Vector3 forward, out SceneTraceResult exit, out float divisor )
	{
		exit = default;
		divisor = 1;
		if ( hit.HasTag( "source1_sky" ) ) return false;
		var material = BulletSurfaces.GetPenetrationMaterial( ContentMount?.SurfaceGameMaterial( ImpactSurface( hit ) ) ?? '\0' );
		(var maxThickness, divisor) = script.Penetration.GetValueOrDefault( material, new( 0, 1 ) );
		// Traces back at the surface from further and further behind it, to find the nearest exit. Something else may stand just past a
		// thin wall.
		const float step = 4;
		for ( var probeDepth = Math.Min( step, maxThickness ); maxThickness > 0; probeDepth = Math.Min( probeDepth + step, maxThickness ) )
		{
			var backTrace = BulletTrace( new Ray( hit.HitPosition + forward * probeDepth, -forward ), probeDepth, 0 ).Run();
			if ( backTrace.Hit && !backTrace.StartedSolid && backTrace.Distance > 0 && backTrace.Distance < probeDepth - 0.01f )
			{
				exit = backTrace;
				return true;
			}
			if ( probeDepth >= maxThickness ) break;
		}
		return false;
	}

	float GetHitDamageScale( WeaponScriptData script, in SceneTraceResult hit ) =>
		GetBodyDamageScale( script, hit ) * GetVictimDamageScale( hit.GameObject );

	/// <summary>The share of a weapon's damage that a hit does to the body part it hit.</summary>
	internal static float GetBodyDamageScale( WeaponScriptData script, in SceneTraceResult hit )
	{
		var part = hit.Hitbox?.Tags;
		var scale = script.GetBodyDamageScale( part );
		// The Sandbox game doubles headshot damage by itself.
		return part?.Has( DamageTags.Headshot ) == true && Npcs.IsCharacter( hit.GameObject ) ? scale * 0.5f : scale;
	}

	static ShotEffect MakeImpact( in SceneTraceResult hit ) =>
		new( hit.HitPosition, true, hit.Normal, hit.GameObject, ImpactSurface( hit ), hit.StartPosition, NoEvents: true );

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void LaterImpactEffects( ShotEffect[] impacts )
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var impact in impacts ) OnShootImpact( impact );
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void RicochetEffects( Vector3 position, string sound )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( sound, MountContent.OfWeapon( this ) ) is { } heard ) Sound.Play( heard, position );
	}
}
