using System.Collections.Generic;
using Godot;

public class CarBuilder
{

	public class CarGenerationParameters
	{
		public float length = 3f; 
		public float width = 1.5f; 
		public float height = 1.0f; 

		public float roofHPerc { get {return 1 - middleHPerc;}}
		public float frontHPerc = 0.4f;
		public float middleHPerc = 0.55f;
		public float backHPerc = 0.5f;

		public float frontLPerc = 0.3f;
		public float middleLPerc = 0.6f;
		public float backLPerc { get {return 1 - frontLPerc - middleLPerc;}}

	}

	private static float thickness = 0.1f;
	public static (Node3D, CollisionShape3D) generate(CarGenerationParameters parameters)
	{
		var root = new Node3D();

		var frontSideLen = parameters.length * parameters.frontLPerc;
		var middleSideLen = parameters.length * parameters.middleLPerc;
		var backSideLen = parameters.length * parameters.backLPerc;

		var frontSideHeight = parameters.height * parameters.frontHPerc;
		var middleSideHeight = parameters.height * parameters.middleHPerc;
		var roofHeight = parameters.height * parameters.roofHPerc;
		var backSideHeight = parameters.height * parameters.backHPerc;

		var frontSideMesh = new BoxMesh{Size = new Vector3(thickness, frontSideHeight, frontSideLen)};

		foreach (var side in new List<Vector3> (){Vector3.Left, Vector3.Right })
		{
			var sideMeshInstance = new MeshInstance3D();
			sideMeshInstance.Mesh = frontSideMesh;

			sideMeshInstance.Transform = new Transform3D(Basis.Identity, 
				new Vector3(parameters.width/2 * Mathf.Sign(side.X), 0, frontSideLen/2+ middleSideLen/2));
			
			root.AddChild(sideMeshInstance);
		}

		var hoodPivot = new Node3D();
		root.AddChild(hoodPivot);
		hoodPivot.Position = new Vector3(0, frontSideHeight/2, middleSideLen/2);

		var hood = new MeshInstance3D();
		var hoodLength = frontSideLen;
		var hoodWidth = parameters.width;
		var hoodMesh = new BoxMesh{Size = new Vector3(hoodWidth, thickness, hoodLength)};
		hood.Mesh = hoodMesh;
		hoodPivot.AddChild(hood);
		hood.Position = new Vector3(0, 0, frontSideLen/2);

		var front = new MeshInstance3D();
		var frontMesh = new BoxMesh{Size = new Vector3(parameters.width, frontSideHeight, thickness)};
		front.Mesh = frontMesh;
		root.AddChild(front);
		front.Position = new Vector3(0, 0, frontSideLen + middleSideLen/2);


		var backSideMesh = new BoxMesh{Size = new Vector3(thickness, backSideHeight, backSideLen)};

		foreach (var side in new List<Vector3> (){Vector3.Left, Vector3.Right })
		{
			var sideMeshInstance = new MeshInstance3D();
			sideMeshInstance.Mesh = backSideMesh;

			sideMeshInstance.Transform = new Transform3D(Basis.Identity, 
				new Vector3(parameters.width/2 * Mathf.Sign(side.X), 0, -(backSideLen/2+ middleSideLen/2)));
			
			root.AddChild(sideMeshInstance);
		}

		var trunkPivot = new Node3D();
		root.AddChild(trunkPivot);
		trunkPivot.Position = new Vector3(0, backSideHeight/2, -middleSideLen /2);

		var trunk = new MeshInstance3D();
		var trunkLength = backSideLen;
		var trunkWidth = parameters.width;
		var trunkMesh = new BoxMesh{Size = new Vector3(trunkWidth, thickness, trunkLength)};
		trunk.Mesh = trunkMesh;
		trunkPivot.AddChild(trunk);
		trunk.Position = new Vector3(0, 0, -backSideLen/2);

		var back = new MeshInstance3D();
		var backMesh = new BoxMesh{Size = new Vector3(parameters.width, backSideHeight, thickness)};
		back.Mesh = backMesh;
		root.AddChild(back);
		back.Position = new Vector3(0, 0, -backSideLen + -middleSideLen/2);
		back.Basis = Basis.Identity.Rotated(Vector3.Up, Mathf.Pi);

		var roof = new MeshInstance3D();
		var roofMesh = new BoxMesh{Size = new Vector3(parameters.width, thickness, middleSideLen)};
		roof.Mesh = roofMesh;
		root.AddChild(roof);
		roof.Position = new Vector3(0, roofHeight + middleSideHeight/2, 0); 

		var bottom = new MeshInstance3D();
		var bottomMesh = new BoxMesh{Size = new Vector3(parameters.width, thickness, parameters.length)};
		bottom.Mesh = bottomMesh;
		root.AddChild(bottom);
		bottom.Position = new Vector3(0, -middleSideHeight/2, - parameters.length/2 + middleSideLen/2 + frontSideLen); 
		bottom.Basis = Basis.Identity.Rotated(Vector3.Forward, Mathf.Pi);

		var middleFrameMesh = new BoxMesh{Size = new Vector3(0.1f, parameters.height, 0.1f)};
		foreach (var side in new List<Vector3> (){Vector3.Left, Vector3.Right })
		{
			foreach (var fb in new List<Vector3> (){Vector3.Back, Vector3.Zero, Vector3.Forward })
			{				
				var frameMeshInstance = new MeshInstance3D();
				frameMeshInstance.Mesh = middleFrameMesh;

				frameMeshInstance.Transform = new Transform3D(Basis.Identity, 
					new Vector3(parameters.width/2 * Mathf.Sign(side.X), parameters.height/2 - middleSideHeight/2, middleSideLen/2 * Mathf.Sign(fb.Z)));
				
				root.AddChild(frameMeshInstance);
			}
		}

		var carDoorMesh = new BoxMesh{Size = new Vector3(thickness, middleSideHeight, middleSideLen/2)};
		foreach (var side in new List<Vector3> (){Vector3.Left, Vector3.Right })
		{
			foreach (var fb in new List<Vector3> (){Vector3.Back, Vector3.Forward })
			{
				var carDoorPivot = new Node3D();

				carDoorPivot.Position = new Vector3(parameters.width/2 * Mathf.Sign(side.X), - middleSideHeight/2, (fb.Z > 0 ? 1 : 0) * middleSideLen/2);
				carDoorPivot.Basis = Basis.Identity;

				var meshInstance = new MeshInstance3D();
				meshInstance.Mesh = carDoorMesh;
				carDoorPivot.AddChild(meshInstance);
				meshInstance.Position = new Vector3(0, carDoorMesh.Size.Y/2, -carDoorMesh.Size.Z/2);

				// carDoorPivot.RotateY(-Mathf.Sign(side.X) * Mathf.DegToRad(45));


				root.AddChild(carDoorPivot);
			}
		}

		var collisionShape = new CollisionShape3D();
		var shape = new BoxShape3D{Size = new Vector3(parameters.width, parameters.height, parameters.length)};
		collisionShape.Shape = shape;
		collisionShape.Position = new Vector3(0, 0, - parameters.length/2 + middleSideLen/2 + frontSideLen); 

		return (root, collisionShape);
	} 		
}