using System.Collections.Generic;
using System.Linq;
using Godot;

public static class RoadBuilder
{
	

	public static Mesh buildRoad(Curve3D curve3D, float width)
	{
		var curveLen = curve3D.GetBakedLength();
		var numOfPointsPerUnit = 2;
		var totalNumOfPoints = (int)(curveLen * numOfPointsPerUnit);

		var vertsR = new List<Vector3>();
		var vertsL = new List<Vector3>();

		foreach (var i in Enumerable.Range(0, totalNumOfPoints))
		{
			var offset = i / numOfPointsPerUnit;
			// var position = curve3D.SampleBaked(offset);
			var transform = curve3D.SampleBakedWithRotation(offset);

			var rpoint = transform.Origin - transform.Basis.X * width/2;
			var lpoint = transform.Origin + transform.Basis.X * width/2;

			vertsR.Add(rpoint);
			vertsL.Add(lpoint);
		}

		List<Vector3> vertices = [];
		List<Vector2> uvs = [];

		List<int> indices = [];

		foreach (var i in Enumerable.Range(1, vertsR.Count))
		{
			var p1 = vertsL[i-1];
			var p2 = vertsR[i-1];
			var p3 = vertsL[Mathf.Wrap(i, 0, vertsL.Count-1)];
			var p4 = vertsR[Mathf.Wrap(i, 0, vertsL.Count-1)];

			var offset = 4 * (i-1);

			var t1 = offset + 1;
			var t2 = offset + 0;
			var t3 = offset + 2;

			var t4 = offset + 1;
			var t5 = offset + 2;
			var t6 = offset + 3;

			vertices.AddRange(new List<Vector3> {p1, p2, p3, p4});
			indices.AddRange(new List<int> {t1, t2,t3, t4, t5, t6});
		}


		// Initialize the ArrayMesh.
		var arrMesh = new ArrayMesh();
		Godot.Collections.Array arrays = [];
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
		arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();

		// Create the Mesh.
		arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);

		return arrMesh;
	}
}