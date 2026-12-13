using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public static class RoadNetworkGenerator
{
	
	public class RoadPiece
	{
		public List<int> centerIds = [];
		public List<Vector3> curvePoints = [];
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

	public struct RoadPoint
	{
		public int parentId = -1;
		public int id;
		public Vector3 position;
		public float radius;
		public float roadWidth;
		public bool isIntersection;

		public RoadPoint()
		{
		}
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

	public class GenerationResult
	{
		public RoadNetwork network;
		public List<RoadPoint> points;
		
	}

	public static GenerationResult generate(Random random, Vector3 startingPosition, Aabb bounds, float mainRoadWidth = 0.7f, float sideRoadWidth = 0.5f, int numOfSteps = 50)
	{

		var network = new RoadNetwork();
		var nodes = new Stack<int>();
		var placedPoints = new List<RoadPoint>();
		var pointsGraph = new Dictionary<int, List<int>>();

		var generationRes = new GenerationResult
		{
			network = network,
			points = placedPoints,
		};

		var startingPoint = new RoadPoint
		{
			id = 0,
			position = startingPosition,
			radius = roadRadiusFromWidth(mainRoadWidth),
			roadWidth = mainRoadWidth
		};

		placedPoints.Add(startingPoint);

		nodes.Push(0);

		var probOfBranching = 0.2f;

		var currStep = 0;
		while (nodes.Count > 0 && currStep < numOfSteps)
		{
			var currId = nodes.Pop();
			var currPointToExpand = placedPoints[currId];

			if (random.NextSingle() < probOfBranching)
			{
				var probOf3Branches = 0.1f;
				var numOfBranches = random.NextSingle() < probOf3Branches ? 3 : 2;

				Vector3? prevCenter = null;
				if (currPointToExpand.parentId != -1)
				{
				 	prevCenter = placedPoints[currPointToExpand.parentId].position;
				}

				var currRad = currPointToExpand.radius;
				var lastPoint = currPointToExpand.position;

				var intersectionPoint = findRandomPlacedPoint(placedPoints, bounds, prevCenter, lastPoint,  currRad, currRad, random);
				if (intersectionPoint == null)
				{
					continue;
				}

				var nextPointOnCurrRoad = findRandomPlacedPoint(placedPoints, bounds, lastPoint, intersectionPoint.Value, currRad, currRad, random);
				if (nextPointOnCurrRoad == null)
				{
					continue;					
				}

				var intersectionId = placedPoints.Count;
				placedPoints.Add(new RoadPoint
				{
					parentId = currId,
					id = intersectionId,
					position = intersectionPoint.Value,
					radius = currRad,
					roadWidth = currPointToExpand.roadWidth,
					isIntersection = true
				});

				var nextPointOnMainRoadId = placedPoints.Count;
				placedPoints.Add(new RoadPoint
				{
					parentId = intersectionId,
					id = nextPointOnMainRoadId,
					position = nextPointOnCurrRoad.Value,
					radius = currRad,
					roadWidth = currPointToExpand.roadWidth
				});
				addPointGraphConnection(pointsGraph, currId, intersectionId);				
				addPointGraphConnection(pointsGraph, intersectionId, nextPointOnMainRoadId);				
				nodes.Push(nextPointOnMainRoadId);

				foreach (var bIdx in Enumerable.Range(0, numOfBranches-1))
				{
					var sideRoadRad = roadRadiusFromWidth(sideRoadWidth);
					var nextPointOnSideRoad = findRandomPlacedPoint(placedPoints, bounds, null, intersectionPoint.Value, currRad, sideRoadRad, random);
					if (nextPointOnSideRoad != null)
					{
						var sideRoadId = placedPoints.Count;
						placedPoints.Add(new RoadPoint
						{
							parentId = intersectionId,
							id = sideRoadId,
							position = nextPointOnSideRoad.Value,
							radius = sideRoadRad,
							roadWidth = sideRoadWidth
						});
						addPointGraphConnection(pointsGraph, intersectionId, sideRoadId);				
						nodes.Push(sideRoadId);
					}
				}
			}
			else
			{
				Vector3? prevCenter = null;
				if (currPointToExpand.parentId != -1)
				{
					prevCenter = placedPoints[currPointToExpand.parentId].position;
				}

				var lastCenter = currPointToExpand.position;
				var currRad = currPointToExpand.radius;

				var nextPoint = findRandomPlacedPoint(placedPoints, bounds, prevCenter, lastCenter, currRad, currRad, random);
				if (nextPoint != null)
				{
					var nextId = placedPoints.Count;
					placedPoints.Add(new RoadPoint
					{
						parentId = currId,
						id = nextId,
						position = nextPoint.Value,
						radius = currRad,
						roadWidth = currPointToExpand.roadWidth,
					});

					addPointGraphConnection(pointsGraph, currId, nextId);

					nodes.Push(nextId);
				}
			}

			currStep += 1;
		}

		//add cycles
		var extendAttempts = 5;
		foreach (var id in Enumerable.Range(0, placedPoints.Count))
		{
			if (pointsGraph.ContainsKey(id))
			{
				continue;
			}

			var pointToExpand = placedPoints[id];
			// DebugDraw3D.DrawSphere(pointToExpand.position, pointToExpand.radius, Colors.Blue, 1000);
			var parentPoint = placedPoints[pointToExpand.parentId];
			var dir = parentPoint.position.DirectionTo(pointToExpand.position);

			var curr = pointToExpand.position;
			var currId = pointToExpand.id;
			var rad = pointToExpand.radius;
			var width = pointToExpand.roadWidth;
			foreach (var attempt in Enumerable.Range(0, extendAttempts))
			{
				var nextPoint = findRandomPlacedPoint(placedPoints, bounds, parentPoint.position, curr, rad, rad, random, 0, 1); 
				if (nextPoint != null)
				{
					var nextId = placedPoints.Count;
					placedPoints.Add(new RoadPoint
					{
						parentId = currId,
						id = nextId,
						position = nextPoint.Value,
						radius = rad,
						roadWidth = width,
					});
					addPointGraphConnection(pointsGraph, currId, nextId);
					curr = nextPoint.Value;
					// DebugDraw3D.DrawSphere(nextPoint.Value, rad * 2, Colors.AliceBlue, 1000);
					currId = nextId; 
					continue;
				}
				else
				{
					var closestPoint = findClosestInRadius(placedPoints, curr + dir * 2 * rad, 2*rad, currId);
					if (closestPoint != null)
					{
						// DebugDraw3D.DrawSphere(closestPoint.Value.position, rad * 1.5f, Colors.Red, 1000);
						if (closestPoint.Value.id == currId)
						{
							break;
						}
						var intersectionId = findOneStepAwayIntersection(pointsGraph, placedPoints, closestPoint.Value);
						var pointToconnectId = closestPoint.Value.id;
						if (intersectionId != null)
						{
							pointToconnectId = intersectionId.Value;
						}
						placedPoints[pointToconnectId] = placedPoints[pointToconnectId] with {isIntersection = true}; 
						addPointGraphConnection(pointsGraph, currId, pointToconnectId);

						placedPoints.Add(new RoadPoint
						{
							id = placedPoints.Count,
							position = (placedPoints[pointToconnectId].position + curr)/2,
							radius = pointToExpand.radius
							
						});
					}
					break;
				}
			}
		}

		var intersections = placedPoints.Where((x) => x.isIntersection).ToList();

		var intersectionIdToInfo = new Dictionary<int, RoadIntersection>();
		foreach (var intersection in intersections)
		{
			var intersectionInfo = new RoadIntersection{position = intersection.position, radius = intersection.radius};
			network.roadIntersections.Add(intersectionInfo);
			intersectionIdToInfo[intersection.id] = intersectionInfo;
		}

		foreach (var intersection in intersections)
		{
			if (!pointsGraph.ContainsKey(intersection.id))
			{
				continue;
			}
			foreach (var childId in pointsGraph[intersection.id])
			{
				var roadPiece = new RoadPiece
				{
					width = placedPoints[childId].roadWidth,
					debugColor = GenericUtils.Colors.GetRandomColor(random)
				};
				intersectionIdToInfo[intersection.id].roadJunctions.Add(new RoadJunction
				{
					roadPiece = roadPiece,
					isStart = true
				});
				var currId = childId;
				var pointLen = 0;
				while (++pointLen < 100)
				{
					var currPoint = placedPoints[currId];
					if (currPoint.isIntersection)
					{
						intersectionIdToInfo[currPoint.id].roadJunctions.Add(new RoadJunction
						{
							roadPiece = roadPiece,
							isStart = false
						});

						break;
					}

					roadPiece.centerIds.Add(currId);
					if (!pointsGraph.ContainsKey(currId))
					{
						break;
					}
					var nextId = pointsGraph[currId].First(); 
					currId = nextId;
				}
				network.roadPieces.Add(roadPiece);

			}
		}

		foreach (var roadPiece in network.roadPieces)
		{
			if (roadPiece.centerIds.Count ==0)
			{
				continue;	
			}
			var firstPoint = placedPoints[roadPiece.centerIds[0]];
			var parentPoint = placedPoints[firstPoint.parentId];
			roadPiece.curvePoints.Add((parentPoint.position + firstPoint.position)/2);

			foreach (var i in Enumerable.Range(0, roadPiece.centerIds.Count))
			{
				var id = roadPiece.centerIds[i];
				var point = placedPoints[id];
				roadPiece.curvePoints.Add(point.position);

				if ((i + 1) < roadPiece.centerIds.Count)
				{
					var next = placedPoints[roadPiece.centerIds[i + 1]];
					roadPiece.curvePoints.Add((point.position + next.position)/2);
				}
			}
			var lastPoint = placedPoints[roadPiece.centerIds.Last()];
			if (pointsGraph.ContainsKey(lastPoint.id))
			{
				var childId = pointsGraph[lastPoint.id].First();
				var childPoint = placedPoints[childId];
				roadPiece.curvePoints.Add((lastPoint.position + childPoint.position)/2);
			}
		}


		return generationRes;

	}

	private static int? findOneStepAwayIntersection(Dictionary<int, List<int>> pointsGraph, List<RoadPoint> placedPoints, RoadPoint from)
	{
		var parentId = from.parentId;
		if (parentId != -1)
		{
			if (placedPoints[parentId].isIntersection)
			{
				return parentId;
			}
		}

		if (!pointsGraph.ContainsKey(from.id))
		{
			return null;
		}

		foreach (var childId in pointsGraph[from.id])
		{
			if (placedPoints[childId].isIntersection)
			{
				return childId;
			}
		}

		return null;
	}

	private static void addPointGraphConnection(Dictionary<int, List<int>> pointsGraph, int currId, int nextId)
	{
		if (currId == nextId)
		{
			
		}
		if (!pointsGraph.TryGetValue(currId, out List<int> value))
		{
			value = [];
			pointsGraph[currId] = value;
		}
		value.Add(nextId);
	}

	private static RoadPoint? findClosestInRadius(List<RoadPoint> placedPoints, Vector3 to, float rad, int idToExclude)
	{
		var minDistance = float.PositiveInfinity;
		RoadPoint? closest = null;
		foreach (var other in placedPoints)
		{
			if (other.id == idToExclude)
			{
				continue;
			}
			var dist = other.position.DistanceTo(to); 
			if (dist < rad)
			{
				if (dist < minDistance)
				{
					minDistance = dist;
					closest = other;
				}
			}
		}

		return closest;
	}
	public static bool canPlacePoint(List<RoadPoint> placedPoints, Vector3 nextPoint, float radius)
	{
		foreach (var other in placedPoints)
		{
			if (other.position.DistanceTo(nextPoint) < other.radius + radius)
			{
				return false;
			}
		}

		return true;
	}

	private static Vector3? findRandomPlacedPoint(List<RoadPoint> placedPoints, Aabb bounds, Vector3? prev, Vector3 from, float fromRad, float toRad, 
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
			var dir = (from - prev.Value).Normalized();
			positions = SpawnUtilities2D.GetArcSpawnInfo(count, Vector2.Zero, dist*1.01f, new Vector2(dir.X, dir.Z), maxdegDeviation)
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