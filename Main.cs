using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

public partial class Main : Node3D
{

	public override void _Ready()
	{
		Engine.MaxFps = 60;

		_ = testAsync();
	}

	private static float roadWidth = 0.5f;


	private Color asphaltColor = Colors.Gray;
	private Color lineColor = Colors.Yellow;
	private StandardMaterial3D roadMaterial;
	private StandardMaterial3D intersectionMaterial;
	private async Task testAsync()
	{
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		var roadTexture = await RoadTextureGenerator.generateAsync(this, asphaltColor, lineColor, new Vector2I(512, 512));
		roadMaterial = new StandardMaterial3D();
		roadMaterial.AlbedoTexture = roadTexture;

		intersectionMaterial = new StandardMaterial3D();
		intersectionMaterial.AlbedoColor = asphaltColor;

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		var camera = new Camera3D();

		AddChild(camera);
		camera.Position = Vector3.Up * 7;
		camera.Basis = Basis.Identity.Rotated(Vector3.Right, Mathf.DegToRad(-90));

		// List<Vector3> points = [Vector3.Zero, new Vector3(2, 0, 0), new Vector3(2, 0, 1), new Vector3(2, 0, 2), new Vector3(0, 0, 2)];

		// foreach (var idx in Enumerable.Range(0, curve.PointCount))
		// {
		// 	var pos = curve.GetPointPosition(idx);
		// 	var inPos = curve.GetPointIn(idx);
		// 	var outPos = curve.GetPointOut(idx);
		// 	DebugDraw3D.DrawSphere(pos, 0.1f, null, 1000);
		// 	DebugDraw3D.DrawLine(pos, pos + inPos, Colors.Green, 1000);
		// 	DebugDraw3D.DrawLine(pos, pos + outPos, Colors.Red, 1000);
		// }

		// addTestRoad([Vector3.Zero, new Vector3(2, 0, 0), new Vector3(2, 0, 1), new Vector3(2, 0, 2), new Vector3(0, 0, 2)]);
		// addTestRoad([new Vector3(-1, 0, -3), new Vector3(-1, 0, -5), new Vector3(-4, 0, -5)]);

		var nearIntrval = 0.5f;
		var farIntrval = 2;

		var (curveA, meshA) = addTestRoad ([new Vector3(-farIntrval, 0, 0), new Vector3(-nearIntrval, 0, 0)]);
		var (curveB, meshB) = addTestRoad ([new Vector3(0, 0, -farIntrval), new Vector3(0, 0, -nearIntrval)]);

		// addTestRoad ([new Vector3(farIntrval, 0, 0), new Vector3(nearIntrval, 0, 0)]);
		var (curveC, meshC) = addTestRoad ([new Vector3(nearIntrval, 0, 0), new Vector3(farIntrval, 0, 0)]);

		var (curveD, meshD) = addTestRoad ([new Vector3(0, 0, farIntrval), new Vector3(0, 0, nearIntrval)]);

		var intersection = new RoadBuilder.Intersection();
		intersection.addJunction(curveA, RoadBuilder.Junction.Offset.End, roadWidth);
		intersection.addJunction(curveB, RoadBuilder.Junction.Offset.End, roadWidth);
		intersection.addJunction(curveC, RoadBuilder.Junction.Offset.Start, roadWidth);
		intersection.addJunction(curveD, RoadBuilder.Junction.Offset.End, roadWidth);

		var intersectionMesh = RoadBuilder.buildIntersectionMesh(intersection);
		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = intersectionMesh;
		meshInstance.MaterialOverride = intersectionMaterial;
		
		AddChild(meshInstance);

		// addTestRoad ([new Vector3(-2, 0, 0), new Vector3(-1, 0, 0)]);
	}

	private (Curve3D, Mesh) addTestRoad(List<Vector3> points)
	{
		var curve = createCurve(points);

		// DebugDraw3D.DrawSphere(curve.GetPointPosition(0), 0.1f, Colors.Green, 1000);
		// DebugDraw3D.DrawSphere(curve.GetPointPosition(curve.PointCount-1), 0.1f, Colors.Red, 1000);
		var meshInstance = new MeshInstance3D();
		var mesh = RoadBuilder.buildRoadMesh(curve, roadWidth);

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



}
