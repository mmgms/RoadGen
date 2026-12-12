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
		public float springStrength = 100;
		public float springDamping = 2;
		public float restDistance = 0.5f;
		public float wheelRadius = 0.4f;
		public float overExtend = 0.2f;


		public bool isMotor = false;
		public bool isSteer = false;

		public float ztraction = 0.05f;
		public float zbrakeTraction = 0.25f;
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
		public float wheelRadius = 0.4f; 
		public float mass = 50; 
		public float springStrength = 5000; 
		public float dampingRatio = 0.2f;

		public float restDistance = 0.5f;

		public CarParameters()
		{
		}
	}

	private Curve acellCurve;

	public CarScene(Node3D parent, Transform3D transform, CarParameters carParameters, uint staticPhysicsLayer, uint rbPhysicsLayer)
	{
		this.GlobalTransform = transform;
		this.staticPhysicsLayer = staticPhysicsLayer;
		this.rbPhysicsLayer = rbPhysicsLayer;
		spaceState3D = parent.GetWorld3D().DirectSpaceState;
		parent.AddChild(this);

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

				var overExtend = 0.2f;

				var wheel = new RaycastWheel
				{
					parentNode = raycastNode,

					springDamping = carParameters.dampingRatio * 2 * Mathf.Sqrt(carParameters.springStrength * carParameters.mass),
					springStrength = carParameters.springStrength,
					restDistance = carParameters.restDistance,
					wheelRadius = carParameters.wheelRadius,
					overExtend = overExtend,
					isMotor = bf.Z < 0,
					isSteer = bf.Z > 0
				};

				var wheelMesh = addWheelMesh(wheel.parentNode, wheel.wheelRadius, wheelHeight, wheel.restDistance);
				wheel.meshInstance = wheelMesh;

				raycastWheels.Add(wheel);
				if (bf.Z > 0)
				{
					frontWheels.Add(wheel);
				}

				var particles = createSkidMarkParticles(wheel.wheelRadius);
				AddChild(particles);
				skidMarksParticles.Add(particles);

			}
		}

		acellCurve = new Curve();
		acellCurve.AddPoint(new Vector2(0, 0.3f));
		acellCurve.AddPoint(new Vector2(0.3f, 0.9f));
		acellCurve.AddPoint(new Vector2(0.6f, 0.8f));
		acellCurve.AddPoint(new Vector2(1.0f, 0.1f));

		gripCurve = new Curve();
		gripCurve.AddPoint(new Vector2(0, 1.0f));
		gripCurve.AddPoint(new Vector2(0.3f, 0.35f));
		gripCurve.AddPoint(new Vector2(1.0f, 0.1f));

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
		var raycastTargetLen = raycastWheel.restDistance + raycastWheel.wheelRadius + raycastWheel.overExtend;
		var meshInstance = raycastWheel.meshInstance;
		var globalTransform = raycastNode.GlobalTransform;

		var currSpringLen = Mathf.Max(0, globalTransform.Origin.DistanceTo(contact) - raycastWheel.wheelRadius);
		var offset = raycastWheel.restDistance - currSpringLen;

		// meshInstance.Position = meshInstance.Position with {Y =  -currSpringLen};		
		meshInstance.Position = meshInstance.Position with {Y  = Mathf.MoveToward(meshInstance.Position.Y, -currSpringLen, 5 * delta)};		

		var springForce = raycastWheel.springStrength * offset;

		var worldVel = getRbPointVelocity(rb, contact);
		var relVel = globalTransform.Basis.Y.Dot(worldVel);
		var springDampForce = relVel * raycastWheel.springDamping;


		var forceVector = (springForce - springDampForce) * normal;

		contact = raycastWheel.meshInstance.GlobalPosition;
		var forcePosOffset = contact - rb.GlobalPosition;
		rb.ApplyForce(forceVector, forcePosOffset);
		DebugDraw3D.DrawLine(contact, contact + forceVector/rb.Mass, Colors.Red);
	}

	private float acceleration = 600;
	private float deceleration = 200;
	private float maxSpeed = 60;

	private float tireTurnSpeed = 2;
	private float tireMaxTurnDegrees = 35;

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
		var vel = forwardDir.Dot(rb.LinearVelocity);
		raycastWheel.meshInstance.RotateX((-vel * delta) / raycastWheel.wheelRadius);

		var speedRatio = vel/maxSpeed;
		DebugDraw2D.SetText("speedration", speedRatio.ToString());

		var acellK = acellCurve.SampleBaked(speedRatio);

		var forceVector = forwardDir * acceleration * motorInput * acellK;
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

	private Curve gripCurve;

	private void doSingleWheelTraction(RaycastWheel raycastWheel, Vector3 contactPosint, GpuParticles3D particles)
	{
		var steerSideDir = raycastWheel.parentNode.GlobalBasis.X;
		DebugDraw3D.DrawLine(raycastWheel.parentNode.GlobalPosition, raycastWheel.parentNode.GlobalPosition +  raycastWheel.parentNode.GlobalBasis.X, Colors.DarkRed);
		
		var tireVel = getRbPointVelocity(rb, raycastWheel.meshInstance.GlobalPosition);
		var steeringXvel = steerSideDir.Dot(tireVel);

		var tireVelLen = tireVel.Length();
		var gripFactor = tireVelLen > 0 ? Mathf.Abs(steeringXvel/tireVelLen) : 0;
		var xTraction = gripCurve.SampleBaked(gripFactor);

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

		var fvel = -raycastWheel.parentNode.GlobalBasis.Z.Dot(tireVel);
		var zfriction = raycastWheel.ztraction;

		if (raycastWheel.isBraking)
		{
			zfriction = raycastWheel.zbrakeTraction;
		}

		var zforce = rb.GlobalBasis.Z * fvel * zfriction * rb.Mass * gravity/ raycastWheels.Count;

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
		var raycastTargetLen = raycastWheel.restDistance + raycastWheel.wheelRadius + raycastWheel.overExtend;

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
		var steerInput = turnInput * tireTurnSpeed * delta;

		var maxAng = Mathf.DegToRad(tireMaxTurnDegrees);
		var minAng = - Mathf.DegToRad(tireMaxTurnDegrees);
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
					Y = Mathf.MoveToward(wheel.parentNode.Rotation.Y, 0, tireTurnSpeed * delta)}; 				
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