using System.Collections.Generic;
using Godot;

public class PointClusterizer
{
	public struct Cluster
	{
		public int id;
		public Vector3 center;
		public int numPoints;
		public int rapresentativeId;

		public void update(Vector3 point)
		{
			var sum = center * numPoints;
			numPoints += 1;
			center = sum / numPoints;
		}
	}

	public struct PointInfo
	{
		public int id;
		public Vector3 position;
	}
	private List<PointInfo> points;
	private List<Cluster> clusters;

	public float clusterSize = 5;
	public int maxClusters;
	private int maxPoints;

	public PointClusterizer(int maxClusters, int maxPoints, float clusterSize)
	{
		this.maxClusters = maxClusters;
		this.maxPoints = maxPoints;
		this.clusterSize = clusterSize;
		points = new List<PointInfo>(maxPoints);
		clusters = new List<Cluster>(maxClusters);
	}

	public void setPoints(IEnumerable<PointInfo> values)
	{
		points.Clear();
		foreach (var val in values)
		{
			if (points.Count >= maxPoints)
			{
				break;
			}
			points.Add(val);
		}

		update();
	}

	private void update()
	{
		clusters.Clear();
		foreach (var point in points)
		{
			var cluster = getClosestCluster(point);
			if (cluster != null)
			{
				cluster.Value.update(point.position);
			}
			else
			{
				if (clusters.Count < maxClusters)
				{
					clusters.Add(new Cluster
					{
						id = clusters.Count,
						center = point.position,
						rapresentativeId = point.id,
						numPoints = 1
					});
				}
			}
		}
	}

	public Cluster? getClusterById(int i)
	{
		if (i >= clusters.Count)
		{
			return null;
		}
		return clusters[i];
	}

	public Cluster? getClusterPerRapresentativeId(int id)
	{
		foreach (var cluster in clusters)
		{
			if(cluster.rapresentativeId == id)
			{
				return cluster;
			}
		}
		return null;
	}

	public IEnumerable<Cluster> getClusters()
	{
		foreach (var cluster in clusters)
		{
			yield return cluster;
		}
	}

	private Cluster? getClosestCluster(PointInfo point)
	{
		foreach (var cluster in clusters)
		{
			if (point.position.DistanceTo(cluster.center) < clusterSize)
			{
				return cluster;
			}
		}
		return null;
	}
}