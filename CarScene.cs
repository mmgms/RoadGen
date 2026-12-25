using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class CarScene: Node3D
{

	public delegate void CharacterBodyCollided(int id, CharacterBody3D characterBody, Vector3 ownVelocity);
	public event CharacterBodyCollided OnCharacterBodyCollided;
	public delegate void StaticBodyCollided(int id, Node3D staticBody3D, Vector3 position, Vector3 ownVelocity);
	public event StaticBodyCollided OnStaticBodyCollided;

	public RigidBody3D rb;

	private List<RaycastWheel> raycastWheels = []; 
	private List<GpuParticles3D> skidMarksParticles = []; 
	private List<RaycastWheel> frontWheels = []; 

	private class RaycastWheel
	{
		public MeshInstance3D meshInstance;
		public Node3D parentNode;

		public WheelParameters parameters;

		public bool isMotor = false;
		public bool isSteer = false;
		public bool isBraking;


		
	}

	// ZForward

	private PhysicsDirectSpaceState3D spaceState3D;
	private uint staticPhysicsLayer;
	private uint rbPhysicsLayer;


	public class CarParameters
	{
		public float length = 3f; 
		public float width = 1.5f; 
		public float height = 1.0f; 
		public float mass = 50; 
		public float dampingRatio = 0.2f;

		public float acceleration = 600;
		public float deceleration = 200;
		public float maxSpeed = 60;

		public float tireTurnSpeed = 2;
		public float tireMaxTurnDegrees = 35;

		public float frontWheelsLenOffset;
		public float frontWheelsWidthPercOffset;
		public float backWheelsLenOffset;
		public float backWheelsWidthPercOffset;

		public Curve acellCurve;
		public Curve tireTurnCurveDegrees;
		public CarParameters()
		{
			createDefaultAcellCurve();
			createDefaultTireTurnCurve();
		}

		public void createDefaultAcellCurve()
		{
			acellCurve = new Curve();
			acellCurve.AddPoint(new Vector2(0, 0.3f));
			acellCurve.AddPoint(new Vector2(0.3f, 0.9f));
			acellCurve.AddPoint(new Vector2(0.6f, 0.8f));
			acellCurve.AddPoint(new Vector2(1.0f, 0.1f));
		}
		public void createDefaultTireTurnCurve()
		{
			tireTurnCurveDegrees = new Curve();
			tireTurnCurveDegrees.MaxValue = 45;
			tireTurnCurveDegrees.MaxDomain = 30;
			tireTurnCurveDegrees.AddPoint(new Vector2(0, 45.0f));
			tireTurnCurveDegrees.AddPoint(new Vector2(20, 20f));
		}
	}

	public class WheelParameters
	{
		public float dampingRatio = 0.2f;
		public float springStrength = 5000;
		public float maxSpringForce = 500;
		public float restDistance = 0.5f;
		public float wheelRadius = 0.4f;
		public float overExtend = 0.2f;
		public float ztraction = 0.05f;
		public float zbrakeTraction = 0.25f;
		public float slipExitThreshold = 0.2f;
		public float springDamping;
		public Curve gripCurve;

		public WheelParameters createDefaultGripCurveBackWheels()
		{
			gripCurve = new Curve();
			gripCurve.AddPoint(new Vector2(0, 0.85f));
			gripCurve.AddPoint(new Vector2(0.25f, 0.7f));
			gripCurve.AddPoint(new Vector2(1.0f, 0.0f));

			return this;
		}

		public WheelParameters createDefaultGripCurveFrontWheels()
		{
			gripCurve = new Curve();
			gripCurve.AddPoint(new Vector2(0, 1.0f));
			gripCurve.AddPoint(new Vector2(0.3f, 0.35f));
			gripCurve.AddPoint(new Vector2(1.0f, 0.1f));

			return this;
		}
		
	}

	private float getDampingFromDampingRatio(float dampingRatio, float springStrength, float mass)
	{
		return dampingRatio * 2 * Mathf.Sqrt(springStrength * mass);
	}

	public CarParameters carParameters;
	public CarBuilder.CarGenerationParameters carGenerationParameters;

	private float forwardSpeed;
	private float previousforwardSpeed;

	public int id;
	public CarScene(
		int id,
		Node3D parent,
		Node3D bodyScene,
		CollisionShape3D collision,
		CarBuilder.CarGenerationParameters carGenerationParameters,
		Transform3D transform, 
		CarParameters carParameters, 
		WheelParameters frontWheelParameters, 
		WheelParameters backWheelParameters, 
		uint staticPhysicsLayer, uint rbPhysicsLayer, uint interactableLayer)
	{
		this.id = id;
		this.GlobalTransform = transform;
		this.staticPhysicsLayer = staticPhysicsLayer;
		this.rbPhysicsLayer = rbPhysicsLayer;
		spaceState3D = parent.GetWorld3D().DirectSpaceState;
		parent.AddChild(this);

		this.carParameters = carParameters;
		this.carGenerationParameters = carGenerationParameters;

		var body = bodyScene.Duplicate();
		AddChild(body);

		rb = new RigidBody3D();
		rb.ContactMonitor = true;
		rb.MaxContactsReported = 2;
		rb.BodyEntered += (body) =>
		{
			if (body is CharacterBody3D)
			{
				OnCharacterBodyCollided?.Invoke(id, (body as CharacterBody3D), this.GlobalBasis.Z * previousforwardSpeed);	
			}
			if (body is StaticBody3D || body is RigidBody3D)
			{
				OnStaticBodyCollided?.Invoke(id, body as Node3D, rb.GlobalPosition,  this.GlobalBasis.Z * previousforwardSpeed);	

			}
		};
		rb.CollisionLayer = rbPhysicsLayer;
		rb.CollisionMask = rbPhysicsLayer | staticPhysicsLayer;
		rb.Mass = carParameters.mass;

		var collShape = collision.Duplicate();
		rb.AddChild(collShape);
		AddChild(rb);
		rb.TopLevel = true;
		rb.LinearDampMode = RigidBody3D.DampMode.Replace;

		var wheelOffsetHeight = 0;

		var wheelHeight = 0.15f;

		foreach (var lr in new List<Vector3> { Vector3.Left, Vector3.Right })
		{
			foreach (var bf in new List<Vector3> { Vector3.Back, Vector3.Forward })
			{
				var isFront = bf.Z > 0;

				var wheelOffsetWidthPerc = isFront ? carParameters.frontWheelsWidthPercOffset : carParameters.backWheelsWidthPercOffset;

				var wheelOffsetWidth = carParameters.width * wheelOffsetWidthPerc / 2;
				var wheelOffsetLen = isFront ? carParameters.frontWheelsLenOffset : carParameters.backWheelsLenOffset;

				var wheelRaycastOrigin = new Vector3(lr.X * wheelOffsetWidth, wheelOffsetHeight, bf.Z * wheelOffsetLen);
				var raycastNode = new Node3D();
				raycastNode.Position = wheelRaycastOrigin;
				raycastNode.Basis = Basis.Identity;
				AddChild(raycastNode);


				var wheel = new RaycastWheel
				{
					parentNode = raycastNode,
					parameters = isFront ? frontWheelParameters : backWheelParameters,
					isMotor = !isFront,
					isSteer = isFront
				};

				wheel.parameters.springDamping = getDampingFromDampingRatio(wheel.parameters.dampingRatio, wheel.parameters.springStrength, carParameters.mass);

				var wheelMesh = addWheelMesh(wheel.parentNode, wheel.parameters.wheelRadius, wheelHeight, wheel.parameters.restDistance);
				wheel.meshInstance = wheelMesh;

				raycastWheels.Add(wheel);
				if (bf.Z > 0)
				{
					frontWheels.Add(wheel);
				}

				var particles = createSkidMarkParticles(wheel.parameters.wheelRadius);
				AddChild(particles);
				skidMarksParticles.Add(particles);

			}
		}

		var interactableArea = new Area3D();
		interactableArea.CollisionLayer = interactableLayer; 
		interactableArea.CollisionMask = 0b0;

		var shape = new SphereShape3D{Radius = carParameters.width};
		var collisionShape = new CollisionShape3D();
		collisionShape.Shape = shape;

		interactableArea.AddChild(collisionShape);
		this.AddChild(interactableArea);
	}

	private static MeshInstance3D addWheelMesh(Node3D parent, float wheelRadius, float wheelHeight, float restDistance)
	{
		var wheelMesh = new CylinderMesh();
		wheelMesh.TopRadius = wheelRadius;
		wheelMesh.BottomRadius = wheelRadius;
		wheelMesh.Height = wheelHeight;

		var wheelMeshInstance = new MeshInstance3D();
		wheelMeshInstance.Mesh = wheelMesh;
		wheelMeshInstance.Basis = Basis.Identity.Rotated(Vector3.Forward, Mathf.DegToRad(90));
		wheelMeshInstance.Position = Vector3.Down * restDistance;

		parent.AddChild(wheelMeshInstance);
		return wheelMeshInstance;
	}
	private static GpuParticles3D createSkidMarkParticles(float size)
	{
		var skidMarkGradient = new GradientTexture1D();

		var gradient = new Gradient();
		gradient.SetColor(0, new Color(0, 0, 0, 0.5f));
		skidMarkGradient.Gradient = gradient;

		var skidMarkProcessMat = new ParticleProcessMaterial
		{
			Gravity = Vector3.Zero,
			ColorRamp = skidMarkGradient
		};
		var skidMarkMesh = new QuadMesh
		{
			Orientation = PlaneMesh.OrientationEnum.Y,
			Material = new StandardMaterial3D
			{
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				VertexColorUseAsAlbedo = true
			},
			Size = new Vector2(size, 1)
		};

		var skidMarkParticles = new GpuParticles3D
		{
			Amount = 150,
			Lifetime = 1.5f,
			FixedFps = 60,
			ProcessMaterial = skidMarkProcessMat,
			DrawPass1 = skidMarkMesh
		};
		skidMarkParticles.Emitting = false;

		return skidMarkParticles;
	}

	private Vector3 getRbPointVelocity(RigidBody3D rb, Vector3 point)
	{
		return rb.LinearVelocity + rb.AngularVelocity.Cross(point - rb.ToGlobal(rb.CenterOfMass));
	}


	private float motorInput = 0;
	private float targetMotorInput = 0;
	private bool handBrake = false;
	private bool isSlipping = true;

	public void setHandBrake(bool val)
	{
		handBrake = val;
		if (handBrake)
		{
			isSlipping = true;
		}
	}

	public bool getIsSlipping()
	{
		return isSlipping;
	}

	public void setMotorInput(float val)
	{
		targetMotorInput = val;
	}

	private PhysicsUtils.Queries.RaycastCollisionResult3D getWheelRaycastRes(RaycastWheel raycastWheel)
	{
		var raycastNode = raycastWheel.parentNode;
		var raycastTargetLen = raycastWheel.parameters.restDistance + raycastWheel.parameters.wheelRadius + raycastWheel.parameters.overExtend;

		var globalTransform = raycastNode.GlobalTransform;
		var from = globalTransform.Origin;
		var to = from - globalTransform.Basis.Y * raycastTargetLen;

		return PhysicsUtils.Queries.CheckStaticRaycastCollision3D(spaceState3D, staticPhysicsLayer, from, to);
	}

	private float centerOfMassOffset = 0.8f;

	private float turnInput = 0;

	public void setTurnInput(float val)
	{
		turnInput = val;
	}

	public void setBrake(bool val)
	{
		foreach (var wheel in raycastWheels)
		{
			wheel.isBraking = val;
		}
	}

	public Transform3D getDismountTransform()
	{
		return GlobalTransform.TranslatedLocal(Vector3.Left * carParameters.width /2 * 1.5f);
	}

	public Transform3D getDriverLocalHipTransform()
	{
		var frontSideLen = carGenerationParameters.length * carGenerationParameters.frontLPerc;
		var middleSideLen = carGenerationParameters.length * carGenerationParameters.middleLPerc;
		var backSideLen = carGenerationParameters.length * carGenerationParameters.backLPerc;

		var frontSideHeight = carGenerationParameters.height * carGenerationParameters.frontHPerc;
		var middleSideHeight = carGenerationParameters.height * carGenerationParameters.middleHPerc;
		var roofHeight = carGenerationParameters.height * carGenerationParameters.roofHPerc;
		var backSideHeight = carGenerationParameters.height * carGenerationParameters.backHPerc;

		var middleSideWidth = carGenerationParameters.width;

		return Transform3D.Identity.TranslatedLocal(new Vector3(middleSideWidth/4, 0, middleSideLen/8));
	}
	public Vector3 getDriverFootPos(float side)
	{
		var middleSideHeight = carGenerationParameters.height * carGenerationParameters.middleHPerc;
		var middleSideLen = carGenerationParameters.length * carGenerationParameters.middleLPerc;
		var middleSideWidth = carGenerationParameters.width;
		return new Vector3(middleSideWidth/4 + side * middleSideWidth/5, - middleSideHeight/2, middleSideLen/4 + middleSideLen/2);
	}

	public Vector3 getDriverLocalWheelPos(float side)
	{
		var middleSideHeight = carGenerationParameters.height * carGenerationParameters.middleHPerc;
		var middleSideLen = carGenerationParameters.length * carGenerationParameters.middleLPerc;
		var middleSideWidth = carGenerationParameters.width;
		return new Vector3(middleSideWidth/4 + side * middleSideWidth/5, middleSideHeight/2, middleSideLen/2);
	}
	public Vector3 getDriverLocalLFootPos()
	{
		return getDriverFootPos(-1);
	}
	public Vector3 getDriverLocalRFootPos()
	{
		return getDriverFootPos(1);
	}

	public Vector3 getDriverLocalLHandPos()
	{
		return getDriverLocalWheelPos(-1);
	}
	public Vector3 getDriverLocalRHandPos()
	{
		return getDriverLocalWheelPos(1);
	}

	private void steeringRotation(float delta)
	{

		if (carParameters.tireTurnCurveDegrees != null)
		{
			carParameters.tireMaxTurnDegrees = carParameters.tireTurnCurveDegrees.SampleBaked(forwardSpeed);
		}
		var maxAng = Mathf.DegToRad(carParameters.tireMaxTurnDegrees);
		var minAng = - Mathf.DegToRad(carParameters.tireMaxTurnDegrees);

		if (isSlipping)
		{
			carParameters.tireMaxTurnDegrees = carParameters.tireTurnCurveDegrees.SampleBaked(0);
		}
		foreach (var wheel in raycastWheels.Where((x) => x.isSteer))
		{

			if (Math.Abs(turnInput) > 0)
			{
				wheel.parentNode.Rotation = wheel.parentNode.Rotation with { 
					Y = Mathf.Clamp(wheel.parentNode.Rotation.Y + turnInput * carParameters.tireTurnSpeed * delta, minAng, maxAng)}; 
			}
			else
			{
				wheel.parentNode.Rotation = wheel.parentNode.Rotation with { 
					Y = Mathf.MoveToward(wheel.parentNode.Rotation.Y, 0, carParameters.tireTurnSpeed * delta)}; 				
			}
		}

	}

	public float getFrontWheelsSteeringAngle()
	{
		return frontWheels[0].parentNode.Rotation.Y;
	}

	public float getSpeed()
	{
		return forwardSpeed;
	}

	public float getCurrentMotorInput()
	{
		return motorInput;
	}

	private float motorInputAcelleration = 2.0f;
	public void process(float delta)
	{
		previousforwardSpeed = forwardSpeed;
		forwardSpeed = GlobalBasis.Z.Dot(rb.LinearVelocity);
		motorInput = Mathf.MoveToward(motorInput, targetMotorInput, delta * motorInputAcelleration);
		steeringRotation(delta);
		DebugDraw2D.SetText("speed", rb.LinearVelocity.Length().ToString());

		var grounded = false;
		var i = 0;
		foreach (var wheel in raycastWheels)
		{
			var res = getWheelRaycastRes(wheel);
			if (res == null)
			{
				continue;
			}
			grounded = true;

			var contact = res.Position;

			applywheelForces(wheel, contact, res.Normal, delta, skidMarksParticles[i]);
			// doSingleWheelSuspension(contact, res.Normal, wheel, delta);
			// doSingleWheelAcceleration(wheel, delta);
			// doSingleWheelTraction(wheel, contact, skidMarksParticles[i]);
			i += 1;

		}
		this.GlobalTransform = rb.GlobalTransform;		

		if (grounded)
		{
			rb.CenterOfMass = Vector3.Zero;
		}
		else
		{
			rb.CenterOfMassMode = RigidBody3D.CenterOfMassModeEnum.Custom;
			rb.CenterOfMass = Vector3.Down * centerOfMassOffset;
		}
	}

	private void applywheelForces(RaycastWheel raycastWheel, Vector3 contact, Vector3 normal, float delta, GpuParticles3D particles)
	{
		var raycastNode = raycastWheel.parentNode;
		var meshInstance = raycastWheel.meshInstance;
		var globalTransform = raycastNode.GlobalTransform;
		var forwardDir = raycastNode.GlobalBasis.Z;

		// suspension
		var currSpringLen = Mathf.Max(0, globalTransform.Origin.DistanceTo(contact) - raycastWheel.parameters.wheelRadius);
		var offset = raycastWheel.parameters.restDistance - currSpringLen;

		meshInstance.Position = meshInstance.Position with {Y  = Mathf.MoveToward(meshInstance.Position.Y, -currSpringLen, 5 * delta)};		

		var springForce = raycastWheel.parameters.springStrength * offset;

		var centerOfWheel = raycastWheel.meshInstance.GlobalPosition;
		var worldVel = getRbPointVelocity(rb, centerOfWheel);
		var relVel = globalTransform.Basis.Y.Dot(worldVel);

		var springDampForce = relVel * raycastWheel.parameters.springDamping;

		var suspensionForce = Mathf.Clamp(springForce - springDampForce, -raycastWheel.parameters.maxSpringForce, raycastWheel.parameters.maxSpringForce) ; 

		var yForce = suspensionForce * normal;

		//acell
		var speed = forwardDir.Dot(rb.LinearVelocity);
		raycastWheel.meshInstance.RotateX(-speed * delta / raycastWheel.parameters.wheelRadius);

		var speedRatio = speed/carParameters.maxSpeed;

		var acellK = carParameters.acellCurve.SampleBaked(speedRatio);

		var accellForce = forwardDir * carParameters.acceleration * motorInput * acellK;
		var forcePos = centerOfWheel - rb.GlobalPosition;

		var isMotorOn = Mathf.Abs(motorInput) > 0;

		if (isMotorOn)
		{
			if (raycastWheel.isMotor)
			{
				
				rb.ApplyForce(accellForce, forcePos);
				// DebugDraw3D.DrawLine(centerOfWheel, centerOfWheel + accellForce/rb.Mass, Colors.RebeccaPurple);
			}
		}

		//steer
		var steerSideDir = raycastNode.GlobalBasis.X;
		
		var tireVel = getRbPointVelocity(rb, centerOfWheel);
		var steeringXvel = steerSideDir.Dot(tireVel);

		var tireVelLen = tireVel.Length();
		var gripFactor = tireVelLen > 0 ? Mathf.Abs(steeringXvel/tireVelLen) : 0;
		if (Mathf.Abs(speed) < 0.2)
		{
			gripFactor = 0;
		}
		var xTraction = raycastWheel.parameters.gripCurve.SampleBaked(gripFactor);

		particles.GlobalPosition = contact + Vector3.Up * 0.01f;
		particles.LookAt(particles.GlobalPosition - rb.GlobalBasis.Z);

		if (!handBrake && gripFactor < raycastWheel.parameters.slipExitThreshold)
		{
			isSlipping = false;
			particles.Emitting = false;
		}

		if (handBrake)
		{
			xTraction = 0.01f;
			if (!particles.Emitting)
			{
				particles.Emitting = true;
			}
		}
		else if (isSlipping)
		{
			xTraction = 0.1f;
		}

		var gravity = 9.8f;
		var xForce = - steerSideDir * steeringXvel * xTraction * rb.Mass * gravity/ raycastWheels.Count;

		//friction
		var fspeed = - raycastNode.GlobalBasis.Z.Dot(tireVel);
		var zfriction = raycastWheel.parameters.ztraction;

		if (Mathf.Abs(fspeed) < 0.1f)
		{
			zfriction = 2.0f;
		}

		if (raycastWheel.isBraking)
		{
			zfriction = raycastWheel.parameters.zbrakeTraction;
		}

		var zForce = rb.GlobalBasis.Z * fspeed * zfriction * rb.Mass * gravity/ raycastWheels.Count;

		if (Mathf.Abs(fspeed) < 0.1f)
		{
			DebugDraw2D.SetText("counter slip on slopes", true.ToString());
			var susp = raycastNode.GlobalBasis.Y * suspensionForce;
			zForce.Z -= susp.Z * GlobalBasis.Y.Dot(Vector3.Up);
			xForce.X -= susp.X * GlobalBasis.Y.Dot(Vector3.Up);
			// DebugDraw3D.DrawLine(rb.GlobalPosition, rb.GlobalPosition + susp, Colors.Bisque);
		}

		rb.ApplyForce(yForce, forcePos);
		rb.ApplyForce(xForce, forcePos);
		rb.ApplyForce(zForce, forcePos);

		// DebugDraw3D.DrawLine(centerOfWheel, centerOfWheel +  xForce/rb.Mass, Colors.Red);
		// DebugDraw3D.DrawLine(centerOfWheel, centerOfWheel +  yForce/rb.Mass, Colors.Green);
		// DebugDraw3D.DrawLine(centerOfWheel, centerOfWheel +  zForce/rb.Mass, Colors.Blue);


	}
	
}