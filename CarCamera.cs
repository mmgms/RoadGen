using Godot;

public class FollowCameraController
{
	
	public float minDistance = 4.0f;
	public float maxDistance = 8.0f;
	public float height = 3.0f;

	private float cameraSensibility;
	public Camera3D camera;
	public Node3D pivot;
	private Node3D target;

	public FollowCameraController(Node3D target, float cameraSensibility = 0.002f)
	{
		this.cameraSensibility = cameraSensibility;
		camera = new Camera3D();
		pivot = new Node3D();
		pivot.AddChild(camera);
		target.AddChild(pivot);

		camera.Position = new Vector3(0, height, 0); 
		camera.TopLevel = true;

		this.target = target;
	}

	public void setTarget(Node3D target)
	{
		this.target = target;
	}

	public void handleInput(InputEvent e)
	{
		if (e is InputEventMouseMotion mouseMotion)
		{
			camera.TopLevel = false;
			pivot.RotateY(-(e as InputEventMouseMotion).Relative.X * cameraSensibility);
			camera.TopLevel = true;
		}
	}


	public void process(float delta)
	{
		var fromTarget = camera.GlobalPosition - target.GlobalPosition;

		if (fromTarget.Length() < minDistance)
		{
			fromTarget = fromTarget.Normalized() * minDistance;
		}
		else if (fromTarget.Length() > maxDistance)
		{
			fromTarget = fromTarget.Normalized() * maxDistance;
			
		}

		fromTarget.Y = height;
		camera.GlobalPosition = target.GlobalPosition + fromTarget;

		var lookUpDir = camera.GlobalPosition.DirectionTo(target.GlobalPosition).Abs() - Vector3.Up;
		if (!lookUpDir.IsZeroApprox())
		{
			camera.LookAtFromPosition(camera.GlobalPosition, target.GlobalPosition, Vector3.Up);
		}
	}

}