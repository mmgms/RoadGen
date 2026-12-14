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

	private CarScene carScene;

	private CompoundState hsm;

	private float distanceToReachWaypoint = 6;
	private float maximumTurningAngleDeg = 45;
	private float maximumSpeed = 15;

	private float gasInput;
	private float gasLerpSpeed = 3;
	public CarAiController(CarScene carScene, 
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
				// carScene.GlobalPosition = carScene.GlobalPosition.MoveToward(currentTarget, delta * targetSpeed);
				var fwd = carScene.GlobalBasis.Z;
				var angleToWaypoint = fwd.SignedAngleTo(currentTarget - carScene.GlobalPosition, Vector3.Up);

				var targetAngle = angleToWaypoint;
				var err = targetAngle - carScene.getFrontWheelsSteeringAngle();
				var kp = 2f;
				carScene.setTurnInput(err * kp);

				var maximumTurningAngle = Mathf.DegToRad(maximumTurningAngleDeg);

				var speedPerc = Mathf.Abs(carScene.getSpeed()/maximumSpeed);
				var anglePerc = Mathf.Abs(targetAngle/maximumTurningAngle);

				var gasTarget = Mathf.Clamp((1-speedPerc)*(1-anglePerc), 0, 1);
				DebugDraw2D.SetText("Gas Target", gasTarget.ToString());
				
				gasInput = Mathf.Lerp(gasInput, gasTarget, delta * gasLerpSpeed);
				carScene.setMotorInput(gasInput);

				DebugDraw3D.DrawSphere(currentTarget, distanceToReachWaypoint, Colors.AliceBlue);
				if (carScene.GlobalPosition.DistanceTo(currentTarget) < distanceToReachWaypoint)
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