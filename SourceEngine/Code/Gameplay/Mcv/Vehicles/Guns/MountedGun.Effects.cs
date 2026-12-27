namespace Source1.Mcv;

/// <summary>What every machine shows of the gun: its clips, turning barrels, sounds and particles, and the gunner's readout.</summary>
public sealed partial class MountedGun
{
	/// <summary>The clips of the gun's model, and whether each loops.</summary>
	static readonly (string, bool)[] Sequences =
		[("idle", true), ("activate", false), ("fire", false), ("retract", false), ("idle_inactive", true)];

	readonly AnimationPlayer _animation = new();
	/// <summary>The motor that turns the barrels.</summary>
	SoundHandle _motorSound;
	/// <summary>The fire of a minigun, which is a single sound.</summary>
	SoundHandle _fireLoop;
	TimeSince _sinceMannedChanged, _sinceShotShown;
	/// <summary>When the next round is heard going into a gun that is loaded by hand.</summary>
	TimeUntil? _nextLoadSound;
	bool _wasManned, _wasSpinning, _wasOverheated, _isHidden;

	/// <summary>The bone that turns the barrels, once it is found.</summary>
	GameObject _barrelBone;
	Rotation _barrelRestRotation;
	/// <summary>The barrels' axis in the space of the bone.</summary>
	Vector3 _barrelAxis;
	/// <summary>Degrees that the barrels have turned.</summary>
	float _barrelAngle;

	/// <summary>Plays the gun's clips, and points it where the gunner aims.</summary>
	void Animate( PlayerController player, bool manned )
	{
		if ( !_animation.Ensure( Renderer, Sequences, "idle_inactive" ) ) return;
		// A network refresh can bring back the prefab's setting. Without the graph, nothing poses the model, and its gun hangs under the
		// tripod.
		if ( !Renderer.UseAnimGraph ) Renderer.UseAnimGraph = true;
		if ( manned != _wasManned ) _animation.Play( manned ? "activate" : "retract", restart: true );
		else if ( _animation.Finished && _animation.Current is "activate" or "fire" ) _animation.Play( "idle" );
		else if ( _animation.Finished && _animation.Current == "retract" ) _animation.Play( "idle_inactive" );
		if ( manned )
		{
			var aim = GetAimAngles( player );
			_animation.SetPoseParameter( "aim_yaw", aim.yaw );
			// Like the angle, the pose parameter grows as the barrel dips.
			_animation.SetPoseParameter( "aim_pitch", aim.pitch < 0 ? aim.pitch * UpPoseScale : aim.pitch );
		}
		_animation.Tick();
		SpinBarrels();
	}

	/// <summary>Turns the barrels of a minigun.</summary>
	void SpinBarrels()
	{
		if ( SpinBone is null || Application.IsDedicatedServer ) return;
		if ( !_barrelBone.IsValid() )
		{
			if ( Renderer.GetBoneObject( SpinBone ) is not { IsValid: true } bone ) return;
			if ( Renderer.GetAttachment( "muzzle" ) is not { } muzzle ) return;
			_barrelBone = bone;
			_barrelRestRotation = bone.LocalRotation;
			_barrelAxis = bone.WorldRotation.Inverse * muzzle.Rotation.Forward;
			bone.Flags |= GameObjectFlags.ProceduralBone;
		}
		// Three turns a second at full speed.
		_barrelAngle = (_barrelAngle + SpinFraction * 1080 * Time.Delta) % 360;
		_barrelBone.LocalRotation = _barrelRestRotation * Rotation.FromAxis( _barrelAxis, _barrelAngle );
	}

	/// <summary>Gives the bone back to the model's animation.</summary>
	void ResetBarrels()
	{
		if ( _barrelBone.IsValid() )
		{
			_barrelBone.LocalRotation = _barrelRestRotation;
			_barrelBone.Flags &= ~GameObjectFlags.ProceduralBone;
		}
		_barrelBone = null;
	}

	/// <summary>Starts and stops the sounds and the smoke that follow from the synced state.</summary>
	void UpdateEffects()
	{
		if ( Application.IsDedicatedServer ) return;
		var spinning = SpinUpTime > 0 && GetOccupant().IsValid() && SpinFraction > 0 && !IsBroken;
		if ( spinning != _wasSpinning )
		{
			_wasSpinning = spinning;
			_motorSound?.Stop();
			_motorSound = null;
			PlaySound( $"Weapon_Foley_Turrets_{SoundName}.{(spinning ? "WindUp" : "WindDown")}" );
			if ( spinning && Sounds.Sound( $"Weapon_Foley_Turrets_{SoundName}.MotorLoop", MountName ) is { } loop )
				_motorSound = GameObject.PlaySound( loop );
		}
		if ( IsOverheated && !_wasOverheated )
		{
			PlaySound( $"Weapon_Foley_Turrets_{SoundName}.Overheat" );
			AttachEffect( "vietnam_turrets_overheat", "muzzle" );
		}
		_wasOverheated = IsOverheated;
		if ( _fireLoop is not null && _sinceShotShown > 0.15f ) StopFireLoop();
		if ( _nextLoadSound is { } cycle && cycle )
		{
			_nextLoadSound = null;
			PlaySound( $"Weapon_Foley_Turrets_{SoundName}.Cycle" );
		}
	}

	void StopFireLoop()
	{
		_fireLoop?.Stop();
		_fireLoop = null;
	}

	/// <summary>Hides a gun that has exploded, and turns off its colliders, until it is back.</summary>
	void UpdateVisibility()
	{
		if ( IsBroken == _isHidden ) return;
		_isHidden = IsBroken;
		foreach ( var renderer in GetComponentsInChildren<ModelRenderer>( true ) ) renderer.Enabled = !_isHidden;
		foreach ( var collider in GetComponentsInChildren<Collider>( true ) ) collider.Enabled = !_isHidden;
	}

	/// <summary>Shows a shot on every machine: its sounds, muzzle flash, cases and impact.</summary>
	/// <param name="end">Where the shot ends.</param>
	/// <param name="isHit">Whether a bullet has hit something there.</param>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowShot( Vector3 end, bool isHit, Vector3 normal, GameObject hitObject, Surface surface )
	{
		if ( Application.IsDedicatedServer || !Renderer.IsValid() ) return;
		_sinceShotShown = 0;
		// A minigun's fire is a single sound.
		if ( SpinUpTime <= 0 ) PlaySound( $"Weapon_Turrets_{SoundName}.Single" );
		else if ( _fireLoop is not { IsPlaying: true } && Sounds.Sound( $"Weapon_Turrets_{SoundName}.SingleLoop", MountName ) is { } loop )
			_fireLoop = GameObject.PlaySound( loop );
		if ( _animation.IsReady ) _animation.Play( "fire", restart: true );
		AttachEffect( MuzzleFlash, "muzzle" );
		if ( Casings is not null ) AttachEffect( Casings, "shell_eject" );
		if ( IsHandLoaded ) _nextLoadSound = 0.8f;
		if ( BlastRadius > 0 ) return;
		var muzzle = Renderer.GetAttachment( "muzzle" )?.Position ?? WorldPosition;
		GunFire.ShowBullet( new( end, isHit, normal, hitObject, surface, muzzle ), muzzle, MountName );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void ShowExplosion( Vector3 at )
	{
		if ( Application.IsDedicatedServer ) return;
		MountedEffects.Spawn( "vietnam_turrets_explosion", new Transform( at ), MountName );
		if ( Sounds.Sound( "Weapon_Turrets_Generic.Explosion", MountName ) is { } sound ) Sound.Play( sound, at );
	}

	/// <summary>Has the gun's material glow with the heat.</summary>
	void OnHeatChanged( float previous, float heat )
	{
		if ( !Application.IsDedicatedServer && Renderer.IsValid() ) Renderer.Attributes.Set( "SourceEntityHeat", heat );
	}

	/// <summary>Plays one of the game's sounds at the gun.</summary>
	void PlaySound( string name )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( name, MountName ) is { } sound ) GameObject.PlaySound( sound );
	}

	/// <summary>Attaches particles of the game to an attachment of the gun's model.</summary>
	void AttachEffect( string effect, string attachment )
	{
		if ( Renderer.IsValid() && Renderer.GetAttachmentObject( attachment ) is { IsValid: true } anchor )
			MountedEffects.Attach( effect, anchor, MountName );
	}

	/// <summary>
	/// Draws a crosshair, the gun's name and rounds, and a bar for its heat. Sizes are for a screen that is 1080 pixels high.
	/// </summary>
	void DrawHud()
	{
		if ( !Scene.Camera.IsValid() ) return;
		using var painter = Scene.Camera.BeginHud();
		var screen = Scene.Camera.ScreenRect.Size;
		var scale = screen.y / 1080;
		GunHud.DrawCrosshair( painter, screen * 0.5f, scale );

		var center = new Vector2( screen.x * 0.5f, screen.y * 0.82f );
		var note = Ammo <= 0 ? "out of ammunition" : IsOverheated ? "overheated" : $"{Ammo} / {Capacity}";
		var color = Ammo > 0 && !IsOverheated ? Color.White : new Color( 1, 0.3f, 0.2f );
		GunHud.DrawText( painter, $"{Title}   {note}", color, 24 * scale,
			new Rect( center.x - 300 * scale, center.y - 34 * scale, 600 * scale, 30 * scale ) );
		if ( HeatPerShot <= 0 ) return;
		var bar = new Rect( center.x - 110 * scale, center.y, 220 * scale, 6 * scale );
		painter.Fill = Color.Black.WithAlpha( 0.5f );
		painter.Rect( bar );
		painter.Fill = IsOverheated ? new Color( 1, 0.25f, 0.15f ) : Color.Lerp( Color.White, new Color( 1, 0.55f, 0.1f ), Heat );
		painter.Rect( new Rect( bar.Left, bar.Top, bar.Width * Heat.Clamp( 0, 1 ), bar.Height ) );
	}
}
