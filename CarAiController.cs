using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HSM;

public class CarAiController
{
	


	private Func<Vector3, int> findClosestWaypoint; 
	private Func<int, IEnumerable<int>> getNextWaypoints; 
	private Func<int, Vector3> getWaypointPosition; 

	private Node3D carScene;

	private CompoundState hsm;

	private float targetSpeed = 9;
	public CarAiController(Node3D carScene, 
		Func<Vector3, int> findClosestWaypoint, Func<int, IEnumerable<int>> getNextWaypoints, Func<int, Vector3> getWaypointPosition)
	{
		this.carScene = carScene;
		this.findClosestWaypoint = findClosestWaypoint;
		this.getNextWaypoints = getNextWaypoints;
		this.getWaypointPosition = getWaypointPosition;

		var targetReached = new Event("TargetReached");
		var waypointUpdated = new Event("WaypointUpdated");

		var getToNextWaypointState = new AtomicState("Reach Waypoint", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				carScene.GlobalPosition = carScene.GlobalPosition.MoveToward(currentTarget, delta * targetSpeed);

				DebugDraw3D.DrawSphere(currentTarget, 0.3f, Colors.AliceBlue);
				if (carScene.GlobalPosition.DistanceTo(currentTarget) < 1)
				{
					currentWaypointId = nextWaypointId;
					hsm.handleEvent(targetReached);
				}
			}
		});

		var updateWaypointState = new AtomicState("Update Waypoint", new StateCallbacks
		{
			onEnterAction = () =>
			{
				if (currentWaypointId == -1)
				{
					currentWaypointId = findClosestWaypoint(carScene.GlobalPosition);
				}

				nextWaypointId = getNextWaypoints(currentWaypointId).First();
				currentTarget = getWaypointPosition(nextWaypointId);


				hsm.handleEvent(waypointUpdated);
			}
		});

		hsm = new CompoundState("Mode", [updateWaypointState, getToNextWaypointState], null)
			.addTransition(updateWaypointState.getId(), getToNextWaypointState.getId(), waypointUpdated)
			.addTransition(getToNextWaypointState.getId(), updateWaypointState.getId(), targetReached);

		hsm.enterInitial();
	}

	public int currentWaypointId = -1;
	public int nextWaypointId = -1;
	public Vector3 currentTarget;

	public void process(float delta)
	{
		hsm.onProcess(delta);
	}
}