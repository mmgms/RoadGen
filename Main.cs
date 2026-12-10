using Godot;
using System;

public partial class Main : Node3D
{

	public override void _Ready()
	{
		
		var curve = new Curve3D();
		var camera = new Camera3D();

		AddChild(camera);
		camera.Position = Vector3.Up * 5;
		camera.Basis = Basis.Identity.Rotated(Vector3.Right, Mathf.DegToRad(-90));

		curve.AddPoint(Vector3.Zero);
		curve.AddPoint(Vector3.Right * 2);

		var meshInstance = new MeshInstance3D();
		var mesh = RoadBuilder.buildRoad(curve, 0.5f);

		meshInstance.Mesh = mesh;

		var mat = new StandardMaterial3D();
		mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;

		meshInstance.MaterialOverride = mat;

		AddChild(meshInstance);
	}

	

}
