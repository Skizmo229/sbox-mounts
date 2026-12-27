namespace Source1.Mcv;

/// <summary>The soldier in a <see cref="SoldierPreview"/>, who stands as in the game's own menus.</summary>
[Hide]
public sealed class SoldierFigure : Component
{
	const string IdleSequence = "noweapon_menu";
	const string HeadBone = "ValveBiped.Bip01_Head1";

	internal Army Army { get; set; }
	internal SoldierLook Look { get; set; }
	/// <summary>Whether the soldier can be seen with everything that they wear.</summary>
	internal bool IsReady { get; private set; }
	internal Vector3 HeadPosition { get; private set; } = new( 0, 0, 64 );

	readonly SoldierDresser _dresser = new();
	readonly SoldierReadiness _readiness = new();
	AnimationPlayer _animation = new();
	SkinnedModelRenderer _body;
	string _bodyModelPath;
	string _outfitJson;
	/// <summary>What the JSON was made of.</summary>
	Outfit _serializedOutfit;

	protected override void OnUpdate()
	{
		if ( Look is not { } look || Army is null ) return;
		if ( _bodyModelPath != look.ModelPath || !_body.IsValid() ) CreateBody( look.ModelPath );
		if ( _serializedOutfit != look.Outfit ) (_serializedOutfit, _outfitJson) = (look.Outfit, Json.Serialize( look.Outfit ));
		_dresser.Update( _body, Army, _outfitJson );

		var isPosed = _body.Model is { IsError: false } && _animation.Ensure( _body, [(IdleSequence, true)] );
		if ( isPosed ) _animation.Tick();
		// Once the soldier has been seen, they stay visible while a part of their clothes changes.
		if ( !IsReady ) IsReady = isPosed && _dresser.IsReady && _readiness.IsReady( _body, _dresser.WornModels );
		if ( IsReady && _body.TryGetBoneTransform( HeadBone, out var head ) ) HeadPosition = head.Position;
	}

	void CreateBody( string modelPath )
	{
		if ( _body.IsValid() ) _body.GameObject.Destroy();
		_dresser.Reset();
		_animation.Dispose();
		_animation = new();
		_readiness.Reset();
		(_bodyModelPath, IsReady) = (modelPath, false);

		var go = new GameObject( GameObject, false, "Body" );
		_body = MountedBody.AddTo( go, modelPath );
		go.Enabled = true;
	}

	protected override void OnDestroy() => _animation.Dispose();
}
