using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Godot;

public class CarAiSpawner
{
	private int maxNumOfCars; 
	private float spawnMaxRange; 
	private float playerVisibilityRange; 
	private Func<Vector3> getPlayerPosition;
	private Func<Vector3, float, IEnumerable<Transform3D>> getPossibleSpawnTransforms; 
	private Func<Transform3D, Node3D> spawnCar;
	private Action<Node3D> despawnCar;

	private List<Node3D> cars = [];

	private Random random;

	public CarAiSpawner(int maxNumOfCars, float maxSpawnRange, float playerVisibilityRange, Random random,
	 	Func<Vector3> getPlayerPosition,
		Func<Vector3, float, IEnumerable<Transform3D>> getPossibleSpawnTransforms,
		Func<Transform3D, Node3D> spawnCar, Action<Node3D> despawnCar)
	{
		this.random = random;
		this.spawnMaxRange = maxSpawnRange;
		this.playerVisibilityRange = playerVisibilityRange;
		this.maxNumOfCars = maxNumOfCars;
		this.getPlayerPosition = getPlayerPosition;
		this.getPossibleSpawnTransforms = getPossibleSpawnTransforms;
		this.spawnCar = spawnCar;
		this.despawnCar = despawnCar;
	}

	private float rate = 1;
	private float timePassed = 0;
	public void process(float delta)
	{
		DebugDraw2D.SetText("Car Count", cars.Count.ToString());
		timePassed += delta;
		if (timePassed < rate)
		{
			return;
		}

		timePassed = 0;

		var playerPosition = getPlayerPosition();
		var carsToDespawn = new List<Node3D>();
		foreach (var car in cars)
		{
			if(car.GlobalPosition.DistanceTo(playerPosition) > spawnMaxRange)
			{
				carsToDespawn.Add(car);
			}
		}

		cars.RemoveAll((x) => carsToDespawn.Contains(x));
		foreach (var car in carsToDespawn)
		{
			despawnCar(car);
		}

		if (cars.Count < maxNumOfCars)
		{
			var possibleTransforms = getPossibleSpawnTransforms(playerPosition, spawnMaxRange).Where((x) => x.Origin.DistanceTo(playerPosition) > playerVisibilityRange).ToList();
			if (possibleTransforms.Count == 0)
			{
				return;
			}
			foreach (var i in Enumerable.Range(0, maxNumOfCars - cars.Count))
			{
				var idx = random.Next() % possibleTransforms.Count;
				var transform = possibleTransforms[idx];
				possibleTransforms.RemoveAt(idx);

				var car = spawnCar(transform);
				cars.Add(car);
			}			
		}

	}
}