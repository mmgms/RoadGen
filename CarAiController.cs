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
	private Func<float, bool> detectObstacle; 

	private CarScene carScene;

	private CompoundState hsm;

	private float distanceToReachWaypoint = 6;
	private float maximumTurningAngleDeg = 45;
	private float maximumSpeed = 15;

	private float gasInput;
	private float gasLerpSpeed = 3;
	private float distanceToDetectObstacleFromCenterOfCar; 

	public CarAiController(CarScene carScene, 
		Func<Vector3, int> findClosestWaypoint, Func<int, IEnumerable<int>> getNextWaypoints, Func<int, Vector3> getWaypointPosition, 
		Func<float, bool> detectObstacle)
	{
		this.carScene = carScene;
		this.findClosestWaypoint = findClosestWaypoint;
		this.getNextWaypoints = getNextWaypoints;
		this.getWaypointPosition = getWaypointPosition;
		this.detectObstacle = detectObstacle;

		distanceToDetectObstacleFromCenterOfCar = carScene.carParameters.length/2 * 3f;

		var targetReached = new Event("TargetReached");
		var waypointUpdated = new Event("WaypointUpdated");

		var obstacleDetected = new Event("ObstacleDetected");
		var obstacleCleared = new Event("ObstacleCleared");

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
				gasInput = Mathf.Max(0.1f, gasInput);
				carScene.setMotorInput(gasInput);

				DebugDraw3D.DrawSphere(currentTarget, distanceToReachWaypoint, Colors.AliceBlue);
				if (carScene.GlobalPosition.DistanceTo(currentTarget) < distanceToReachWaypoint)
				{
					currentWaypointId = nextWaypointId;
					hsm.handleEvent(targetReached);
				}

				if (detectObstacle(distanceToDetectObstacleFromCenterOfCar))
				{
					hsm.handleEvent(obstacleDetected);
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

		var brakeOnObstacleState = new AtomicState("Brake on Obstacle", new StateCallbacks
		{
			onEnterAction = () =>
			{
				carScene.setBrake(true);
				carScene.setMotorInput(0);
			},
			onProcessAction = (delta) =>
			{
				if (!detectObstacle(distanceToDetectObstacleFromCenterOfCar))
				{
					hsm.handleEvent(obstacleCleared);
				}	
			},
			onExitAction = () =>
			{
				carScene.setBrake(false);
			}
		});

		hsm = new CompoundState("Mode", [updateWaypointState, getToNextWaypointState, brakeOnObstacleState], null)
			.addTransition(updateWaypointState.getId(), getToNextWaypointState.getId(), waypointUpdated)
			.addTransition(getToNextWaypointState.getId(), updateWaypointState.getId(), targetReached)

			.addTransition(getToNextWaypointState.getId(), brakeOnObstacleState.getId(), obstacleDetected)
			.addTransition(brakeOnObstacleState.getId(), getToNextWaypointState.getId(), obstacleCleared);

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