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
	private CharacterBuilder.HumanoidParameters humanoidParameters;
	private CharacterBody3D characterBody;
	private Node3D modelRoot;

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
		collisionShape.Translate(Vector3.Up * shape.Height/2);

		AddChild(characterBody);
		characterBody.TopLevel = true;

		modelRoot = new Node3D();

		AddChild(modelRoot);

		var	modelCom = new Node3D();
		modelRoot.AddChild(modelCom);
		modelRoot.TopLevel = true;

		humanoidParameters = new CharacterBuilder.HumanoidParameters(parameters.height, parameters.width, parameters.depth);
		
		modelCom.Translate(Vector3.Up * humanoidParameters.getComHeight());

		characterBuilder = CharacterBuilder.buildHumanoid(modelCom, humanoidParameters);

		ragdollParent = new Node3D();
		AddChild(ragdollParent);
		ragdollParent.TopLevel = true; 
		characterBuilder.createRagdoll(ragdollParent, rbPhysicsLayer, staticPhysicsLayer);

		foreach (var child in GenericUtils.NodeUtilities.FindChildren(modelRoot, (x) => x is MeshInstance3D))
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
				modelRoot.GlobalPosition = characterBody.GlobalPosition;
				if (!lastDesiredMovementDirection.IsZeroApprox())
				{
					modelRoot.LookAt(this.GlobalPosition + lastDesiredMovementDirection, null, true);
				}
				
			}
		});

		movementHsm.enterInitial();

		var onFootState = new AtomicState("On Foot", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				movementHsm.onProcess(delta);
				if (characterBody.Velocity.Length() > 0)
				{
					walkAnimation(delta);
				}
				else
				{
					idleAnimation(delta);
				}
			}
		});
		var inVehicleState = new AtomicState("In Vehicle", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				this.GlobalTransform = lastVehicle.GlobalTransform * vehiclePoseInfo.hipLocalTransform.Translated(Vector3.Down * humanoidParameters.getComHeight());
				modelRoot.GlobalTransform = this.GlobalTransform;
		
				foreach (var dir in new List<Vector3>{Vector3.Left, Vector3.Right })
				{
					var upperLeg = dir.X > 0 ? characterBuilder.upperRightLegId : characterBuilder.upperLeftLegId; 
					var lowerLeg = dir.X > 0 ? characterBuilder.lowerRightLegId : characterBuilder.lowerLeftLegId; 
					var target = dir.X > 0 ? vehiclePoseInfo.rfootLocalPosition : vehiclePoseInfo.lfootLocalPosition;
					characterBuilder.moveToTarget(
						upperLeg, 
						lowerLeg, 
						lastVehicle.GlobalTransform * target,
						getVehicleLegPolePosition(dir));
				}

				foreach (var dir in new List<Vector3>{Vector3.Left, Vector3.Right })
				{
					var upperArm = dir.X > 0 ? characterBuilder.upperRightArmId : characterBuilder.upperLeftArmId; 
					var lowerArm = dir.X > 0 ? characterBuilder.lowerRightArmId : characterBuilder.lowerLeftArmId; 
					var target = dir.X > 0 ? vehiclePoseInfo.rHandLocalPosition : vehiclePoseInfo.lHandLocalPosition;
					characterBuilder.moveToTarget(
						upperArm, 
						lowerArm, 
						lastVehicle.GlobalTransform * target,
						getIdleArmPolePosition(dir));
				}

			},
			onExitAction = () =>
			{
				this.GlobalTransform = outOfVehicleTransform;
				characterBody.GlobalPosition = outOfVehicleTransform.Origin; 
			}
		});

		var ragdollState = new AtomicState("Ragdoll", new StateCallbacks
		{
			onEnterAction = async () =>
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
	private VehiclePoseInformation vehiclePoseInfo;

	public struct VehiclePoseInformation
	{
		public Transform3D hipLocalTransform;
		public Vector3 lfootLocalPosition;
		public Vector3 rfootLocalPosition;
		public Vector3 lHandLocalPosition;
		public Vector3 rHandLocalPosition;
	}
	public void setInVehicle(Node3D vehicle, VehiclePoseInformation vehiclePoseInfo)
	{
		lastVehicle = vehicle;
		this.vehiclePoseInfo = vehiclePoseInfo;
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

	public Vector3 getIdleLegTargetPosition(Vector3 dir)
	{
		return modelRoot.GlobalTransform * (Vector3.Zero + dir * humanoidParameters.hipWidth/2);
	}

	public Vector3 getWalkLegTargetPosition(Vector3 dir, float time, float freq, float maxAmp, float phaseOff)
	{
		return modelRoot.GlobalTransform * 
			(Vector3.Zero + dir * humanoidParameters.hipWidth/2 + Vector3.Up * maxAmp * Mathf.Abs(Mathf.Sin(time * Mathf.Tau * freq + phaseOff)));
	}


	public Vector3 getIdleLegPolePosition(Vector3 dir)
	{
		return modelRoot.GlobalTransform * 
			(Vector3.Zero + dir * humanoidParameters.hipWidth/2 + Vector3.Up * humanoidParameters.lowerLegLength + Vector3.Back);
	}

	public Vector3 getVehicleLegPolePosition(Vector3 dir)
	{
		return modelRoot.GlobalTransform * 
			(Vector3.Zero + dir * humanoidParameters.hipWidth/2 + Vector3.Up * humanoidParameters.getComHeight() + Vector3.Back);
	}

	public Vector3 getIdleArmPolePosition(Vector3 dir)
	{
		return characterBuilder.getNode(characterBuilder.hipId).GlobalTransform * 
			(Vector3.Up * humanoidParameters.torsoLength / 2 + dir * (humanoidParameters.hipWidth*3/2) * 2 + Vector3.Forward);
	}


	public float idleFreq = 0.5f;
	public float currentTime = 0f;
	public void idleAnimation(float delta)
	{
		currentTime += delta;
		var ampl = humanoidParameters.hipLength/4;
		var offset = ampl * (Mathf.Sin(Mathf.Tau * idleFreq * currentTime)-1);
		
		characterBuilder.moveBoneLocal(characterBuilder.hipId, Vector3.Up * offset );
		
		foreach (var dir in new List<Vector3>{Vector3.Left, Vector3.Right })
		{
			var upperLeg = dir.X > 0 ? characterBuilder.upperRightLegId : characterBuilder.upperLeftLegId; 
			var lowerLeg = dir.X > 0 ? characterBuilder.lowerRightLegId : characterBuilder.lowerLeftLegId; 
			characterBuilder.moveToTarget(
				upperLeg, 
				lowerLeg, 
				getIdleLegTargetPosition(dir),
				getIdleLegPolePosition(dir));
		}

	}

	public void walkAnimation(float delta)
	{
		var walkFreq = 0.05f * characterBody.Velocity.Length();
		currentTime += delta;
		var ampl = humanoidParameters.hipLength/4;
		// var offset = ampl * (Mathf.Sin(Mathf.Tau * walkFreq * currentTime)-1);
		
		characterBuilder.moveBoneLocal(characterBuilder.hipId, - Vector3.Up * ampl );
		
		foreach (var dir in new List<Vector3>{Vector3.Left, Vector3.Right })
		{
			var upperLeg = dir.X > 0 ? characterBuilder.upperRightLegId : characterBuilder.upperLeftLegId; 
			var lowerLeg = dir.X > 0 ? characterBuilder.lowerRightLegId : characterBuilder.lowerLeftLegId; 
			var phaseOff = dir.X > 0 ? 0 : Mathf.Pi/2;
			characterBuilder.moveToTarget(
				upperLeg, 
				lowerLeg, 
				getWalkLegTargetPosition(dir, currentTime, walkFreq, humanoidParameters.lowerLegLength/2, phaseOff),
				getIdleLegPolePosition(dir));
		}
	}


}
