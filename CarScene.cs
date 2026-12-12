using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class CarScene: Node3D
{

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

		public float suspensionForce;

		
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

		public Curve acellCurve;
		public CarParameters()
		{
			createDefaultCurve();
		}

		public void createDefaultCurve()
		{
			acellCurve = new Curve();
			acellCurve.AddPoint(new Vector2(0, 0.3f));
			acellCurve.AddPoint(new Vector2(0.3f, 0.9f));
			acellCurve.AddPoint(new Vector2(0.6f, 0.8f));
			acellCurve.AddPoint(new Vector2(1.0f, 0.1f));
		}
	}

	public class WheelParameters
	{
		public float dampingRatio = 0.2f;
		public float springStrength = 5000;
		public float restDistance = 0.5f;
		public float wheelRadius = 0.4f;
		public float overExtend = 0.2f;
		public float ztraction = 0.05f;
		public float zbrakeTraction = 0.25f;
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

	private CarParameters carParameters;
	public CarScene(Node3D parent, 
		Transform3D transform, 
		CarParameters carParameters, 
		WheelParameters frontWheelParameters, 
		WheelParameters backWheelParameters, 
		uint staticPhysicsLayer, uint rbPhysicsLayer)
	{
		this.GlobalTransform = transform;
		this.staticPhysicsLayer = staticPhysicsLayer;
		this.rbPhysicsLayer = rbPhysicsLayer;
		spaceState3D = parent.GetWorld3D().DirectSpaceState;
		parent.AddChild(this);

		this.carParameters = carParameters;

		var body = new MeshInstance3D();
		body.Mesh = new BoxMesh { Size = new Vector3(carParameters.width, carParameters.height, carParameters.length) };
		AddChild(body);

		rb = new RigidBody3D();
		rb.CollisionLayer = rbPhysicsLayer;
		rb.CollisionMask = rbPhysicsLayer | staticPhysicsLayer;
		rb.Mass = carParameters.mass;

		var collShape = new CollisionShape3D();
		collShape.Shape = new BoxShape3D { Size = new Vector3(carParameters.width, carParameters.height, carParameters.length) };
		rb.AddChild(collShape);
		AddChild(rb);
		rb.TopLevel = true;
		rb.LinearDampMode = RigidBody3D.DampMode.Replace;

		var wheelOffsetWidthPerc = 0.9f;
		var wheelOffsetLen = carParameters.length / 2;
		var wheelOffsetWidth = carParameters.width * wheelOffsetWidthPerc / 2;
		var wheelOffsetHeight = 0;

		var wheelHeight = 0.15f;

		foreach (var lr in new List<Vector3> { Vector3.Left, Vector3.Right })
		{

			foreach (var bf in new List<Vector3> { Vector3.Back, Vector3.Forward })
			{
				var wheelRaycastOrigin = new Vector3(lr.X * wheelOffsetWidth, wheelOffsetHeight, bf.Z * wheelOffsetLen);
				var raycastNode = new Node3D();
				raycastNode.Position = wheelRaycastOrigin;
				raycastNode.Basis = Basis.Identity;
				AddChild(raycastNode);

				var isFront = bf.Z > 0;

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
		return rb.LinearVelocity + rb.AngularVelocity.Cross(point - rb.GlobalPosition);
	}

	private void doSingleWheelSuspension(Vector3 contact, Vector3 normal, RaycastWheel raycastWheel, float delta)
	{
		var raycastNode = raycastWheel.parentNode;
		var meshInstance = raycastWheel.meshInstance;
		var globalTransform = raycastNode.GlobalTransform;

		var currSpringLen = Mathf.Max(0, globalTransform.Origin.DistanceTo(contact) - raycastWheel.parameters.wheelRadius);
		var offset = raycastWheel.parameters.restDistance - currSpringLen;

		// meshInstance.Position = meshInstance.Position with {Y =  -currSpringLen};		
		meshInstance.Position = meshInstance.Position with {Y  = Mathf.MoveToward(meshInstance.Position.Y, -currSpringLen, 5 * delta)};		

		var springForce = raycastWheel.parameters.springStrength * offset;

		var centerOfWheel = raycastWheel.meshInstance.GlobalPosition;
		var worldVel = getRbPointVelocity(rb, centerOfWheel);
		var relVel = globalTransform.Basis.Y.Dot(worldVel);

		var springDampForce = relVel * raycastWheel.parameters.springDamping;

		var suspensionForce = springForce - springDampForce; 

		raycastWheel.suspensionForce = suspensionForce;

		var forceVector = suspensionForce * normal;

		contact = raycastWheel.meshInstance.GlobalPosition;
		var forcePosOffset = contact - rb.GlobalPosition;
		rb.ApplyForce(forceVector, forcePosOffset);
		DebugDraw3D.DrawLine(contact, contact + forceVector/rb.Mass, Colors.Red);
	}

	private float motorInput = 0;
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

	public void setMotorInput(float val)
	{
		motorInput = val;
	}
	private void doSingleWheelAcceleration(RaycastWheel raycastWheel, float delta)
	{
		var contact = raycastWheel.meshInstance.GlobalPosition;
		var raycastNode = raycastWheel.parentNode;
		var forwardDir = raycastNode.GlobalBasis.Z;
		var speed = forwardDir.Dot(rb.LinearVelocity);
		raycastWheel.meshInstance.RotateX((-speed * delta) / raycastWheel.parameters.wheelRadius);

		var speedRatio = speed/carParameters.maxSpeed;
		DebugDraw2D.SetText("speedration", speedRatio.ToString());

		var acellK = carParameters.acellCurve.SampleBaked(speedRatio);

		var forceVector = forwardDir * carParameters.acceleration * motorInput * acellK;
		var forcePos = contact - rb.GlobalPosition;

		var isMotorOn = Mathf.Abs(motorInput) > 0;

		if (isMotorOn)
		{
			if (raycastWheel.isMotor)
			{
				
				rb.ApplyForce(forceVector, forcePos);
				DebugDraw3D.DrawLine(contact, contact + forceVector/rb.Mass, Colors.Blue);
			}
		}

	}
	private void doSingleWheelTraction(RaycastWheel raycastWheel, Vector3 contactPosint, GpuParticles3D particles)
	{
		var steerSideDir = raycastWheel.parentNode.GlobalBasis.X;
		DebugDraw3D.DrawLine(raycastWheel.parentNode.GlobalPosition, raycastWheel.parentNode.GlobalPosition +  raycastWheel.parentNode.GlobalBasis.X, Colors.DarkRed);
		
		var tireVel = getRbPointVelocity(rb, raycastWheel.meshInstance.GlobalPosition);
		var steeringXvel = steerSideDir.Dot(tireVel);

		var tireVelLen = tireVel.Length();
		var gripFactor = tireVelLen > 0 ? Mathf.Abs(steeringXvel/tireVelLen) : 0;
		var xTraction = raycastWheel.parameters.gripCurve.SampleBaked(gripFactor);

		particles.GlobalPosition = contactPosint + Vector3.Up * 0.01f;
		particles.LookAt(particles.GlobalPosition - rb.GlobalBasis.Z);

		if (!handBrake && gripFactor < 0.2f)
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

		var fspeed = -raycastWheel.parentNode.GlobalBasis.Z.Dot(tireVel);
		var zfriction = raycastWheel.parameters.ztraction;

		if (Mathf.Abs(fspeed) < 0.01f)
		{
			zfriction = 2.0f;
		}

		if (raycastWheel.isBraking)
		{
			zfriction = raycastWheel.parameters.zbrakeTraction;
		}

		var zforce = rb.GlobalBasis.Z * fspeed * zfriction * rb.Mass * gravity/ raycastWheels.Count;

		if (Mathf.Abs(fspeed) < 0.1f)
		{
			var susp = raycastWheel.parentNode.GlobalBasis.Y * raycastWheel.suspensionForce;
			zforce.Z -= susp.Z * rb.GlobalBasis.Y.Dot(Vector3.Up);
			xForce.X -= susp.X * rb.GlobalBasis.Y.Dot(Vector3.Up);

		}


		var forcePos = raycastWheel.meshInstance.GlobalPosition - rb.GlobalPosition;
		rb.ApplyForce(xForce, forcePos);
		rb.ApplyForce(zforce, forcePos);
		// if (!xForce.IsZeroApprox() && !zforce.IsZeroApprox())
		// {			
		// 	DebugDraw3D.DrawLine(raycastWheel.parentNode.GlobalPosition, raycastWheel.parentNode.GlobalPosition +  xForce/rb.Mass, Colors.YellowGreen);
		// 	DebugDraw3D.DrawLine(raycastWheel.parentNode.GlobalPosition, raycastWheel.parentNode.GlobalPosition +  zforce/rb.Mass, Colors.PowderBlue);
		// }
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

	private void steeringRotation(float delta)
	{
		var steerInput = turnInput * carParameters.tireTurnSpeed * delta;

		var maxAng = Mathf.DegToRad(carParameters.tireMaxTurnDegrees);
		var minAng = - Mathf.DegToRad(carParameters.tireMaxTurnDegrees);
		foreach (var wheel in raycastWheels.Where((x) => x.isSteer))
		{
			if (Math.Abs(steerInput) > 0)
			{
				wheel.parentNode.Rotation = wheel.parentNode.Rotation with { 
					Y = Mathf.Clamp(wheel.parentNode.Rotation.Y + steerInput, minAng, maxAng)}; 
			}
			else
			{
				wheel.parentNode.Rotation = wheel.parentNode.Rotation with { 
					Y = Mathf.MoveToward(wheel.parentNode.Rotation.Y, 0, carParameters.tireTurnSpeed * delta)}; 				
			}
		}

	}

	public void process(float delta)
	{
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
			doSingleWheelSuspension(contact, res.Normal, wheel, delta);
			doSingleWheelAcceleration(wheel, delta);
			doSingleWheelTraction(wheel, contact, skidMarksParticles[i]);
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
}