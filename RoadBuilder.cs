using System;
using System.Collections.Generic;
using System.Linq;
using GenericUtils;
using Godot;

public static class RoadBuilder
{

	public class Junction
	{
		public enum Offset{Start, End}
		public Curve3D curve;
		public Offset offset;
		public float width;

		public (Vector3, Vector3) getLRPoints()
		{
			var offsetF = offset == Offset.Start ? 0f : curve.GetBakedLength();
			var (rpoint, lpoint) = sampleRLPointAlongCurve(curve, width, offsetF);
			if (offset == Offset.Start)
			{
				return (lpoint, rpoint);
			}
			return (rpoint, lpoint);
		}
	}

	public class Intersection
	{
		public List<Junction> junctions=[];

		public void addJunction(Curve3D curve, Junction.Offset offset, float width)
		{
			junctions.Add(new Junction
			{
				curve = curve,
				offset = offset,
				width = width
			});
		}
	}

	public static Mesh buildIntersectionMesh(Intersection intersection)
	{		
		var allPoints = new List<Vector3>();

		var centerForSorting = intersection.junctions.Aggregate(Vector3.Zero, (curr, j) =>
		{
			var (r, l) = j.getLRPoints();
			return curr + r + l;
		})/(intersection.junctions.Count * 2);

		intersection.junctions.Sort((junca, juncb) =>
		{
			var (ra, la) = junca.getLRPoints();
			var (rb, lb) = juncb.getLRPoints();

			var aDir = ra - centerForSorting;
			var bDir = rb - centerForSorting;

			var angleA = aDir.SignedAngleTo(Vector3.Right, Vector3.Up);
			var angleB = bDir.SignedAngleTo(Vector3.Right, Vector3.Up);

			if (angleA > angleB)
			{
				return 1;
			}
			if (angleA < angleB)
			{
				return -1;
			}

			return 0;
		});

		foreach (var junction in intersection.junctions)
		{
			var (l, r) = junction.getLRPoints();
			allPoints.Add(l);
			allPoints.Add(r);
		}
		
		var center = allPoints.Aggregate(Vector3.Zero, (curr, x) => curr + x)/allPoints.Count;
		// DebugDraw3D.DrawSphere(center, 0.1f, Godot.Colors.Red, 1000);

		// foreach (var i in Enumerable.Range(0, allPoints.Count))
		// {
		// 	DebugDraw3D.DrawText(allPoints[i], i.ToString(),  32, null, 1000);
		// }

		// allPoints.Sort((a, b) =>
		// {
		// 	var aDir = a - center;
		// 	var bDir = b - center;

		// 	var angleA = aDir.SignedAngleTo(Vector3.Right, Vector3.Up);
		// 	var angleB = bDir.SignedAngleTo(Vector3.Right, Vector3.Up);

		// 	if (angleA > angleB)
		// 	{
		// 		return 1;
		// 	}
		// 	if (angleA < angleB)
		// 	{
		// 		return -1;
		// 	}

		// 	return 0;
		// });

		var newCurvedPoints = new List<Vector3>();

		var idx = 1;
		while (idx < allPoints.Count)
		{
			// ASSUMES ALL ON SAME PLANE AND VECTOR3.UP
			var f = allPoints[Mathf.Wrap(idx-1, 0, allPoints.Count)];
			var a = allPoints[idx];
			var b = allPoints[Mathf.Wrap(idx+1, 0, allPoints.Count)];
			var e = allPoints[Mathf.Wrap(idx+2, 0, allPoints.Count)];

			var vecA = (a - f).Rotated(Vector3.Up, Mathf.DegToRad(90));
			var vecB = (e - b).Rotated(Vector3.Up, Mathf.DegToRad(90));

			// DebugDraw3D.DrawLine(a, a + vecA, Godot.Colors.Green, 1000);
			// DebugDraw3D.DrawLine(b, b + vecB, Godot.Colors.Red, 1000);

			var res = Geometry2D.LineIntersectsLine(new Vector2(a.X, a.Z), new Vector2(vecA.X, vecA.Z), new Vector2(b.X, b.Z), new Vector2(vecB.X, vecB.Z));

			var controlPointPos = (a + b) / 2;
			if (res.VariantType != Variant.Type.Nil)
			{
				var inters = res.AsVector2();
				controlPointPos = new Vector3(inters.X, a.Y, inters.Y); 
				// DebugDraw3D.DrawSphere(controlPointPos, 0.1f, Godot.Colors.RebeccaPurple, 1000);

			}
			if (Mathf.Abs(vecA.Dot(vecB)) == 1)
			{
				controlPointPos = (a + b) / 2;
			}

			var bezCurve = new Curve3D();
			bezCurve.AddPoint(a); 
			bezCurve.AddPoint(b);
			bezCurve.SetPointOut(0, controlPointPos - a); 
			bezCurve.SetPointIn(1, controlPointPos - b); 

			newCurvedPoints.AddRange(bezCurve.Tessellate());
			idx += 2;
		}


		List<Vector3> vertices = [];
		List<Vector2> uvs = [];
		List<int> indices = [];

		foreach (var j in Enumerable.Range(0, newCurvedPoints.Count))
		{
			vertices.Add(center);
			var pointA = newCurvedPoints[j];
			vertices.Add(pointA);
			var pIdx = Mathf.Wrap(j + 1, 0, newCurvedPoints.Count);
			var pointB = newCurvedPoints[pIdx];
			vertices.Add(pointB);

			var idxOff = j * 3;
			indices.AddRange (new List<int> {idxOff+0, idxOff+1, idxOff+2});
			uvs.AddRange(new List<Vector2>{
				new Vector2(center.X, center.Z), 
				new Vector2(pointA.X, pointA.Z), 
				new Vector2(pointB.X, pointB.Z)});
		}

		// Initialize the ArrayMesh.
		var arrMesh = new ArrayMesh();
		Godot.Collections.Array arrays = [];
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
		arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();

		// Create the Mesh.
		arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);

		return arrMesh;
	}
	
	public static Mesh buildRoadMesh(Curve3D curve3D, float width, float numOfPointsPerUnit = 4, float uvStretch = 32f)
	{
		var curveLen = curve3D.GetBakedLength();
		var totalNumOfPoints = (int)MathF.Ceiling(curveLen * numOfPointsPerUnit);

		var vertsR = new List<Vector3>();
		var vertsL = new List<Vector3>();


		foreach (var i in Enumerable.Range(0, totalNumOfPoints+1))
		{
			var offset = (float)i / numOfPointsPerUnit;
			var (rpoint, lpoint) = sampleRLPointAlongCurve(curve3D, width, offset);
			// DebugDraw3D.DrawSphere(rpoint, 0.1f, Colors.Red, 1000);
			// DebugDraw3D.DrawSphere(lpoint, 0.1f, Colors.Green, 1000);

			vertsR.Add(rpoint);
			vertsL.Add(lpoint);
		}

		List<Vector3> vertices = [];
		List<Vector2> uvs = [];

		List<int> indices = [];
		var uvOffset = 0f;

		foreach (var i in Enumerable.Range(1, vertsR.Count-1))
		{
			var p1 = vertsL[i-1];
			var p2 = vertsR[i-1];
			var p3 = vertsL[Mathf.Wrap(i, 0, vertsL.Count)];
			var p4 = vertsR[Mathf.Wrap(i, 0, vertsL.Count)];

			var offset = 4 * (i-1);

			var t1 = offset + 1;
			var t2 = offset + 0;
			var t3 = offset + 2;

			var t4 = offset + 1;
			var t5 = offset + 2;
			var t6 = offset + 3;

			vertices.AddRange(new List<Vector3> {p1, p2, p3, p4});
			indices.AddRange(new List<int> {t1, t2,t3, t4, t5, t6});			

			var distance = p1.DistanceTo(p2) / uvStretch;
			var uvDistance = uvOffset + distance;
			uvs.AddRange(new List<Vector2> {new Vector2(uvOffset, 0), new Vector2(uvOffset, 1), new Vector2(uvDistance, 0), new Vector2(uvDistance, 1)});

			uvOffset += distance;

		}


		// Initialize the ArrayMesh.
		var arrMesh = new ArrayMesh();
		Godot.Collections.Array arrays = [];
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
		arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();

		// Create the Mesh.
		arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);

		return arrMesh;
	}

	private static (Vector3, Vector3) sampleRLPointAlongCurve(Curve3D curve3D, float width, float offset)
	{
		var transform = curve3D.SampleBakedWithRotation(offset);
		// DebugDraw3D.DrawGizmo(transform, null, false, 1000);

		var rpoint = transform.Origin + transform.Basis.X * width / 2;
		var lpoint = transform.Origin - transform.Basis.X * width / 2;

		return (rpoint, lpoint);
	}
}