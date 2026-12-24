using System;

namespace Source1.Mcv;

/// <summary>What some kinds have about them all the time: the stink of the fat ones, and the smoke of the burning one.</summary>
[Hide]
public sealed class ZombieEffects : ZombieBehaviour
{
	/// <summary>A particle effect and where on the model it goes, such as "vietnam_zombies_fat_idlestink flag".</summary>
	[Property] public List<string> Worn { get; set; } = [];
	readonly List<GameObject> _shown = [];
	Model _dressed;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !Npc.IsValid() || Npc.Health <= 0 )
		{
			Enabled = false;
			return;
		}
		if ( Npc.Renderer?.Model is not { IsError: false } model || model == _dressed || !Npc.Renderer.Enabled ) return;
		_dressed = model;
		Stop();
		foreach ( var worn in Worn )
			if ( worn.Split( ' ' ) is [var name, var place] && MountedEffects.Attach( name, Anchor( place ), Mount ) is { } effect ) _shown.Add( effect );
	}

	void Stop()
	{
		foreach ( var effect in _shown ) if ( effect.IsValid() ) ITemporaryEffect.DisableLoopingEffects( effect );
		_shown.Clear();
	}

	protected override void OnDisabled() => Stop();

	/// <summary>A particle effect and a sound at a spot, on every machine.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void Burst( string mount, string particle, Vector3 position, Rotation rotation, string sound )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !string.IsNullOrEmpty( particle ) ) MountedEffects.Spawn( particle, new Transform( position, rotation ), mount );
		if ( !string.IsNullOrEmpty( sound ) && Sounds.Sound( sound, mount ) is { } played ) Sound.Play( played, position );
	}

	/// <summary>Covers the view of whoever this happened to, if it's this machine's player.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void Blind( GameObject victim, Color color, float seconds )
	{
		if ( Application.IsDedicatedServer || victim?.GetComponent<PlayerController>() is not { IsValid: true, IsProxy: false } player ) return;
		ScreenFade.Show( player.Scene.Camera, color, seconds * 0.4f, seconds * 0.6f );
	}

	/// <summary>Lets go of an effect whose object is about to be destroyed, so that what it has let out thins by itself.</summary>
	internal static void Linger( GameObject effect, float seconds )
	{
		if ( !effect.IsValid() ) return;
		effect.SetParent( null, true );
		ITemporaryEffect.DisableLoopingEffects( effect );
		effect.AddComponent<TemporaryEffect>().DestroyAfterSeconds = seconds;
	}
}

/// <summary>The fat ones throw up over whoever is close in front of them, which hurts and gets in their eyes.</summary>
[Title( "MCV Zombie Vomit" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieVomit : ZombieBehaviour
{
	[Property] public float Damage { get; set; } = 5;
	/// <summary>Seconds between one and the next.</summary>
	[Property] public float Cooldown { get; set; } = 18;
	/// <summary>How long it lasts.</summary>
	[Property] public float Length { get; set; } = 2;
	/// <summary>How long it stays in the eyes.</summary>
	[Property] public float BlindTime { get; set; } = 6;
	[Property] public float Reach { get; set; } = 96;
	/// <summary>The whole cone, in degrees.</summary>
	[Property] public float Cone { get; set; } = 50;
	[Property] public string Particle { get; set; } = "zombies_fat_vomit";
	[Property] public Color Tint { get; set; } = new( 0.35f, 0.38f, 0.08f, 0.75f );

	// The game's settings don't say how often it hurts.
	const float Interval = 0.5f;
	[Sync( SyncFlags.FromHost )] bool Spewing { get; set; }
	string _clip;
	float _release, _length;
	bool _heaving, _spewed;
	TimeSince _began;
	TimeUntil _next = 2, _nextHarm;
	GameObject _stream;

	public override IEnumerable<string> GestureChoices => [_clip];
	internal override bool HoldsArms => _heaving;
	internal override float? Speed => _heaving ? Zombie.WalkSpeed * 0.5f : null;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = FindGesture( model, sequences, "ACT_GESTURE_VOMIT_ATTACK1" );
		_release = Moment( sequences, _clip, "AE_NBZ_ATTACK_THROW", 0.4f );
		_length = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		Spewing = _heaving = false;
		_next = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !_heaving )
		{
			if ( _clip is null || !target.IsValid() || _next > 0 || Zombie.ArmsHeld || Zombie.Gap( target ) > Reach || !CanSee( target ) ) return false;
			_heaving = true;
			_spewed = false;
			_began = 0;
			PlayGesture( _clip );
			return false;
		}
		if ( !_spewed && _began >= _release )
		{
			_spewed = Spewing = true;
			_nextHarm = 0.15f;
			PlaySound( $"{Zombie.Cries}.Vomit" );
		}
		if ( Spewing && _nextHarm <= 0 )
		{
			_nextHarm = Interval;
			foreach ( var victim in Victims( WorldPosition + Vector3.Up * 40, Reach + 24 ).ToArray() )
			{
				var toward = (victim.WorldPosition - WorldPosition).WithZ( 0 );
				// Someone right against it is wide enough to be hit from further round.
				var half = Cone * 0.5f + MathF.Atan2( 16, Math.Max( toward.Length, 1 ) ).RadianToDegree();
				if ( Vector3.GetAngle( WorldRotation.Forward.WithZ( 0 ), toward ) > half || !CanSee( victim ) ) continue;
				Npc.Damage( victim, Npc.EyePosition, Npcs.CapturePoint( victim ), "acid", Damage );
				ZombieEffects.Blind( victim, Tint, BlindTime );
			}
		}
		if ( _began >= _release + Length ) Spewing = false;
		if ( _began >= Math.Max( _release + Length, _length ) ) Interrupt();
		return false;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var show = Spewing && Npc.IsValid() && Npc.Health > 0;
		if ( show && !_stream.IsValid() ) _stream = MountedEffects.Attach( Particle, Anchor( "eyes" ), Mount );
		else if ( !show && _stream.IsValid() ) Stop();
	}

	void Stop()
	{
		if ( _stream.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _stream );
		_stream = null;
	}

	protected override void OnDisabled() => Stop();
}

/// <summary>Leaves a cloud of gas behind.</summary>
[Title( "MCV Zombie Gas" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieGas : ZombieBehaviour
{
	[Property] public float Cooldown { get; set; } = 13;
	[Property] public float Radius { get; set; } = 96;
	[Property] public float CloudTime { get; set; } = 15;

	// Not in the game's settings: how near someone has to be for it to bother.
	const float Nearest = 320;
	string _clip;
	float _release, _length;
	bool _busy, _out;
	TimeSince _began;
	TimeUntil _next = 4;

	public override IEnumerable<string> GestureChoices => [_clip];
	internal override bool HoldsArms => _busy;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = FindGesture( model, sequences, "ACT_GESTURE_FART_ATTACK1" );
		_release = Moment( sequences, _clip, "AE_NBZ_ATTACK_SPECIAL", 0.34f );
		_length = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		_busy = false;
		_next = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !_busy )
		{
			if ( _clip is null || !target.IsValid() || _next > 0 || Zombie.ArmsHeld || Zombie.Gap( target ) > Nearest ) return false;
			_busy = true;
			_out = false;
			_began = 0;
			PlayGesture( _clip );
			return false;
		}
		if ( !_out && _began >= _release )
		{
			_out = true;
			PlaySound( $"{Zombie.Cries}.Fart" );
			ZombieCloud.Release( GameObject, Mount, WorldPosition + Vector3.Up * 36 - WorldRotation.Forward * 12, Radius, CloudTime );
		}
		if ( _began >= _length ) Interrupt();
		return false;
	}
}

/// <summary>The gas, which poisons whoever is in it and goes on for a while after they've left. A gas mask keeps it out.</summary>
[Hide]
public sealed class ZombieCloud : Component
{
	[Property] public string MountName { get; set; }
	[Property] public float Radius { get; set; }
	[Property] public float Lifetime { get; set; }
	[Property] public GameObject Source { get; set; }
	TimeSince _age;
	TimeUntil _nextBreath = 0.5f;
	GameObject _smoke;

	internal static void Release( GameObject source, string mount, Vector3 position, float radius, float lifetime )
	{
		var go = new GameObject( false, "Zombie gas" );
		go.Tags.Add( "removable" );
		go.WorldPosition = position;
		var cloud = go.AddComponent<ZombieCloud>();
		cloud.MountName = mount;
		cloud.Radius = radius;
		cloud.Lifetime = lifetime;
		cloud.Source = source;
		go.Enabled = true;
		go.NetworkSpawn();
	}

	protected override void OnStart()
	{
		_age = 0;
		if ( !Application.IsDedicatedServer ) _smoke = MountedEffects.Attach( "zombies_fat_fart_cloud", GameObject, MountName );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( _age > Lifetime )
		{
			GameObject.Destroy();
			return;
		}
		if ( _nextBreath > 0 ) return;
		_nextBreath = 0.5f;
		foreach ( var person in Scene.FindInPhysics( new Sphere( WorldPosition, Radius ) )
			.Select( thing => thing.GetComponentInParent<PlayerController>()?.GameObject ?? thing.GetComponentInParent<Sandbox.Npcs.BaseNpc>()?.GameObject ).Where( person => person.IsValid() ).Distinct().ToArray() )
			if ( !person.GetComponent<Zombie>().IsValid() && !GasMask.Wears( person ) ) ZombiePoison.Give( person, Source );
	}

	protected override void OnDestroy() => ZombieEffects.Linger( _smoke, 4 );
}

/// <summary>Someone who has breathed the gas. These are the game's vietnam_poison_aftermath settings.</summary>
[Hide]
public sealed class ZombiePoison : Component
{
	const float Duration = 4, Interval = 0.2f, Damage = 1;
	static readonly Color Sick = new( 0.3f, 0.36f, 0.1f, 0.3f );
	TimeUntil _expires, _next;
	GameObject _source;

	internal static void Give( GameObject victim, GameObject source )
	{
		if ( Npcs.HealthOf( victim ) is not { Health: > 0 } ) return;
		var poison = victim.GetOrAddComponent<ZombiePoison>();
		poison.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
		poison._expires = Duration;
		poison._source = source;
		ZombieEffects.Blind( victim, Sick, 1.5f );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || _next > 0 ) return;
		_next = Interval;
		if ( _expires <= 0 || Npcs.HealthOf( GameObject ) is not { Health: > 0 } health )
		{
			Destroy();
			return;
		}
		var harm = new DamageInfo( Damage, _source.IsValid() ? _source : null, _source.IsValid() ? _source : null ) { Position = WorldPosition };
		harm.Tags.Add( "gas" );
		health.OnDamage( harm );
	}
}

/// <summary>The leaking barrel on its back leaves pools to step in.</summary>
[Title( "MCV Zombie Leak" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieLeak : ZombieBehaviour
{
	[Property] public float Damage { get; set; } = 15;
	[Property] public float Lifetime { get; set; } = 21;

	// Not in the game's settings: how far it goes between pools.
	const float Spacing = 160;
	Vector3 _last;

	protected override void OnStart() => _last = WorldPosition;

	public override bool Think( GameObject target )
	{
		if ( !target.IsValid() || Npc.IsAirborne || WorldPosition.Distance( _last ) < Spacing ) return false;
		_last = WorldPosition;
		var above = WorldPosition - WorldRotation.Forward * 20 + Vector3.Up * 40;
		var ground = Scene.Trace.Ray( above, above + Vector3.Down * 120 ).WithoutTags( "trigger", "player", "npc", "projectile", "debris", "playerclip" ).IgnoreGameObjectHierarchy( GameObject ).Run();
		if ( ground.Hit && ground.Normal.z > 0.7f ) ZombieSlime.Drop( GameObject, Mount, ground.HitPosition, ground.Normal, Damage, Lifetime );
		return false;
	}
}

/// <summary>A pool of slime, which bursts under whoever steps in it and dries up after a while.</summary>
[Hide]
public sealed class ZombieSlime : Component
{
	const string Effect = "vietnam_zombies_fat_orange_idle_droppedAO_";
	[Property] public string MountName { get; set; }
	[Property] public float Damage { get; set; }
	[Property] public float Lifetime { get; set; }
	[Property] public GameObject Source { get; set; }
	/// <summary>Which of the model's shapes it is.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Shape { get; set; }
	SkinnedModelRenderer _renderer;
	Model _shaped;
	GameObject _bubbles;
	TimeSince _age;

	internal static void Drop( GameObject source, string mount, Vector3 position, Vector3 normal, float damage, float lifetime )
	{
		var go = new GameObject( false, "Zombie slime" );
		go.Tags.Add( "removable" );
		go.WorldPosition = position;
		go.WorldRotation = Rotation.FromToRotation( Vector3.Up, normal ) * Rotation.FromYaw( Game.Random.Float( 0, 360 ) );
		var slime = go.AddComponent<ZombieSlime>();
		slime.MountName = mount;
		slime.Damage = damage;
		slime.Lifetime = lifetime;
		slime.Source = source;
		slime.Shape = Game.Random.Int( 0, 1000 );
		go.Enabled = true;
		go.NetworkSpawn();
		ZombieEffects.Burst( mount, Effect + "splash", position, Rotation.LookAt( normal ), "Vietnam_Zombie_OrangeBloat.GooSplash" );
	}

	protected override void OnStart()
	{
		_age = 0;
		var visual = new GameObject( GameObject, false, "Visual" ) { NetworkMode = NetworkMode.Never };
		_renderer = visual.AddComponent<SkinnedModelRenderer>();
		_renderer.UseAnimGraph = false;
		var loader = visual.AddComponent<MountedModel>();
		loader.MountName = MountName;
		loader.ModelPath = "models/zombies/toxic_slime.mdl";
		loader.Renderer = _renderer;
		visual.Enabled = true;
		if ( !Application.IsDedicatedServer ) _bubbles = MountedEffects.Attach( Effect + "small", GameObject, MountName );
	}

	protected override void OnUpdate()
	{
		if ( !_renderer.IsValid() || _renderer.Model is not { IsError: false } model || model == _shaped ) return;
		_shaped = model;
		if ( model.Parts.Get( "body" ) is { } shapes ) _renderer.SetBodyGroup( "body", Shape % shapes.Choices.Count );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( _age > Lifetime )
		{
			Go( "decay", null );
			return;
		}
		if ( _age < 0.5f ) return;
		foreach ( var thing in Scene.FindInPhysics( new BBox( WorldPosition + new Vector3( -20, -20, -4 ), WorldPosition + new Vector3( 20, 20, 12 ) ) ) )
		{
			var victim = thing.GetComponentInParent<PlayerController>()?.GameObject ?? thing.GetComponentInParent<Sandbox.Npcs.BaseNpc>()?.GameObject;
			if ( !victim.IsValid() || victim.GetComponent<Zombie>().IsValid() || Npcs.HealthOf( victim ) is not { Health: > 0 } health ) continue;
			var harm = new DamageInfo( Damage, Source.IsValid() ? Source : GameObject, GameObject ) { Position = victim.WorldPosition, Origin = WorldPosition };
			harm.Tags.Add( "acid" );
			health.OnDamage( harm );
			Go( "explode", "Vietnam_Zombie_OrangeBloat.GooExplode" );
			return;
		}
	}

	void Go( string effect, string sound )
	{
		ZombieEffects.Burst( MountName, Effect + effect, WorldPosition, WorldRotation, sound );
		GameObject.Destroy();
	}

	protected override void OnDestroy() => ZombieEffects.Linger( _bubbles, 2 );
}
