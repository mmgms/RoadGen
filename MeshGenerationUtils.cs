using System.Collections.Generic;
using System.Linq;
using Godot;

public static class MeshGenerationUtils
{
	public class ExtrudeShape
	{
		public List<Vector2> verts = [];
		public List<Vector2> normals = [];
		public List<float> us = [];
		public List<int> lines = [];

		public static ExtrudeShape createCircle(int segments, float radius)
		{
			var shape = new ExtrudeShape();
			var infos = SpawnUtilities2D.GetCircleSpawnInfo(segments, Vector2.Zero, radius, 0, -1);
			foreach (var info in infos)
			{
				shape.verts.Add(info.Position);
				shape.normals.Add(info.LookDirection);
			}
			shape.verts.Add(infos[0].Position);
			shape.normals.Add(infos[0].LookDirection);
			var points = shape.verts.Count;
			shape.us = Enumerable.Range(0, points).Select((i) => i /((float)points-1)).ToList();
			foreach (var i in Enumerable.Range(0, points-1))
			{
				shape.lines.Add(i);
				shape.lines.Add(i+1);
			}

			return shape;
		}

	}
	
	public static Mesh generateExtrudedMeshWithProfile(ExtrudeShape extrudeShape, 
		List<Transform3D> path, 
		List<float> profileX=null, 
		List<float> profileY=null,
		List<Color> colorsAlongPath=null
		)
	{
		int vertsInShape = extrudeShape.verts.Count;
		int segments = path.Count - 1;
		int edgeLoops = path.Count;
		int vertCount = vertsInShape * edgeLoops;
		int triCount = extrudeShape.lines.Count * segments;
		int triIndexCount = triCount * 3;

		var triangleIndices = new int[triIndexCount];
		var vertices = new Vector3[vertCount];
		var colors = new Color[vertCount];
		var normals = new Vector3[vertCount];
		var uvs = new Vector2[vertCount];
		var currLen = 0f;
		for (int i = 0; i < path.Count; i++)
		{
			if (i > 0)
			{
				currLen += path[i].Origin.DistanceTo(path[i-1].Origin);
			}
			var profileScaleX = 1f;
			if (profileX != null)
			{
				profileScaleX = profileX[i]; 
			}
			var profileScaleY = 1f;
			if (profileY != null)
			{
				profileScaleY = profileY[i]; 
			}
			int offset = i * vertsInShape;
			for (int j = 0; j < vertsInShape; j++)
			{
				int id = offset + j;
				var vertLocal = new Vector3(extrudeShape.verts[j].X * profileScaleX, extrudeShape.verts[j].Y * profileScaleY, 0);
				var normLocal = new Vector3(extrudeShape.normals[j].X, extrudeShape.normals[j].Y, 0);
				vertices[id] = path[i] * vertLocal;
				normals[id] = path[i].Basis * normLocal;
				var v = i /((float)edgeLoops);
				v = currLen;
				uvs[id] = new Vector2(extrudeShape.us[j], v);

				var vertexColor = Colors.Black;
				if (colorsAlongPath != null)
				{
					vertexColor = colorsAlongPath[i];
				}
				colors[id] = vertexColor;
			}
		}

		int ti = 0;
		for (int i = 0; i < segments; i++)
		{
			int offset = i * vertsInShape;
			for (int l = 0; l < extrudeShape.lines.Count; l+=2)
			{

				int a = offset + extrudeShape.lines[l] + vertsInShape; 
				int b = offset + extrudeShape.lines[l]; 
				int c = offset + extrudeShape.lines[l+1]; 
				int d = offset + extrudeShape.lines[l+1] + vertsInShape; 
				triangleIndices[ti] = c; ti++;
				triangleIndices[ti] = b; ti++;
				triangleIndices[ti] = a; ti++;
				triangleIndices[ti] = a; ti++;
				triangleIndices[ti] = d; ti++;
				triangleIndices[ti] = c; ti++;
			}
		}


		var arrMesh = new ArrayMesh();
		Godot.Collections.Array arrays = [];
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices;
		arrays[(int)Mesh.ArrayType.Color] = colors;
		arrays[(int)Mesh.ArrayType.Index] = triangleIndices;
		arrays[(int)Mesh.ArrayType.Normal] = normals;
		arrays[(int)Mesh.ArrayType.TexUV] = uvs;

		// Create the Mesh.
		arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);

		return arrMesh;

	}

}