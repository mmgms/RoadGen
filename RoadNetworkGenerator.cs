using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public static class RoadNetworkGenerator
{
	
	public class RoadPiece
	{
		public List<Vector3> centers;
		public Vector3 intersectionCenter;
		public List<Vector3> curvePoints;
		public float width;
		public Color debugColor;

	}

	public class RoadJunction
	{
		public RoadPiece roadPiece;
		public bool isStart;
	}

	public class RoadIntersection
	{
		public List<RoadJunction> roadJunctions = [];
		public Vector3 position;
		public float radius;
	}

	public class GenNode
	{
		public RoadPiece currentRoadPiece;
	}

	public struct GenPoint
	{
		public Vector3 position;
		public float radius;
	}

	public static float roadRadiusFromWidth(float width)
	{
		return 0.7f * width;
	}

	public class RoadNetwork
	{
		public List<RoadPiece> roadPieces = [];
		public List<RoadIntersection> roadIntersections = [];
	}

	public static RoadNetwork generate(Random random, Vector3 startingPosition, Aabb bounds, float mainRoadWidth = 0.7f, float sideRoadWidth = 0.5f, int numOfSteps = 50)
	{
		var network = new RoadNetwork();
		var nodes = new Stack<GenNode>();

		nodes.Push(new GenNode
		{
			currentRoadPiece = new RoadPiece
			{
				width = mainRoadWidth,
				intersectionCenter = startingPosition,
				centers = [startingPosition],
				curvePoints = [startingPosition, startingPosition],
				debugColor = GenericUtils.Colors.GetRandomColor(random)
			}
		});

		var placedPoints = new List<GenPoint>();

		var probOfBranching = 0.2f;

		var currStep = 0;
		while (nodes.Count > 0 && currStep < numOfSteps)
		{
			var curr = nodes.Pop();

			placedPoints.Add(new GenPoint
			{
				position = curr.currentRoadPiece.centers.Last(),
				radius = roadRadiusFromWidth(curr.currentRoadPiece.width)
			});

			if (random.NextSingle() < probOfBranching)
			{
				var probOf3Branches = 0.1f;
				var numOfBranches = random.NextSingle() < probOf3Branches ? 3 : 2;
				var currRad = roadRadiusFromWidth(curr.currentRoadPiece.width);

				Vector3? prevCenter = null;
				if (curr.currentRoadPiece.centers.Count-2 >= 0)
				{
				 	prevCenter = curr.currentRoadPiece.centers[curr.currentRoadPiece.centers.Count-2];
				}
				else
				{
					prevCenter = curr.currentRoadPiece.intersectionCenter;
				}

				var lastPoint = curr.currentRoadPiece.centers.Last();
				var intersectionPoint = findRandomPlacedPoint(placedPoints, bounds, prevCenter, lastPoint,  currRad, currRad, random);
				if (intersectionPoint == null)
				{
					network.roadPieces.Add(curr.currentRoadPiece);
					continue;
				}

				placedPoints.Add(new GenPoint
				{
					position = intersectionPoint.Value,
					radius = currRad
				});

				var nextPointOnCurrRoad = findRandomPlacedPoint(placedPoints, bounds, lastPoint, intersectionPoint.Value, currRad, currRad, random);
				if (nextPointOnCurrRoad == null)
				{
					network.roadPieces.Add(curr.currentRoadPiece);
					continue;
					
				}
				curr.currentRoadPiece.curvePoints.Add((intersectionPoint.Value + curr.currentRoadPiece.centers.Last())/2);
				network.roadPieces.Add(curr.currentRoadPiece);

				var nextCurrRoadPiece = new RoadPiece
				{
					centers = [nextPointOnCurrRoad.Value],
					curvePoints = [(intersectionPoint.Value + nextPointOnCurrRoad.Value)/2, nextPointOnCurrRoad.Value],
					intersectionCenter = intersectionPoint.Value,
					width = curr.currentRoadPiece.width,
					debugColor = GenericUtils.Colors.GetRandomColor(random)
				};

				placedPoints.Add(new GenPoint
				{
					position = nextPointOnCurrRoad.Value,
					radius = currRad
				});

				
				nodes.Push(new GenNode
				{
					currentRoadPiece = nextCurrRoadPiece
				});
				
				var intersection = new RoadIntersection();
				intersection.position = intersectionPoint.Value;
				intersection.radius = currRad;

				network.roadIntersections.Add(intersection); 

				intersection.roadJunctions.Add(new RoadJunction
				{
					roadPiece = curr.currentRoadPiece,
					isStart = false
				});

				intersection.roadJunctions.Add(new RoadJunction
				{
					roadPiece = nextCurrRoadPiece,
					isStart = true
				});

				foreach (var bIdx in Enumerable.Range(0, numOfBranches-1))
				{
					var sideRoadRad = roadRadiusFromWidth(sideRoadWidth);
					var nextPointOnSideRoad = findRandomPlacedPoint(placedPoints, bounds, null, intersectionPoint.Value, currRad, sideRoadRad, random);
					if (nextPointOnSideRoad != null)
					{
						var nextSideRoadPiece = new RoadPiece
						{
							centers = [nextPointOnSideRoad.Value],
							curvePoints = [intersectionPoint.Value + intersectionPoint.Value.DirectionTo(nextPointOnSideRoad.Value) * currRad, nextPointOnSideRoad.Value],
							width = sideRoadWidth,
							intersectionCenter = intersectionPoint.Value,
							debugColor = GenericUtils.Colors.GetRandomColor(random)
						};

						placedPoints.Add(new GenPoint
						{
							position = nextPointOnSideRoad.Value,
							radius = sideRoadRad
						});

						nodes.Push(new GenNode
						{
							currentRoadPiece = nextSideRoadPiece
						});

						intersection.roadJunctions.Add(new RoadJunction
						{
							roadPiece = nextSideRoadPiece,
							isStart = true
						});

						
					}

				}
			}
			else
			{
				Vector3? prevCenter = null;
				if (curr.currentRoadPiece.centers.Count-2 >= 0)
				{
				 	prevCenter = curr.currentRoadPiece.centers[curr.currentRoadPiece.centers.Count-2];
				}
				else
				{
					prevCenter = curr.currentRoadPiece.intersectionCenter;
				}

				var lastCenter = curr.currentRoadPiece.centers.Last();
				var currRad = roadRadiusFromWidth(curr.currentRoadPiece.width);
				var nextPoint = findRandomPlacedPoint(placedPoints, bounds, prevCenter, lastCenter, currRad, currRad, random);
				if (nextPoint != null)
				{
					curr.currentRoadPiece.centers.Add(nextPoint.Value);
					curr.currentRoadPiece.curvePoints.Add((nextPoint.Value + lastCenter)/2);
					curr.currentRoadPiece.curvePoints.Add(nextPoint.Value);

					placedPoints.Add(new GenPoint
					{
						position = nextPoint.Value,
						radius = currRad
					});
					nodes.Push(curr);
				}
				else
				{
					network.roadPieces.Add(curr.currentRoadPiece);
					continue;
				}
			}

			currStep += 1;
		}

		foreach (var node in nodes)
		{
			network.roadPieces.Add(node.currentRoadPiece);
		}

		

		return network;

	}
	private static bool canPlacePoint(List<GenPoint> placedPoints, Vector3 nextPoint, float currRoadRad)
	{
		foreach (var other in placedPoints)
		{
			if (other.position.DistanceTo(nextPoint) < other.radius + currRoadRad)
			{
				return false;
			}
		}

		return true;
	}

	private static Vector3? findRandomPlacedPoint(List<GenPoint> placedPoints, Aabb bounds, Vector3? prev, Vector3 from, float fromRad, float toRad, 
		Random random, float maxdegDeviation = 20, int count = 10)
	{
		var dist = fromRad + toRad;
		var positions = new List<Vector3>();
		if (prev == null)
		{
			positions = SpawnUtilities2D.GetCircleSpawnInfo(count, Vector2.Zero, dist, random.NextSingle() * 360)
							.Select((x) => from + new Vector3(x.Position.X, 0, x.Position.Y)).ToList();
		}
		else
		{
			var dir = from - prev.Value;
			positions = SpawnUtilities2D.GetArcSpawnInfo(count, Vector2.Zero, dist, new Vector2(dir.X, dir.Z), maxdegDeviation)
							.Select((x) => from + new Vector3(x.Position.X, 0, x.Position.Y)).ToList();
			GenericUtils.ListUtils.Shuffle(random, positions);
		}
		foreach (var pos in positions)
		{
			var nextPoint = pos;
			if (!bounds.HasPoint(nextPoint))
			{
				continue;
			}
			if(canPlacePoint(placedPoints, nextPoint, toRad))
			{
				return nextPoint;
			}
		}

		return null;

	}
}