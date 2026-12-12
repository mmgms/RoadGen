using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public static class RoadNetworkGenerator
{
	
	public class RoadPiece
	{
		public List<Vector3> centers;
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
		return 1.5f * width;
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
				centers = [startingPosition],
				curvePoints = [startingPosition, startingPosition],
				debugColor = GenericUtils.Colors.GetRandomColor(random)
			}
		});

		var placedPoints = new List<GenPoint>();

		var probOfBranching = 0.05f;

		var currStep = 0;
		while (nodes.Count > 0 && currStep < numOfSteps)
		{
			// if (currStep == 3)
			// {
			// 	break;
			// }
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

				var intersectionPoint = findRandomPlacedPoint(placedPoints, bounds, curr.currentRoadPiece.centers.Last(),  currRad, currRad, random);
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

				var nextPointOnCurrRoad = findRandomPlacedPoint(placedPoints, bounds, intersectionPoint.Value, currRad, currRad, random);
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
					var nextPointOnSideRoad = findRandomPlacedPoint(placedPoints, bounds, intersectionPoint.Value, currRad, sideRoadRad, random);
					if (nextPointOnSideRoad != null)
					{
						var nextSideRoadPiece = new RoadPiece
						{
							centers = [nextPointOnSideRoad.Value],
							curvePoints = [intersectionPoint.Value + intersectionPoint.Value.DirectionTo(nextPointOnSideRoad.Value) * currRad, nextPointOnSideRoad.Value],
							width = sideRoadWidth,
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
				var lastCenter = curr.currentRoadPiece.centers.Last();
				var currRad = roadRadiusFromWidth(curr.currentRoadPiece.width);
				var nextPoint = findRandomPlacedPoint(placedPoints, bounds, lastCenter, currRad, currRad, random);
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

	private static Vector3? findRandomPlacedPoint(List<GenPoint> placedPoints, Aabb bounds, Vector3 from, float fromRad, float toRad, Random random, int angles = 10)
	{
		var dist = fromRad + toRad;
		foreach (var info in SpawnUtilities2D.GetCircleSpawnInfo(angles, Vector2.Zero, dist, random.NextSingle() * 360))
		{
			var offset = info.Position;
			var nextPoint = from + new Vector3(offset.X, 0, offset.Y);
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