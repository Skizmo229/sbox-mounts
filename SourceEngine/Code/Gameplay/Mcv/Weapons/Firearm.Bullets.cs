using System;

namespace Source1.Mcv;

/// <summary>
/// What a bullet does: the damage by distance and by where it hits, the walls it goes through and the surfaces it glances off.
/// </summary>
public partial class Firearm
{
	/// <summary>The most things one bullet goes through.</summary>
	const int MaxWalls = 4;

	/// <summary>Fires all bullets of one shot. Returns the first thing that each of them hit.</summary>
	protected override SceneTraceResult[] TraceVolley( int count, Vector2 spread )
	{
		if ( Script is not { } script ) return base.TraceVolley( count, spread );
		var hits = new SceneTraceResult[count];
		var beyond = new List<ShotEffect>();
		var aim = AimRay;
		for ( var i = 0; i < count; i++ )
			hits[i] = Shoot( script, aim with { Forward = aim.Forward.WithAimCone( spread.x, spread.y ) }, beyond );
		if ( beyond.Count > 0 ) ImpactsBeyond( [.. beyond] );
		AddHeat( script );
		return hits;
	}

	/// <summary>
	/// Fires one bullet, which can go through up to four things or glance off one. Returns the first thing it hit. The marks it leaves
	/// after that are added to <paramref name="beyond"/>.
	/// </summary>
	SceneTraceResult Shoot( ScriptWeapon script, Ray ray, List<ShotEffect> beyond )
	{
		SceneTraceResult first = default;
		var damage = Ballistics.Damage;
		var traveled = 0f;
		// The body the bullet has last gone into. Each body is hurt once, however many of its parts are in the bullet's way.
		GameObject body = null;
		for ( var wall = 0; ; wall++ )
		{
			// This trace is a line without a radius, as the game's own are. One with a radius can report a hit at distance 0 when it meets
			// a surface at exactly a right angle.
			var trace = BulletTrace( ray, Ballistics.Range - traveled, 0 );
			var hit = (body.IsValid() ? trace.IgnoreGameObjectHierarchy( body ) : trace).Run();
			if ( wall == 0 ) first = hit;
			else if ( hit.Hit ) beyond.Add( Mark( hit ) );
			if ( !hit.Hit ) return first;

			traveled += hit.Distance;
			// As in the game, the damage drops by the whole distance so far at each thing the bullet hits, not just by the last stretch.
			damage *= MathF.Pow( script.RangeModifier ?? 1, traveled / 500 );
			if ( damage > RicochetDamage && Ricochet( hit, ray.Forward, out var away, out var sound ) )
			{
				// What turned the bullet isn't hurt. The next thing in its new way takes all the damage it has left, and there it ends.
				Ricocheted( hit.HitPosition, sound );
				var last = BulletTrace( new Ray( hit.HitPosition + hit.Normal * 0.1f, away ), Ballistics.Range - traveled, 0 ).Run();
				if ( !last.Hit ) return first;
				beyond.Add( Mark( last ) );
				ShootBullet( last, damage * BodyShare( script, last ), Ballistics.Force );
				return first;
			}
			ShootBullet( hit, damage * BodyShare( script, hit ), Ballistics.Force );
			if ( wall == MaxWalls || !Exit( script, hit, ray.Forward, out var exit, out var divisor ) ) return first;
			if ( damage / divisor < 1 ) return first;

			if ( Npcs.IsCharacter( hit.GameObject ) ) body = hit.GameObject.Root;
			damage /= divisor;
			beyond.Add( Mark( exit ) );
			traveled += exit.HitPosition.Distance( hit.HitPosition );
			ray = new Ray( exit.HitPosition + ray.Forward * 0.1f, ray.Forward );
		}
	}

	/// <summary>Bullets with this much damage left, or less, don't glance off anything.</summary>
	const float RicochetDamage = 30;
	/// <summary>How much a bullet that glances off may stray from a mirror's reflection, along each axis.</summary>
	const float RicochetScatter = 0.04362f;

	/// <summary>
	/// Whether a bullet glances off what it hit. It does so only at a slight angle, of at most 8.6 degrees on metal, and even then not
	/// often.
	/// </summary>
	/// <param name="hit">What the bullet hit.</param>
	/// <param name="forward">The bullet's direction.</param>
	/// <param name="away">The direction it goes on in.</param>
	/// <param name="sound">The sound of it.</param>
	bool Ricochet( in SceneTraceResult hit, Vector3 forward, out Vector3 away, out string sound )
	{
		away = default;
		sound = null;
		if ( hit.Distance <= 0 || hit.HasTag( "source1_sky" ) || Npcs.IsCharacter( hit.GameObject ) ) return false;
		// The sine of the angle between the bullet and the surface. No surface deflects a bullet that comes in steeper than this limit.
		var steepness = -forward.Dot( hit.Normal );
		if ( steepness is < 0 or >= 0.15f ) return false;
		// The chance in percent, and the steepest angle, by the letter that the game gives the surface's material.
		var (chance, steepest, kind) = SourceWaterMap.IsUnderwater( Scene, hit.HitPosition ) ? (5, 0.12f, "Water")
			: ContentMount?.SurfaceGameMaterial( ImpactSurface( hit ) ) switch
			{
				'M' => (25, 0.15f, "Metal"),
				'C' => (10, 0.12f, "Concrete"),
				'D' => (5, 0.08f, "Dirt"),
				'J' => (2, 0.05f, "Grass"),
				_ => (0, 0f, null)
			};
		if ( steepness >= steepest || Game.Random.Int( 0, 100 ) >= chance ) return false;
		float Off() => Game.Random.Float( -RicochetScatter, RicochetScatter );
		away = (forward + hit.Normal * (2 * steepness) + new Vector3( Off(), Off(), Off() )).Normal;
		sound = $"Bullet.Ricochet{kind}";
		return true;
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void Ricocheted( Vector3 position, string sound )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( sound, MountContent.OfWeapon( this ) ) is { } heard ) Sound.Play( heard, position );
	}

	/// <summary>The mark that a bullet leaves where it hit something.</summary>
	static ShotEffect Mark( in SceneTraceResult hit ) =>
		new( hit.HitPosition, true, hit.Normal, hit.GameObject, ImpactSurface( hit ), hit.StartPosition, NoEvents: true );

	/// <summary>The share of a weapon's damage that a hit does, for the part of the body it hit.</summary>
	internal static float BodyShare( ScriptWeapon script, in SceneTraceResult hit )
	{
		var part = hit.Hitbox?.Tags;
		var share = script.HitScale( part );
		// The Sandbox game doubles the damage to a head by itself.
		return part?.Has( DamageTags.Headshot ) == true && Npcs.IsCharacter( hit.GameObject ) ? share * 0.5f : share;
	}

	/// <summary>
	/// Finds the far side of what a bullet hit. False if the bullet's gun doesn't get through that material, or if it's too thick.
	/// </summary>
	/// <param name="script">The script of the bullet's gun.</param>
	/// <param name="hit">Where the bullet went in.</param>
	/// <param name="forward">The bullet's direction.</param>
	/// <param name="exit">Where it comes out.</param>
	/// <param name="divisor">What its damage is divided by on the way through.</param>
	bool Exit( ScriptWeapon script, in SceneTraceResult hit, Vector3 forward, out SceneTraceResult exit, out float divisor )
	{
		exit = default;
		divisor = 1;
		if ( hit.HasTag( "source1_sky" ) ) return false;
		var material = Material( ContentMount?.SurfaceGameMaterial( ImpactSurface( hit ) ) ?? '\0' );
		(var depth, divisor) = script.Penetration.GetValueOrDefault( material, (0, 1) );
		// Looks back at the wall from further and further along the bullet's way, for the nearest open air behind it. Something else may
		// stand just past a thin wall.
		const float step = 4;
		for ( var reach = Math.Min( step, depth ); depth > 0; reach = Math.Min( reach + step, depth ) )
		{
			var back = BulletTrace( new Ray( hit.HitPosition + forward * reach, -forward ), reach, 0 ).Run();
			if ( back.Hit && !back.StartedSolid && back.Distance > 0 && back.Distance < reach - 0.01f )
			{
				exit = back;
				return true;
			}
			if ( reach >= depth ) break;
		}
		return false;
	}

	/// <summary>
	/// The kind of material that a script gives a penetration depth for, by the character that the game's surface files have for a surface.
	/// </summary>
	static ScriptWeapon.Materials Material( char surface ) => surface switch
	{
		'M' => ScriptWeapon.Materials.Metal,
		'Y' or 'L' => ScriptWeapon.Materials.Glass,
		'C' or 'R' or (char)2 or (char)3 => ScriptWeapon.Materials.Concrete,
		'W' or 'T' or (char)13 => ScriptWeapon.Materials.Wood,
		_ => ScriptWeapon.Materials.Other
	};

	/// <summary>Draws the marks that bullets left after the first thing they hit.</summary>
	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ImpactsBeyond( ShotEffect[] marks )
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var mark in marks ) OnShootImpact( mark );
	}
}
