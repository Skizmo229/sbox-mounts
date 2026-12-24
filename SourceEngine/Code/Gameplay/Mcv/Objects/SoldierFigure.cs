namespace Source1.Mcv;

/// <summary>The soldier in a <see cref="SoldierPreview"/>, who stands as in the game's own menus.</summary>
[Hide]
public sealed class SoldierFigure : Component
{
	// The clip that the soldier stands in.
	const string Stance = "noweapon_menu";
	const string HeadBone = "ValveBiped.Bip01_Head1";

	internal Army Army { get; set; }
	internal Look Look { get; set; }
	/// <summary>Whether the soldier can be seen, with everything that they wear.</summary>
	internal bool IsReady { get; private set; }
	/// <summary>The place of the head, in inches.</summary>
	internal Vector3 Head { get; private set; } = new( 0, 0, 64 );

	readonly SoldierDress _dress = new();
	readonly SoldierReadiness _readiness = new();
	AnimationPlayer _animation = new();
	SkinnedModelRenderer _body;
	/// <summary>The model and the outfit (in JSON) that the soldier has now, and the outfit that the JSON was made of.</summary>
	string _face, _clothes;
	Outfit _written;

	protected override void OnUpdate()
	{
		if ( Look is not { } look || Army is null ) return;
		if ( _face != look.Face || !_body.IsValid() ) Make( look.Face );
		if ( _written != look.Clothes ) (_written, _clothes) = (look.Clothes, Json.Serialize( look.Clothes ));
		_dress.Update( _body, Army, _clothes );

		var stands = _body.Model is { IsError: false } && _animation.Ensure( _body, [(Stance, true)] );
		if ( stands ) _animation.Tick();
		// Once the soldier has been seen, they stay visible while a part of their clothes changes.
		if ( !IsReady ) IsReady = stands && _dress.IsReady && _readiness.Check( _body, _dress.Worn );
		if ( IsReady && _body.TryGetBoneTransform( HeadBone, out var head ) ) Head = head.Position;
	}

	/// <summary>Makes a new body for another face.</summary>
	void Make( string face )
	{
		if ( _body.IsValid() ) _body.GameObject.Destroy();
		_dress.Clear();
		_animation.Dispose();
		_animation = new();
		_readiness.Reset();
		(_face, IsReady) = (face, false);

		var go = new GameObject( GameObject, false, "Body" );
		_body = go.AddComponent<SkinnedModelRenderer>();
		_body.UseAnimGraph = false;
		var mounted = go.AddComponent<MountedModel>();
		(mounted.MountName, mounted.ModelPath, mounted.Renderer) = ("mcv", face, _body);
		go.Enabled = true;
	}

	protected override void OnDestroy() => _animation.Dispose();
}
