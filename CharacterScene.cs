using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HSM;

public partial class CharacterScene: Node3D
{
	public class CharacterParameters
	{
		public float height = 2.1f;
		public float width = 3f;
		public float depth = 0.3f;
		public float speed = 5;
		public float acelleration = 10;

	}

	private CharacterParameters characterParameters;
	private CharacterBuilder.HumanoidParameters characterHumanoidParameters;
	private CharacterBody3D characterBody;
	private Node3D characterMeshParent;

	private CharacterBuilder characterBuilder;

	private CompoundState movementHsm;
	private CompoundState modeHsm;

	private Vector3 gravity;

	private Event vehicleMount = new Event("VehicleMount");
	private Event vehicleDisMount = new Event("VehicleDisMount");
	private Event rbImpact = new Event("rbImpact");
	private Event ragdollRecovery = new Event("ragdollRecovery");

	private Node3D ragdollParent;
	private float minCollidingRbVelocityToRagdoll = 5;

	public CharacterScene(Node3D parent, Transform3D transform, Color characterColor, CharacterParameters parameters, uint staticPhysicsLayer, uint rbPhysicsLayer, uint characterPhysicsLayer)
	{
		this.Transform = transform;
		parent.AddChild(this);

		this.characterParameters = parameters;

		characterBody = new CharacterBody3D();
		characterBody.CollisionLayer = characterPhysicsLayer;
		characterBody.CollisionMask = staticPhysicsLayer | rbPhysicsLayer;

		gravity = Vector3.Down * 9.81f;

		var collisionShape = new CollisionShape3D();
		var shape = new CapsuleShape3D{Height = parameters.height, Radius = parameters.depth};

		collisionShape.Shape = shape;

		characterBody.AddChild(collisionShape);

		AddChild(characterBody);
		characterBody.TopLevel = true;

		characterMeshParent = new Node3D();

		AddChild(characterMeshParent);

		characterHumanoidParameters = new CharacterBuilder.HumanoidParameters(parameters.height, parameters.width, parameters.depth);
		characterBuilder = CharacterBuilder.buildHumanoid(characterMeshParent, characterHumanoidParameters);

		ragdollParent = new Node3D();
		AddChild(ragdollParent);
		characterBuilder.createRagdoll(ragdollParent, rbPhysicsLayer, staticPhysicsLayer);

		foreach (var child in GenericUtils.NodeUtilities.FindChildren(characterMeshParent, (x) => x is MeshInstance3D))
		{
			(child as MeshInstance3D).MaterialOverride = new StandardMaterial3D{AlbedoColor = characterColor};
		}

		var groundedState = new AtomicState("Grounded", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				PhysicsUtils.CharacterBody.applyVelocity(characterBody, delta, lastDesiredMovementDirection * parameters.speed, gravity, parameters.acelleration);
				
			}
		});

		movementHsm = new CompoundState("Movement", [groundedState], new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				this.GlobalPosition = characterBody.GlobalPosition;
				if (!lastDesiredMovementDirection.IsZeroApprox())
				{
					LookAt(this.GlobalPosition + lastDesiredMovementDirection, null, true);
				}
				
			}
		});

		movementHsm.enterInitial();

		var onFootState = new AtomicState("On Foot", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				movementHsm.onProcess(delta);
			}
		});
		var inVehicleState = new AtomicState("In Vehicle", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				this.GlobalTransform = lastVehicle.GlobalTransform * vehicleLocalTransform;
			},
			onExitAction = () =>
			{
				this.GlobalTransform = outOfVehicleTransform;
				characterBody.GlobalPosition = outOfVehicleTransform.Origin; 
			}
		});

		var ragdollState = new AtomicState("Ragdoll", new StateCallbacks
		{
			onEnterAction = () =>
			{
				characterBuilder.setRagdollToMeshes();
				characterBuilder.activateRagdoll();
				characterBuilder.getInfo(characterBuilder.hipId).rb.ApplyCentralImpulse(lastImpactVelocity);
			},
			onProcessAction = (delta) =>
			{
				characterBuilder.setMeshesToRagdoll();
				GlobalPosition = characterBuilder.getNode(characterBuilder.hipId).GlobalPosition;	
			},
			onExitAction = () =>
			{
				characterBuilder.deactivateRagdoll();
			}
		});

		modeHsm = new CompoundState("Mode", [onFootState, inVehicleState, ragdollState])
			.addTransition(onFootState.getId(), inVehicleState.getId(), vehicleMount)
			.addTransition(inVehicleState.getId(), onFootState.getId(), vehicleDisMount)

			.addTransition(onFootState.getId(), ragdollState.getId(), rbImpact)
			.addTransition(ragdollState.getId(), onFootState.getId(), ragdollRecovery);
	}

	private Vector3 lastImpactVelocity;
	public void setRbImpact(Vector3 velocity)
	{
		if (!(velocity.Length() > minCollidingRbVelocityToRagdoll))
		{
			return;
		}
		lastImpactVelocity = velocity;
		modeHsm.handleEvent(rbImpact);
	}

	private Vector3 lastDesiredMovementDirection;
	public void setDesiredMovementDirection(Vector3 val)
	{
		lastDesiredMovementDirection = val;
	}

	private Node3D lastVehicle;
	private Transform3D vehicleLocalTransform;

	public void setInVehicle(Node3D vehicle, Transform3D localTransform)
	{
		lastVehicle = vehicle;
		vehicleLocalTransform = localTransform;
		modeHsm.handleEvent(vehicleMount);
	}

	private Transform3D outOfVehicleTransform;
	public void setOutOfVehicle(Transform3D transform)
	{
		outOfVehicleTransform = transform;
		modeHsm.handleEvent(vehicleDisMount);
	}

	public void process(float delta)
	{
		modeHsm.onProcess(delta);
	}
}
