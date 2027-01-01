using System;

namespace Source1;

// Props that hang from a ceiling, such as chandeliers and signs.
partial class MapLoader
{
	private sealed partial class EntityBuilder
	{
		/// <summary>Hangs props on the joints that the map has for them. Without those they would fall. Call it once all props exist.</summary>
		private void HangProps()
		{
			if ( !owner.Host.HangsPropsOnJoints ) return;
			foreach ( var entity in bsp.Entities )
			{
				switch ( entity.Get( "classname" ) )
				{
					case "phys_ragdollconstraint":
						AddSwingJoint( entity );
						break;
					case "phys_hinge":
						AddHinge( entity );
						break;
				}
			}
		}

		/// <summary>A joint that turns every way, but only so far.</summary>
		private void AddSwingJoint( MapEntity entity )
		{
			if ( MakeJointPivot( entity, Rotation.From( entity.Angles ) ) is not { } pivot ) return;
			var joint = pivot.AddComponent<BallJoint>();
			SetCommonJointSettings( joint, entity );
			// In degrees around the entity's three axes. x is the one that the prop hangs along.
			joint.SwingLimitEnabled = joint.TwistLimitEnabled = true;
			joint.SwingLimit = new[] { "ymin", "ymax", "zmin", "zmax" }.Max( key => MathF.Abs( entity.Number( key ) ) );
			joint.TwistLimit = new Vector2( entity.Number( "xmin" ), entity.Number( "xmax" ) );
			joint.Friction = 0;
			pivot.Enabled = true;
		}

		private void AddHinge( MapEntity entity )
		{
			// The map gives a second point on the axis. In s&box a hinge turns around its own up direction.
			var axis = entity.Vector( "hingeaxis" ) - entity.Vector( "origin" );
			if ( axis.IsNearZeroLength ) return;
			if ( MakeJointPivot( entity, Rotation.FromToRotation( Vector3.Up, axis.Normal ) ) is not { } pivot ) return;
			var joint = pivot.AddComponent<HingeJoint>();
			SetCommonJointSettings( joint, entity );
			joint.Friction = entity.Number( "hingefriction" );
			pivot.Enabled = true;
		}

		/// <summary>An object for a joint between a prop and the map, or null if the entity joins anything else.</summary>
		private GameObject MakeJointPivot( MapEntity entity, Rotation rotation )
		{
			var first = entity.Get( "attach1" );
			var second = entity.Get( "attach2" );
			if ( string.IsNullOrWhiteSpace( first ) == string.IsNullOrWhiteSpace( second ) ) return null;
			var name = string.IsNullOrWhiteSpace( first ) ? second : first;
			var prop = World.Scene.Directory.FindByName( name ).FirstOrDefault( o => o.Tags.Has( "source1_entity" ) );
			if ( prop?.GetComponent<Prop>( true ) is not { IsStatic: false } && prop?.GetComponent<Rigidbody>( true ) is null ) return null;
			return new GameObject( prop, false, entity.Get( "classname" ) )
			{
				WorldPosition = World.WorldTransform.PointToWorld( entity.Vector( "origin" ) ),
				WorldRotation = World.WorldTransform.RotationToWorld( rotation )
			};
		}

		private static void SetCommonJointSettings( Sandbox.Joint joint, MapEntity entity )
		{
			const int disableCollision = 1;
			joint.EnableCollision = (entity.Integer( "spawnflags" ) & disableCollision) == 0;
			// Source stores this in pounds. 0 never breaks.
			joint.BreakForce = entity.Number( "forcelimit" ) / 2.2f;
		}
	}
}
