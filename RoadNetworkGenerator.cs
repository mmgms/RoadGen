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

		public bool isStartConnected = true;
		public bool isEndConnected;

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

		public RoadPiece roadPiece;
		public RoadIntersection roadIntersection;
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
				debugColor = GenericUtils.Colors.GetRandomColor(random),
				isStartConnected = false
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
				radius = roadRadiusFromWidth(curr.currentRoadPiece.width),
				roadPiece = curr.currentRoadPiece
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


				var nextPointOnCurrRoad = findRandomPlacedPoint(placedPoints, bounds, lastPoint, intersectionPoint.Value, currRad, currRad, random);
				if (nextPointOnCurrRoad == null)
				{
					network.roadPieces.Add(curr.currentRoadPiece);
					continue;
					
				}

				var intersection = new RoadIntersection();
				placedPoints.Add(new GenPoint
				{
					position = intersectionPoint.Value,
					radius = currRad,
					roadIntersection = intersection 
				});

				curr.currentRoadPiece.isEndConnected = true;

				curr.currentRoadPiece.curvePoints.Add((intersectionPoint.Value + curr.currentRoadPiece.centers.Last())/2);
				network.roadPieces.Add(curr.currentRoadPiece);

				var nextCurrRoadPiece = new RoadPiece
				{
					centers = [nextPointOnCurrRoad.Value],
					curvePoints = [(intersectionPoint.Value + nextPointOnCurrRoad.Value)/2, nextPointOnCurrRoad.Value],
					intersectionCenter = intersectionPoint.Value,
					width = curr.currentRoadPiece.width,
					debugColor = GenericUtils.Colors.GetRandomColor(random),
					isStartConnected = true
				};

				placedPoints.Add(new GenPoint
				{
					position = nextPointOnCurrRoad.Value,
					radius = currRad,
					roadPiece = nextCurrRoadPiece
				});

				
				nodes.Push(new GenNode
				{
					currentRoadPiece = nextCurrRoadPiece
				});
				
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
							isStartConnected = true,

							debugColor = GenericUtils.Colors.GetRandomColor(random)
						};

						placedPoints.Add(new GenPoint
						{
							position = nextPointOnSideRoad.Value,
							radius = sideRoadRad,
							roadPiece = nextSideRoadPiece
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
						radius = currRad,
						roadPiece = curr.currentRoadPiece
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
		
		var extendSteps = 5;
		foreach (var pieceToConnect in network.roadPieces.Where((x) => x.isEndConnected == false))
		{
			if (pieceToConnect == null)
			{
				break;
			}
			if (pieceToConnect.curvePoints.Count <= 1)
			{
				continue;
			}

			var prev = pieceToConnect.curvePoints[pieceToConnect.curvePoints.Count -2];
			var currPoint = pieceToConnect.curvePoints.Last();
			var rad = roadRadiusFromWidth(pieceToConnect.width);
			foreach (var i in Enumerable.Range(0, extendSteps))
			{
				var point = findRandomPlacedPoint(placedPoints, bounds, prev, currPoint, rad, rad, random, 0, 1);
				if (point == null)
				{
					var genPoint = findClosest(placedPoints, currPoint + prev.DirectionTo(currPoint) * 2 * rad, rad);
					if(genPoint != null)
					{
						point = genPoint.Value.position;
						pieceToConnect.centers.Add(point.Value);
						pieceToConnect.curvePoints.Add((point.Value + currPoint) /2);
						pieceToConnect.curvePoints.Add(point.Value);
					}
					break;
				}
				pieceToConnect.centers.Add(point.Value);
				pieceToConnect.curvePoints.Add((point.Value + currPoint) /2);
				pieceToConnect.curvePoints.Add(point.Value);

				prev = currPoint;
				currPoint = point.Value;
			}


		}


		return network;

	}
	private static GenPoint? findClosest(List<GenPoint> placedPoints, Vector3 to, float currRoadRad)
	{
		foreach (var other in placedPoints)
		{
			if (other.position.DistanceTo(to) < other.radius + currRoadRad)
			{
				return other;
			}
		}

		return null;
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