using System.Collections.Generic;
using System.Linq;
using Godot;

public static class CharacterMeshesGenerator
{
	
	public static Mesh generateTorso(float height, float width, float depth)
	{
		var curve = new Curve3D();
		curve.AddPoint(Vector3.Down * height/2);
		curve.AddPoint(Vector3.Up * height/2);

		var extrudeTransforms = GenericUtils.CurveUtils.sampleCurveTransformsTessellateEvenLength(curve);
		var circleProfile = MeshGenerationUtils.ExtrudeShape.createCircle(6, 1);

		var profileCurveW = new Curve();
		profileCurveW.AddPoint(new Vector2(0, 0.01f));
		profileCurveW.AddPoint(new Vector2(0.1f, 0.5f));
		profileCurveW.AddPoint(new Vector2(0.7f, 1f));
		profileCurveW.AddPoint(new Vector2(0.9f, 1f));
		profileCurveW.AddPoint(new Vector2(1f, 0.001f));

		var profileCurveD = new Curve();
		profileCurveD.AddPoint(new Vector2(0, 0.01f));
		profileCurveD.AddPoint(new Vector2(0.5f, 1f));
		profileCurveD.AddPoint(new Vector2(0.9f, 1f));
		profileCurveD.AddPoint(new Vector2(1f, 0.001f));

		var profileScaleW = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveW, extrudeTransforms.Count, width/2);
		var profileScaleD = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveD, extrudeTransforms.Count, depth/2);

		var colorGradient = new Gradient();
		var topColor = Colors.DeepPink;
		colorGradient.SetColor(0, topColor);
		colorGradient.SetColor(1, topColor);

		var colorsAlongPath = GenericUtils.CurveUtils.sampleColorGradientUniform(colorGradient, extrudeTransforms.Count);

		var mesh = MeshGenerationUtils.generateExtrudedMeshWithProfile(circleProfile, extrudeTransforms, profileScaleD, profileScaleW, colorsAlongPath);
		var matVcol = new StandardMaterial3D{VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled};
		mesh.SurfaceSetMaterial(0, matVcol);

		return mesh;
		
	}
	public static Mesh generateHip(float height, float width, float depth)
	{
		var curve = new Curve3D();
		curve.AddPoint(Vector3.Down * height/2);
		curve.AddPoint(Vector3.Up * height/2);

		var extrudeTransforms = GenericUtils.CurveUtils.sampleCurveTransformsTessellateEvenLength(curve);
		var circleProfile = MeshGenerationUtils.ExtrudeShape.createCircle(6, 1);

		var profileCurveW = new Curve();
		profileCurveW.AddPoint(new Vector2(0, 0.01f));
		profileCurveW.AddPoint(new Vector2(0.1f, 0.5f));
		profileCurveW.AddPoint(new Vector2(0.7f, 1f));
		profileCurveW.AddPoint(new Vector2(0.9f, 1f));
		profileCurveW.AddPoint(new Vector2(1f, 0.01f));

		var profileCurveD = new Curve();
		profileCurveD.AddPoint(new Vector2(0, 0.01f));
		profileCurveD.AddPoint(new Vector2(0.5f, 1f));
		profileCurveD.AddPoint(new Vector2(0.9f, 1f));
		profileCurveD.AddPoint(new Vector2(1f, 0.01f));

		var profileScaleW = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveW, extrudeTransforms.Count, width/2);
		var profileScaleD = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveD, extrudeTransforms.Count, depth/2);

		var colorGradient = new Gradient();
		var topColor = Colors.DeepPink;
		colorGradient.SetColor(0, topColor);
		colorGradient.SetColor(1, topColor);

		var colorsAlongPath = GenericUtils.CurveUtils.sampleColorGradientUniform(colorGradient, extrudeTransforms.Count);

		var mesh = MeshGenerationUtils.generateExtrudedMeshWithProfile(circleProfile, extrudeTransforms, profileScaleD, profileScaleW, colorsAlongPath);
		var matVcol = new StandardMaterial3D{VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled};
		mesh.SurfaceSetMaterial(0, matVcol);

		return mesh;
		
	}

	public static Mesh generateHead(float height, float width, float depth)
	{
		var curve = new Curve3D();
		curve.AddPoint(Vector3.Down * height/2);
		curve.AddPoint(Vector3.Up * height/2);

		var extrudeTransforms = GenericUtils.CurveUtils.sampleCurveTransformsTessellateEvenLength(curve);
		var circleProfile = MeshGenerationUtils.ExtrudeShape.createCircle(6, 1);

		var profileCurveW = new Curve();
		profileCurveW.AddPoint(new Vector2(0, 0.01f));
		profileCurveW.AddPoint(new Vector2(0.1f, 0.5f));
		profileCurveW.AddPoint(new Vector2(0.7f, 1f));
		profileCurveW.AddPoint(new Vector2(0.9f, 1f));
		profileCurveW.AddPoint(new Vector2(1f, 0.01f));

		var profileCurveD = new Curve();
		profileCurveD.AddPoint(new Vector2(0, 0.01f));
		profileCurveD.AddPoint(new Vector2(0.5f, 1f));
		profileCurveD.AddPoint(new Vector2(0.9f, 1f));
		profileCurveD.AddPoint(new Vector2(1f, 0.01f));

		var profileScaleW = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveW, extrudeTransforms.Count, width/2);
		var profileScaleD = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveD, extrudeTransforms.Count, depth/2);

		var colorGradient = new Gradient();
		var topColor = Colors.DeepPink;
		colorGradient.SetColor(0, topColor);
		colorGradient.SetColor(1, topColor);

		var colorsAlongPath = GenericUtils.CurveUtils.sampleColorGradientUniform(colorGradient, extrudeTransforms.Count);

		var mesh = MeshGenerationUtils.generateExtrudedMeshWithProfile(circleProfile, extrudeTransforms, profileScaleD, profileScaleW, colorsAlongPath);
		var matVcol = new StandardMaterial3D{VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled};
		mesh.SurfaceSetMaterial(0, matVcol);

		return mesh;
		
	}

	public static Mesh generateNeck(float height, float width, float depth)
	{
		var curve = new Curve3D();
		curve.AddPoint(Vector3.Down * height/2);
		curve.AddPoint(Vector3.Up * height/2);

		var extrudeTransforms = GenericUtils.CurveUtils.sampleCurveTransformsTessellateEvenLength(curve);
		var circleProfile = MeshGenerationUtils.ExtrudeShape.createCircle(6, 1);

		var profileCurveW = new Curve();
		profileCurveW.AddPoint(new Vector2(0, 0.01f));
		profileCurveW.AddPoint(new Vector2(0.1f, 0.5f));
		profileCurveW.AddPoint(new Vector2(0.7f, 1f));
		profileCurveW.AddPoint(new Vector2(0.9f, 1f));
		profileCurveW.AddPoint(new Vector2(1f, 0.01f));

		var profileCurveD = new Curve();
		profileCurveD.AddPoint(new Vector2(0, 0.01f));
		profileCurveD.AddPoint(new Vector2(0.5f, 1f));
		profileCurveD.AddPoint(new Vector2(0.9f, 1f));
		profileCurveD.AddPoint(new Vector2(1f, 0.01f));

		var profileScaleW = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveW, extrudeTransforms.Count, width/2);
		var profileScaleD = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveD, extrudeTransforms.Count, depth/2);

		var colorGradient = new Gradient();
		var topColor = Colors.DeepPink;
		colorGradient.SetColor(0, topColor);
		colorGradient.SetColor(1, topColor);

		var colorsAlongPath = GenericUtils.CurveUtils.sampleColorGradientUniform(colorGradient, extrudeTransforms.Count);

		var mesh = MeshGenerationUtils.generateExtrudedMeshWithProfile(circleProfile, extrudeTransforms, profileScaleD, profileScaleW, colorsAlongPath);
		var matVcol = new StandardMaterial3D{VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled};
		mesh.SurfaceSetMaterial(0, matVcol);

		return mesh;
		
	}


	// public static Mesh generateHip()
	// {
		
	// }
	public static Mesh generateLimb(float length, float size)
	{
		var curve = new Curve3D();
		curve.AddPoint(Vector3.Forward * length/2);
		curve.AddPoint(Vector3.Back * length/2);

		var extrudeTransforms = GenericUtils.CurveUtils.sampleCurveTransformsTessellateEvenLength(curve);
		var circleProfile = MeshGenerationUtils.ExtrudeShape.createCircle(6, 1);

		var profileCurveW = new Curve();
		profileCurveW.AddPoint(new Vector2(0, 0.01f));
		profileCurveW.AddPoint(new Vector2(0.1f, 1f));
		profileCurveW.AddPoint(new Vector2(0.9f, 1f));
		profileCurveW.AddPoint(new Vector2(1f, 0.01f));

		var profileCurveD = new Curve();
		profileCurveD.AddPoint(new Vector2(0, 0.01f));
		profileCurveD.AddPoint(new Vector2(0.1f, 1f));
		profileCurveD.AddPoint(new Vector2(0.9f, 1f));
		profileCurveD.AddPoint(new Vector2(1f, 0.01f));

		var profileScaleW = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveW, extrudeTransforms.Count, size/2);
		var profileScaleD = GenericUtils.CurveUtils.sampleProfileCurveUniform(profileCurveD, extrudeTransforms.Count, size/2);

		var colorGradient = new Gradient();
		var topColor = Colors.DeepPink;
		colorGradient.SetColor(0, topColor);
		colorGradient.SetColor(1, topColor);

		var colorsAlongPath = GenericUtils.CurveUtils.sampleColorGradientUniform(colorGradient, extrudeTransforms.Count);

		var mesh = MeshGenerationUtils.generateExtrudedMeshWithProfile(circleProfile, extrudeTransforms, profileScaleW, profileScaleD, colorsAlongPath);
		var matVcol = new StandardMaterial3D{VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled};
		mesh.SurfaceSetMaterial(0, matVcol);

		return mesh;
		
	}




	// public static Mesh generateHip()
	// {
		
	// }
}