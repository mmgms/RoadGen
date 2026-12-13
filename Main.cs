using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

public partial class Main : Node3D
{

	private String accelerateAction = "accell";
	private String decelerateAction = "decell";
	private String turnRight = "turnRight";
	private String turnLeft = "turnLeft";

	private String forwardAction = "forward";
	private String backAction = "back";
	private String leftAction = "left";
	private String rightAction = "right";
	private String handbrackeAction = "handbrake";
	private String brackeAction = "brake";
	public override void _Ready()
	{
		Engine.MaxFps = 60;

		_ = testAsync();
	}

	private void addInputActions()
	{

		InputMap.AddAction(forwardAction);
		InputMap.AddAction(backAction);
		InputMap.AddAction(leftAction);
		InputMap.AddAction(rightAction);

		InputMap.AddAction(accelerateAction);
		InputMap.AddAction(decelerateAction);

		InputMap.AddAction(turnRight);
		InputMap.AddAction(turnLeft);

		InputMap.AddAction(handbrackeAction);
		InputMap.AddAction(brackeAction);

		var evW = new InputEventKey();
		evW.Keycode = Key.W;
		InputMap.ActionAddEvent(forwardAction, evW);
		var evA = new InputEventKey();
		evA.Keycode = Key.A;
		InputMap.ActionAddEvent(leftAction, evA);
		var evS = new InputEventKey();
		evS.Keycode = Key.S;
		InputMap.ActionAddEvent(backAction, evS);
		var evD = new InputEventKey();
		evD.Keycode = Key.D;
		var evSpace = new InputEventKey();
		evSpace.Keycode = Key.Space;

		var evShift = new InputEventKey();
		evShift.Keycode = Key.Shift;

		InputMap.ActionAddEvent(rightAction, evD);

		InputMap.ActionAddEvent(accelerateAction, evW);
		InputMap.ActionAddEvent(decelerateAction, evS);

		InputMap.ActionAddEvent(turnLeft, evA);
		InputMap.ActionAddEvent(turnRight, evD);

		InputMap.ActionAddEvent(handbrackeAction, evShift);
		InputMap.ActionAddEvent(brackeAction, evSpace);
	}


	private static float roadWidthMain = 20f;
	private static float roadWidth = 20f;

	private static float pointsPerUnitLength = 0.5f;


	private Color asphaltColor = Colors.Gray;
	private Color carColor = Colors.LightGray;
	private Color lineColor = Colors.Yellow;
	private StandardMaterial3D roadMaterial;
	private StandardMaterial3D intersectionMaterial;
	private StandardMaterial3D carMaterial;

	private Camera3D topDownCamera;
	private Camera3D carFollowCamera;

	private CarCameraController carCameraController;

	private CarScene playerCarScene;

	private uint staticLayer = 0b1;
	private uint rbLayer = 0b100;

	public class RoadWaypoint
	{
		
	}
	private async Task testAsync()
	{
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		addInputActions();

		var roadTexture = await RoadTextureGenerator.generateAsync(this, asphaltColor, lineColor, new Vector2I(512, 512), linePerc: 0.02f, lineOffsetPerc: 0.02f);
		roadMaterial = new StandardMaterial3D();
		roadMaterial.AlbedoTexture = roadTexture;

		intersectionMaterial = new StandardMaterial3D();
		intersectionMaterial.AlbedoColor = asphaltColor;

		carMaterial = new StandardMaterial3D();
		carMaterial.AlbedoColor = carColor;

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		topDownCamera = new Camera3D();

		AddChild(topDownCamera);
		topDownCamera.Position = Vector3.Up * 120;
		topDownCamera.Basis = Basis.Identity.Rotated(Vector3.Right, Mathf.DegToRad(-90));

		// test4wayJunction();

		// addTestRoad ([new Vector3(-2, 0, 0), new Vector3(-1, 0, 0)]);
		var seed = 1532414109;
		// seed = System.Environment.TickCount;
		GD.Print(seed);
		var random = new Random(seed);
		
		var networkSize = 1000;
		var networkBounds = new Aabb(new Vector3(- networkSize/2, -0.5f, -networkSize/2), new Vector3(networkSize, 1, networkSize));		

		var startingPosition = new Vector3(networkBounds.Position.X, 0, networkBounds.Position.Z) + new Vector3(10, 0, 10) * 10; 
		startingPosition = Vector3.Zero;
		var res = RoadNetworkGenerator.generate(random, 
			startingPosition
			, networkBounds, roadWidthMain, roadWidthMain * 0.85f, 500);

		var network = res.network;

		GD.Print($"Road pieces: {network.roadPieces.Count}");
		GD.Print($"Road intersections: {network.roadIntersections.Count}");

		var roadPieceToCurve = new Dictionary<RoadNetworkGenerator.RoadPiece, Curve3D>();

		foreach (var piece in network.roadPieces)
		{
			// DebugDraw3D.DrawPointPath(piece.curvePoints.ToArray(), 
			// 	DebugDraw3D.PointType.TypeSphere, 
			// 	RoadNetworkGenerator.roadRadiusFromWidth(piece.width) * 0.1f, piece.debugColor, piece.debugColor, 1000);

			var (curve, mesh) = addTestRoad(piece.curvePoints, piece.width);
			roadPieceToCurve[piece] = curve;
		}

		foreach (var intersection in network.roadIntersections)
		{
			// DebugDraw3D.DrawSphere(intersection.position, intersection.radius * 0.1f, Colors.RebeccaPurple, 1000);

			var intersectionInfo = new RoadBuilder.Intersection();
			foreach (var junc in intersection.roadJunctions)
			{
				var off = junc.isStart ? RoadBuilder.Junction.Offset.Start : RoadBuilder.Junction.Offset.End;
				intersectionInfo.addJunction(roadPieceToCurve[junc.roadPiece], off, junc.roadPiece.width);
			}
			addIntersection(intersectionInfo);		
		}

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		foreach (var child in GenericUtils.NodeUtilities.FindChildren(this, (x) => x is MeshInstance3D))
		{
			var meshInstance = child as MeshInstance3D;
			meshInstance.CreateTrimeshCollision();
		}

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		var groundPlane = new MeshInstance3D();
		groundPlane.Position = Vector3.Down * 0.05f;
		groundPlane.Mesh = new PlaneMesh
		{
			Orientation = PlaneMesh.OrientationEnum.Y,
			Size = new Vector2(networkSize, networkSize),
			SubdivideDepth = networkSize/10,
			SubdivideWidth = networkSize/10
		};

		AddChild(groundPlane);
		groundPlane.CreateTrimeshCollision();

		var obstacleHeight = 12;

		var obstacleRadius = 4;
		var maxObstacleX = 80;
		var maxObstacleZ = 80;

		var startPos = 	new Vector3(-(int)networkBounds.Size.X/2, 0, -(int)networkBounds.Size.Z/2);
		var obsCount = 0;
		var transforms = new List<Transform3D>();
		var watch = new Stopwatch();
		watch.Start();
		foreach(var x in Enumerable.Range(0, maxObstacleX))
		{
			foreach(var z in Enumerable.Range(0, maxObstacleZ))
			{
				var testPos = startPos + new Vector3(x, 0, z) * networkBounds.Size/maxObstacleX;
				var testRadius = obstacleRadius * 2;
				if (RoadNetworkGenerator.canPlacePoint(res.points, testPos, testRadius))
				{
					var finalPos = testPos + MathUtils.Functions.RandomDirectionXZ(random) * random.NextSingle() * testRadius;
					transforms.Add(new Transform3D(Basis.Identity.Rotated(Vector3.Up, random.NextSingle() * 2 * Mathf.Pi), finalPos));
					obsCount += 1;
				}
			}
		}
		watch.Stop();

		GD.Print($"Time To create obstacle transforms: {watch.Elapsed.TotalSeconds}");
		watch.Reset();
		watch.Start();
		foreach (var transform in transforms)
		{
			createObstacle(transform, obstacleRadius, obstacleHeight);
		}
		watch.Stop();
		GD.Print($"Time To place obstacles: {watch.Elapsed.TotalSeconds}");
		GD.Print($"Obstacle Count : {obsCount}");

		// var ramp = GenericUtils.MeshGeneration.generateRamp(new Vector3I(7, 6, 3));
		// var rampMesh = new MeshInstance3D();
		// rampMesh.Mesh = ramp;
		// AddChild(rampMesh);

		// rampMesh.Position = Vector3.Zero + Vector3.Forward * 10 - Vector3.Up;
		// rampMesh.RotateY(Mathf.DegToRad(90));
		// rampMesh.MaterialOverride = carMaterial;
		// rampMesh.CreateConvexCollision();
	
		var allMapCamera = new Camera3D();
		AddChild(allMapCamera);

		allMapCamera.Translate(Vector3.Up * networkSize * 0.8f);
		allMapCamera.RotateX(-Mathf.DegToRad(90));

		var carParameters = new CarScene.CarParameters();
		var frontWheelParameters = new CarScene.WheelParameters().createDefaultGripCurveFrontWheels();
		var backWheelParameters = new CarScene.WheelParameters().createDefaultGripCurveBackWheels();

		var spawnTransform = new Transform3D(Basis.Identity.Rotated(Vector3.Up, Mathf.DegToRad(180)), network.roadIntersections.First().position + Vector3.Up);
		playerCarScene = new CarScene(this, spawnTransform, 
			carParameters, frontWheelParameters, backWheelParameters, staticLayer, rbLayer);

		foreach (var child in GenericUtils.NodeUtilities.FindChildren(playerCarScene, (x) => x is MeshInstance3D))
		{
			(child as MeshInstance3D).MaterialOverride = carMaterial;
		}
		carCameraController = new CarCameraController(playerCarScene);

		carFollowCamera = carCameraController.camera;
		carFollowCamera.MakeCurrent();

		// allMapCamera.MakeCurrent();
	}

	private Node3D createObstacle(Transform3D transform, float size, float height)
	{
		var obstacle = new Node3D();
		var mesh = new BoxMesh{Size = new Vector3{X=size, Y=height, Z=size}};
		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = mesh;
		obstacle.AddChild(meshInstance);
		AddChild(obstacle);
		meshInstance.Position = Vector3.Up * height/2;

		var staticBody = new StaticBody3D();
		var collisionShape = new CollisionShape3D();
		collisionShape.Shape = new BoxShape3D{Size = mesh.Size};
		staticBody.AddChild(collisionShape);

		meshInstance.AddChild(staticBody);

		obstacle.Transform = transform;
		meshInstance.MaterialOverride = new StandardMaterial3D
		{
			AlbedoColor = Colors.DarkGray
		};
		return obstacle;


	}

	private void test4wayJunction()
	{
		var nearIntrval = 0.5f;
		var farIntrval = 2;

		var (curveA, meshA) = addTestRoad([new Vector3(-farIntrval, 0, 0), new Vector3(-nearIntrval, 0, 0)], roadWidth);
		var (curveB, meshB) = addTestRoad([new Vector3(0, 0, -farIntrval), new Vector3(0, 0, -nearIntrval)], roadWidth);

		// addTestRoad ([new Vector3(farIntrval, 0, 0), new Vector3(nearIntrval, 0, 0)]);

		var (curveC, meshC) = addTestRoad([new Vector3(nearIntrval, 0, 0), new Vector3(farIntrval, 0, 0)], roadWidth);

		var (curveD, meshD) = addTestRoad([new Vector3(0, 0, farIntrval), new Vector3(0, 0, nearIntrval)], roadWidth);

		var intersection = new RoadBuilder.Intersection();
		intersection.addJunction(curveC, RoadBuilder.Junction.Offset.Start, roadWidth);
		intersection.addJunction(curveA, RoadBuilder.Junction.Offset.End, roadWidth);
		intersection.addJunction(curveD, RoadBuilder.Junction.Offset.End, roadWidth);
		intersection.addJunction(curveB, RoadBuilder.Junction.Offset.End, roadWidth);

		addIntersection(intersection);
	}

	private void addIntersection(RoadBuilder.Intersection intersection)
	{
		var intersectionMesh = RoadBuilder.buildIntersectionMesh(intersection);
		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = intersectionMesh;
		meshInstance.MaterialOverride = intersectionMaterial;

		AddChild(meshInstance);
	}

	private (Curve3D, Mesh) addTestRoad(List<Vector3> points, float width)
	{
		var curve = createCurve(points);

		// DebugDraw3D.DrawSphere(curve.GetPointPosition(0), 0.1f, Colors.Green, 1000);
		// DebugDraw3D.DrawSphere(curve.GetPointPosition(curve.PointCount-1), 0.1f, Colors.Red, 1000);
		var meshInstance = new MeshInstance3D();
		var mesh = RoadBuilder.buildRoadMesh(curve, width, pointsPerUnitLength);

		meshInstance.Mesh = mesh;
		meshInstance.MaterialOverride = roadMaterial;
		AddChild(meshInstance);
		return (curve, mesh);
	}

	//take consecutive 3 points and build curve

	private Curve3D createCurve (List<Vector3> points)
	{
		var curve = new Curve3D();
		var i = 0;
		var pointDefinitions = new List<Vector3>();
		var ins = new Dictionary<int, Vector3>();
		var outs = new Dictionary<int, Vector3>();
		while (i < points.Count)
		{
			if (i == points.Count - 1)
			{
				pointDefinitions.Add(points[i]);
				break;
			}
			if (i + 2 < points.Count)
			{
				var a = points[i];
				var middle = points[i + 1];
				var b = points[i + 2];
				pointDefinitions.Add(a);
				outs[pointDefinitions.Count-1] = middle - a;

				ins[pointDefinitions.Count] = middle - b;

				i += 2;
				continue;
			}
			else
			{
				if (i + 1 < points.Count)
				{
					pointDefinitions.Add(points[i]);
					pointDefinitions.Add(points[i+1]);
					break;
				}
			}
			Debug.Assert(false);
		}

		foreach (var idx in Enumerable.Range(0, pointDefinitions.Count))
		{
			curve.AddPoint(pointDefinitions[idx]);
			if (ins.TryGetValue(idx, out Vector3 valIn))
			{
				curve.SetPointIn(idx, valIn);
			}
			if (outs.TryGetValue(idx, out Vector3 valOut))
			{
				curve.SetPointOut(idx, valOut);
			}
		}

		return curve;
	}

	private float cameraSpeed = 10;
	private float cameraYoffset = 300;
	private Vector2 cameraXZoffset = new Vector2(10, 10);
	public void process(float delta)
	{
		if (playerCarScene == null)
		{
			return;
		}

		carCameraController.process(delta);
		// var dir = Input.GetVector(leftAction, rightAction, forwardAction, backAction);
		// DebugDraw2D.SetText("dir", dir.ToString());
		var carAccellInput = Input.GetAxis(decelerateAction, accelerateAction);
		var turnInput = Input.GetAxis(turnRight, turnLeft);
		playerCarScene.setMotorInput(carAccellInput);
		playerCarScene.setTurnInput(turnInput);
		playerCarScene.setHandBrake(Input.IsActionPressed(handbrackeAction));
		playerCarScene.setBrake(Input.IsActionPressed(brackeAction));

		playerCarScene.process(delta);
		topDownCamera.GlobalPosition = new Vector3(
			playerCarScene.GlobalPosition.X + cameraXZoffset.X, 
			playerCarScene.GlobalPosition.Y + 
			cameraYoffset, playerCarScene.GlobalPosition.Z + cameraXZoffset.Y);
		topDownCamera.LookAt(playerCarScene.GlobalPosition);
	}
	public override void _PhysicsProcess(double delta)
	{
		process((float)delta);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (carCameraController == null)
		{
			return;
		}

		carCameraController.handleInput(e);
	}




}
