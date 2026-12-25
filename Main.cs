using Godot;
using HSM;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

public partial class Main : Node3D
{

	private String accelerateAction = "accell";
	private String decelerateAction = "decell";
	private String turnRight = "turnRight";
	private String turnLeft = "turnLeft";
	private String forwardAction = "forward";
	private String backAction = "back";
	private String leftAction = "left";
	private String rightAction = "right";
	private String handbrackeAction = "handbrake";
	private String brackeAction = "brake";
	private String getInVehicle = "getInVehicle";
	private String getOutOfVehicle = "getOutOfVehicle";
	public override void _Ready()
	{
		Engine.MaxFps = 60;

		_ = testRoadNetwork();

		// testCarMeshGeneration();
		// _ = testBananaMeshGenerationAsync();
		// _ = testCharacterMeshGenerationAsync();
	}

	public async Task testCharacterMeshGenerationAsync()
	{
		var characterRoot = new Node3D();
		AddChild(characterRoot);
		var parameters = new CharacterBuilder.HumanoidParameters();

		var characterBuilder = CharacterBuilder.buildHumanoid(characterRoot, parameters);

		createCharacterMeshes(characterBuilder);

		var camera = new Camera3D();
		AddChild(camera);
		camera.Position = Vector3.Back * 5;
		// camera.RotateX(-Mathf.Pi/2);

	}

	private static void createCharacterMeshes(CharacterBuilder characterBuilder)
	{
		var torsoInfo = characterBuilder.getInfo(characterBuilder.torsoId);
		var torsoMesh = CharacterMeshesGenerator.generateTorso(torsoInfo.bodyPart.size.Y, torsoInfo.bodyPart.size.X, torsoInfo.bodyPart.size.Z);
		torsoInfo.meshInstance.Mesh = torsoMesh;

		var hipInfo = characterBuilder.getInfo(characterBuilder.hipId);
		var hipMesh = CharacterMeshesGenerator.generateHip(hipInfo.bodyPart.size.Y, hipInfo.bodyPart.size.X, hipInfo.bodyPart.size.Z);
		hipInfo.meshInstance.Mesh = hipMesh;

		var neckInfo = characterBuilder.getInfo(characterBuilder.neckId);
		var neckMesh = CharacterMeshesGenerator.generateNeck(neckInfo.bodyPart.size.Y, neckInfo.bodyPart.size.X, neckInfo.bodyPart.size.Z);
		neckInfo.meshInstance.Mesh = neckMesh;

		var headInfo = characterBuilder.getInfo(characterBuilder.headId);
		var headMesh = CharacterMeshesGenerator.generateHead(headInfo.bodyPart.size.Y, headInfo.bodyPart.size.X, headInfo.bodyPart.size.Z);
		headInfo.meshInstance.Mesh = headMesh;

		var upperLegInfo = characterBuilder.getInfo(characterBuilder.upperRightLegId);
		var upperLegMesh = CharacterMeshesGenerator.generateLimb(upperLegInfo.bodyPart.size.Z, upperLegInfo.bodyPart.size.Y);
		upperLegInfo.meshInstance.Mesh = upperLegMesh;
		characterBuilder.getInfo(characterBuilder.upperLeftLegId).meshInstance.Mesh = upperLegMesh;

		var lowerLegInfo = characterBuilder.getInfo(characterBuilder.lowerRightLegId);
		var lowerLegMesh = CharacterMeshesGenerator.generateLimb(lowerLegInfo.bodyPart.size.Z, lowerLegInfo.bodyPart.size.Y);
		lowerLegInfo.meshInstance.Mesh = lowerLegMesh;
		characterBuilder.getInfo(characterBuilder.lowerLeftLegId).meshInstance.Mesh = lowerLegMesh;

		var upperArmInfo = characterBuilder.getInfo(characterBuilder.upperRightArmId);
		var upperArmMesh = CharacterMeshesGenerator.generateLimb(upperArmInfo.bodyPart.size.Z, upperArmInfo.bodyPart.size.Y);
		upperArmInfo.meshInstance.Mesh = upperArmMesh;
		characterBuilder.getInfo(characterBuilder.upperLeftArmId).meshInstance.Mesh = upperArmMesh;

		var lowerArmInfo = characterBuilder.getInfo(characterBuilder.lowerRightArmId);
		var lowerArmMesh = CharacterMeshesGenerator.generateLimb(lowerArmInfo.bodyPart.size.Z, lowerArmInfo.bodyPart.size.Y);
		lowerArmInfo.meshInstance.Mesh = lowerArmMesh;
		characterBuilder.getInfo(characterBuilder.lowerLeftArmId).meshInstance.Mesh = lowerArmMesh;
	}


	public async Task testBananaMeshGenerationAsync()
	{
		var testTexture = await CheckerBoardTextureGenerator.generateAsync(this, new Vector2I(512, 512), Colors.Black, Colors.LightGray);
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		var curve3D = createCurve([Vector3.Zero, Vector3.Forward, Vector3.Forward + Vector3.Left + Vector3.Forward/2]);

		var width = 0.3f;
		var points = 5;
		var profile = new MeshGenerationUtils.ExtrudeShape
		{
			verts = [Vector2.Left * width, Vector2.Down * width, Vector2.Right* width, Vector2.Up* width, Vector2.Left * width],	
			normals = [Vector2.Left, Vector2.Up, Vector2.Right, Vector2.Down, Vector2.Left],	
			us = Enumerable.Range(0, points).Select((i) => i /((float)points-1)).ToList(),
			lines = [0, 1, 1, 2, 2, 3, 3, 4]	
		};
		var extrudeTransforms = GenericUtils.CurveUtils.sampleCurveTransformsTessellateEvenLength(curve3D);
		// foreach (var transform in extrudeTransforms)
		// {
		// 	DebugDraw3D.DrawGizmo(transform, null, false, 1000);
		// }
		var circleProfile = MeshGenerationUtils.ExtrudeShape.createCircle(5, width);

		var profileCurveX = new Curve();
		profileCurveX.AddPoint(new Vector2(0, 0.1f));
		profileCurveX.AddPoint(new Vector2(0.5f, 0.6f));
		profileCurveX.AddPoint(new Vector2(0.7f, 0.7f));
		profileCurveX.AddPoint(new Vector2(1f, 0.1f));

		var profileCurveY = new Curve();
		profileCurveY.AddPoint(new Vector2(0, 0.1f));
		profileCurveY.AddPoint(new Vector2(0.5f, 0.5f));
		profileCurveY.AddPoint(new Vector2(1f, 0.1f));

		var profileScaleX = new List<float>();
		var profileScaleY = new List<float>();
		foreach (var i in Enumerable.Range(0, extrudeTransforms.Count))
		{
			
			var pointX = profileCurveX.SampleBaked(i/((float)extrudeTransforms.Count));
			var pointY = profileCurveY.SampleBaked(i/((float)extrudeTransforms.Count));
			profileScaleX.Add(pointX);
			profileScaleY.Add(pointY);
		}

		var colorGradient = new Gradient();
		var topColor = Colors.Brown;
		var middleColor = Colors.YellowGreen;
		var bottomColor = Colors.Black;
		colorGradient.SetColor(0, topColor);
		colorGradient.SetColor(1, bottomColor);
		colorGradient.AddPoint(0.15f, middleColor);
		colorGradient.AddPoint(0.9f, middleColor);
		var colorsAlongPath = new List<Color>();
		foreach (var i in Enumerable.Range(0, extrudeTransforms.Count))
		{
			var col = colorGradient.Sample(i/((float)extrudeTransforms.Count));
			colorsAlongPath.Add(col);
		}

		var mesh = MeshGenerationUtils.generateExtrudedMeshWithProfile(circleProfile, extrudeTransforms, profileScaleX, profileScaleY, colorsAlongPath);

		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = mesh;
		var mat = new StandardMaterial3D{AlbedoTexture = testTexture, CullMode = BaseMaterial3D.CullModeEnum.Disabled};
		var matVcol = new StandardMaterial3D{VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled};
		meshInstance.MaterialOverride = matVcol;
		AddChild(meshInstance);

		var camera = new Camera3D();
		AddChild(camera);
		camera.Position = Vector3.Up * 2;
		camera.RotateX(-Mathf.Pi/2);

		// var testMI = new MeshInstance3D();
		// testMI.Mesh = new QuadMesh{Orientation = PlaneMesh.OrientationEnum.Y};
		// testMI.MaterialOverride = mat;
		// AddChild(testMI);

	}

	private void testCarMeshGeneration()
	{
		var carParams = new CarBuilder.CarGenerationParameters();
		var (node, coll) = CarBuilder.generate(carParams);
		AddChild(node);
		AddChild(coll);
		var camera = new Camera3D();
		AddChild(camera);
		camera.Position = new Vector3(carParams.width * 2, carParams.height * 2, carParams.length*2);
		camera.LookAt(Vector3.Zero);
	}

	private void addInputActions()
	{

		InputMap.AddAction(forwardAction);
		InputMap.AddAction(backAction);
		InputMap.AddAction(leftAction);
		InputMap.AddAction(rightAction);

		InputMap.AddAction(accelerateAction);
		InputMap.AddAction(decelerateAction);

		InputMap.AddAction(turnRight);
		InputMap.AddAction(turnLeft);

		InputMap.AddAction(handbrackeAction);
		InputMap.AddAction(brackeAction);

		InputMap.AddAction(getInVehicle);
		InputMap.AddAction(getOutOfVehicle);

		var evW = new InputEventKey();
		evW.Keycode = Key.W;
		InputMap.ActionAddEvent(forwardAction, evW);
		var evA = new InputEventKey();
		evA.Keycode = Key.A;
		InputMap.ActionAddEvent(leftAction, evA);
		var evS = new InputEventKey();
		evS.Keycode = Key.S;
		InputMap.ActionAddEvent(backAction, evS);
		var evD = new InputEventKey();
		evD.Keycode = Key.D;
		var evSpace = new InputEventKey();
		evSpace.Keycode = Key.Space;

		var evShift = new InputEventKey();
		evShift.Keycode = Key.Shift;

		var evF = new InputEventKey();
		evF.Keycode = Key.F;

		InputMap.ActionAddEvent(rightAction, evD);

		InputMap.ActionAddEvent(accelerateAction, evW);
		InputMap.ActionAddEvent(decelerateAction, evS);

		InputMap.ActionAddEvent(turnLeft, evA);
		InputMap.ActionAddEvent(turnRight, evD);

		InputMap.ActionAddEvent(handbrackeAction, evShift);
		InputMap.ActionAddEvent(brackeAction, evSpace);

		InputMap.ActionAddEvent(getInVehicle, evF);
		InputMap.ActionAddEvent(getOutOfVehicle, evF);
	}


	private static float roadWidthMain = 20f;
	private static float roadWidth = 20f;

	private static float pointsPerUnitLength = 0.5f;


	private Color asphaltColor = Colors.Gray;
	private Color carColor = Colors.LightGray;
	private Color characterColor = Colors.LightGray;
	private Color lineColor = Colors.Yellow;
	private StandardMaterial3D roadMaterial;
	private StandardMaterial3D intersectionMaterial;
	private StandardMaterial3D carMaterial;

	private Camera3D topDownCamera;
	private Camera3D playerFollowCamera;

	private FollowCameraController playerCameraController;

	private CarScene playerCarScene;

	private List<CarScene> carScenes = [];
	private List<CharacterScene> characters = [];

	private uint staticLayer = 0b1;
	private uint characterLayer = 0b10;
	private uint rbLayer = 0b100;
	private uint interactableLayer = 0b1000;

	public struct RoadWaypoint
	{
		public int id;
		public Vector3 position;	
		public Vector3 direction;	
	}

	public List<RoadWaypoint> roadWaypoints = [];
	public Dictionary<int, List<int>> roadWaypointsGraph = [];

	public int addRoadWaypoint(Vector3 position, Vector3 direction)
	{
		var id = roadWaypoints.Count;
		if (id == 32)
		{
			
		}
		roadWaypoints.Add(new RoadWaypoint
		{
			id = id,
			position = position,
			direction = direction
		});
		return id;
	}

	public void connectWaypoints(int from, int to)
	{
		if (!roadWaypointsGraph.TryGetValue(from, out List<int> value))
		{
			value = [];

			roadWaypointsGraph[from] = value;
		}

		value.Add(to);
	}


	private IEnumerable<RoadWaypoint> findWaypointsInRadius(Vector3 to, float rad=0.1f)
	{
		foreach (var point in roadWaypoints)
		{
			var dist = point.position.DistanceTo(to); 
			if (dist < rad)
			{
				yield return point;
			}
		}
	}

	private PhysicsDirectSpaceState3D spaceState3D;

	private List<GeneratedCarInfo> generatedCarInfos = [];

	private class GeneratedCarInfo
	{
		public CarScene.CarParameters carParameters;
		public CarBuilder.CarGenerationParameters carGenerationParameters;
		public Node3D scene;
		public CollisionShape3D shape;
		public CarScene.WheelParameters frontWheelParameters;
		public CarScene.WheelParameters backWheelParameters;
	}

	private void generateRandomCarInfo(Random random)
	{
		var maxsizeVariationPerc = 0.5f; 
		var minsizeVariationPerc = -0.5f;

		var maxWheelRadVariationPerc = 0.5f; 
		var minWheelRadVariationPerc = -0.5f;

		var carParameters = new CarScene.CarParameters();
		
		carParameters.height *= 1 + GenericUtils.RandomUtils.range(random, minsizeVariationPerc, maxsizeVariationPerc);
		carParameters.length *= 1 + GenericUtils.RandomUtils.range(random, minsizeVariationPerc, maxsizeVariationPerc);
		carParameters.width *= 1 + GenericUtils.RandomUtils.range(random, minsizeVariationPerc, maxsizeVariationPerc);

		var frontWheelParameters = new CarScene.WheelParameters().createDefaultGripCurveFrontWheels();
		frontWheelParameters.wheelRadius *= 1 + GenericUtils.RandomUtils.range(random, minWheelRadVariationPerc, maxWheelRadVariationPerc);
		var backWheelParameters = new CarScene.WheelParameters().createDefaultGripCurveBackWheels();
		backWheelParameters.wheelRadius *= 1 + GenericUtils.RandomUtils.range(random, minWheelRadVariationPerc, maxWheelRadVariationPerc);

		var meshParams = new CarBuilder.CarGenerationParameters();
		meshParams.height = carParameters.height;
		meshParams.length = carParameters.length;
		meshParams.width = carParameters.width;

		carParameters.frontWheelsWidthPercOffset = 0.9f;
		carParameters.backWheelsWidthPercOffset = 0.9f;

		carParameters.frontWheelsLenOffset = meshParams.middleLPerc * meshParams.length/2 + meshParams.frontLPerc * meshParams.length/2;
		carParameters.backWheelsLenOffset = meshParams.middleLPerc * meshParams.length/2 + meshParams.backLPerc * meshParams.length/2;

		var (carMeshNode, carCollisionShape) = CarBuilder.generate(meshParams);


		var info = new GeneratedCarInfo
		{
			carParameters = carParameters,
			carGenerationParameters = meshParams,
			scene = carMeshNode,
			shape = carCollisionShape,
			frontWheelParameters = frontWheelParameters,
			backWheelParameters = backWheelParameters
		};

		generatedCarInfos.Add(info);
	}

	public float sampleRate = 44100; 
	public class GeneratedSoundClipPlayer
	{
		public SoundGeneration.SoundClipInfo clip;
		private AudioStreamGeneratorPlayback playback;
		private AudioStreamPlayer3D audioStreamPlayer;
		private bool isPlaying;
		private bool isLooping;
		public GeneratedSoundClipPlayer(SoundGeneration.SoundClipInfo clip, AudioStreamPlayer3D audioStreamPlayer, AudioStreamGeneratorPlayback playback)
		{
			this.clip = clip;
			this.playback = playback;
			this.audioStreamPlayer = audioStreamPlayer;
		}

		public void setLooping(bool val)
		{
			isLooping = val;
		}

		public bool getIsPlaying()
		{
			return isPlaying;
		}

		public void setPosition(Vector3 pos)
		{
			audioStreamPlayer.GlobalPosition = pos;
		}
		public void setPitchScale(float pitchScale)
		{
			audioStreamPlayer.PitchScale = pitchScale;
		}
		public void setVolume(float volume)
		{
			audioStreamPlayer.VolumeDb = volume;
		}

		public void play()
		{
			if(isPlaying)
			{
				return;
			}
			isPlaying = true;
			currentBuffIdx = 0;
		}

		public void stop()
		{
			isPlaying = false;
			currentBuffIdx = 0;
		}

		public int currentBuffIdx = 0;
		public void process()
		{
			if (!isPlaying)
			{
				return;
			}

			int framesAvailable = playback.GetFramesAvailable();
			if (framesAvailable == 0)
			{
				return;
			}
			var framesToPush = Mathf.Min(clip.buffer.Length - currentBuffIdx, framesAvailable);
			playback.PushBuffer(clip.buffer.AsSpan().Slice(currentBuffIdx, framesToPush));
			currentBuffIdx += framesToPush;
			if (currentBuffIdx >= clip.buffer.Length)
			{
				if (isLooping)
				{
					currentBuffIdx = 0;
				}
				else
				{
					isPlaying = false;
					currentBuffIdx = 0;
				}
			}
		}
	}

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

	private PointClusterizer carPointClusterizer;

	public class SpatialAudioManager
	{
		private Dictionary<int, List<GeneratedSoundClipPlayer>> channelToClipPlayers = [];

		private Node3D parent;
		private double sampleRate;
		public SpatialAudioManager(Node3D parent, double sampleRate)
		{
			this.parent = parent;
			this.sampleRate = sampleRate;
		}

		public GeneratedSoundClipPlayer getClipPlayer(int channel, int id)
		{
			if (!channelToClipPlayers.TryGetValue(channel, out List<GeneratedSoundClipPlayer> value))
			{
				return null;
			}
			if (id >= value.Count )
			{
				return null;
			}
			return value[id];
		}

		private int currId = 0;
		public int addClip(SoundGeneration.SoundClipInfo clipInfo, int maxVoices)
		{
			var id = currId;
			channelToClipPlayers[id] = new List<GeneratedSoundClipPlayer>();
			foreach (var i in Enumerable.Range(0, maxVoices))
			{
				var (player, playback) = addAudioStreamPlayer3D(parent, sampleRate, clipInfo.duration);
				var clipPlayer = new GeneratedSoundClipPlayer(clipInfo, player, playback);
				channelToClipPlayers[id].Add(clipPlayer);
				currId += 1;
			}
			return id;
		}
		private static (AudioStreamPlayer3D, AudioStreamGeneratorPlayback) addAudioStreamPlayer3D(Node3D parent, double sampleRate, double generatorDuration)
		{
			var player = new AudioStreamPlayer3D();
			parent.AddChild(player);
			var generator = new AudioStreamGenerator();
			generator.MixRate = (float)sampleRate;
			generator.BufferLength = (float)generatorDuration;

			player.Stream = generator;

			player.Play();
			var playback = (AudioStreamGeneratorPlayback)player.GetStreamPlayback();
			return (player, playback);
		}

		public void addSource(int channel)
		{

		}

		public void process()
		{
			foreach (var (id, players) in channelToClipPlayers)
			{
				foreach (var player in players)
				{
					player.process();
				}
			}
		}
	}

	private SpatialAudioManager spatialAudioManager;
	private int maxChannelsVoices = 5;

	private int  explosionChid;
	private int  engineChid;
	private int  skidChid;
	private void setupExplosionsSfx()
	{
		var explosionDuration = 0.5f;
		var explosionSoundClip = SoundGeneration.generateExplosionSoundClip(sampleRate, explosionDuration);
		explosionChid = spatialAudioManager.addClip(explosionSoundClip, maxChannelsVoices);
	}
	private void setupEngineSfx()
	{
		var engineSoundClip = SoundGeneration.generateEngineSoundClip(sampleRate);
		engineChid = spatialAudioManager.addClip(engineSoundClip, maxChannelsVoices);
	}
	private void setupSkidSfx()
	{
		var skidSoundClip = SoundGeneration.generateSkidSoundClip(sampleRate);
		skidChid = spatialAudioManager.addClip(skidSoundClip, maxChannelsVoices);
	}

	private void playExplosionSfxAt(int id, Vector3 position, float intensity)
	{

		PointClusterizer.Cluster? cluster = carPointClusterizer.getClusterPerRapresentativeId(id);
		if (cluster == null)
		{
			return;
		}
		var clusterId = cluster.Value.id;
		var clipPlayer = spatialAudioManager.getClipPlayer(explosionChid, clusterId);
		clipPlayer.setPosition(position);
		clipPlayer.setPitchScale(Mathf.Lerp(1, 0.5f, intensity));
		clipPlayer.setVolume(Mathf.Lerp(-12, 0, intensity));

		if(id == playerCarScene.id)
		{
			GD.Print($"attempt play collSfx intensity : {intensity}, at cluster : {clusterId}, clipPlayer isPlaying {clipPlayer.getIsPlaying()}");
		}
		clipPlayer.play();

	}

	private int currCarId = 0;
	private async Task testRoadNetwork()
	{
		var enviroment = new Godot.Environment();
		enviroment.SsaoEnabled = true;
		var worldEnviroment = new Godot.WorldEnvironment();
		worldEnviroment.Environment = enviroment;
		AddChild(worldEnviroment);
		spaceState3D = GetWorld3D().DirectSpaceState;

		var soundClusterSize = 5; 
		var maxPoints = 20;
		carPointClusterizer = new PointClusterizer(maxChannelsVoices, maxPoints, soundClusterSize);
		
		spatialAudioManager = new SpatialAudioManager(this, sampleRate);

		setupExplosionsSfx();
		setupEngineSfx();
		setupSkidSfx();

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		addInputActions();

		var roadTexture = await RoadTextureGenerator.generateAsync(this, asphaltColor, lineColor, new Vector2I(512, 512), linePerc: 0.02f, lineOffsetPerc: 0.02f);
		roadMaterial = new StandardMaterial3D();
		roadMaterial.AlbedoTexture = roadTexture;

		intersectionMaterial = new StandardMaterial3D();
		intersectionMaterial.AlbedoColor = asphaltColor;

		carMaterial = new StandardMaterial3D();
		carMaterial.AlbedoColor = carColor;

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		topDownCamera = new Camera3D();

		AddChild(topDownCamera);
		topDownCamera.Basis = Basis.Identity.Rotated(Vector3.Right, Mathf.DegToRad(-90));

		// test4wayJunction();

		// addTestRoad ([new Vector3(-2, 0, 0), new Vector3(-1, 0, 0)]);

		var seed = 1532414109;
		// seed = System.Environment.TickCount;

		GD.Print(seed);
		var random = new Random(seed);

		var networkSize = 1000;
		var networkBounds = new Aabb(new Vector3(-networkSize / 2, -0.5f, -networkSize / 2), new Vector3(networkSize, 1, networkSize));

		var startingPosition = new Vector3(networkBounds.Position.X, 0, networkBounds.Position.Z) + new Vector3(10, 0, 10) * 10;

		startingPosition = Vector3.Zero;
		var res = RoadNetworkGenerator.generate(random,

			startingPosition
			, networkBounds, roadWidthMain, roadWidthMain * 0.85f, 500);

		var network = res.network;

		GD.Print($"Road pieces: {network.roadPieces.Count}");
		GD.Print($"Road intersections: {network.roadIntersections.Count}");

		var roadPieceToCurve = new Dictionary<RoadNetworkGenerator.RoadPiece, Curve3D>();

		foreach (var piece in network.roadPieces)
		{
			// DebugDraw3D.DrawPointPath(piece.curvePoints.ToArray(), 
			// 	DebugDraw3D.PointType.TypeSphere, 
			// 	RoadNetworkGenerator.roadRadiusFromWidth(piece.width) * 0.1f, piece.debugColor, piece.debugColor, 1000);

			var (curve, mesh) = addTestRoad(piece.curvePoints, piece.width);
			roadPieceToCurve[piece] = curve;
		}

		foreach (var intersection in network.roadIntersections)
		{
			// DebugDraw3D.DrawSphere(intersection.position, intersection.radius * 0.1f, Colors.RebeccaPurple, 1000);

			var intersectionInfo = new RoadBuilder.Intersection();
			foreach (var junc in intersection.roadJunctions)
			{
				var off = junc.isStart ? RoadBuilder.Junction.Offset.Start : RoadBuilder.Junction.Offset.End;
				intersectionInfo.addJunction(roadPieceToCurve[junc.roadPiece], off, junc.roadPiece.width);
			}
			addIntersection(intersectionInfo);

		}

		var watch = new Stopwatch();
		watch.Reset();
		watch.Start();
		buildRoadWaypointNetwork(network, roadPieceToCurve);
		watch.Stop();
		GD.Print($"Time To build waypoint network : {watch.Elapsed.TotalSeconds}");

		var offs = Vector3.Up * 0.5f;
		foreach (var (id, neigh) in roadWaypointsGraph)
		{
			foreach (var n in neigh)
			{
				DebugDraw3D.DrawArrow(roadWaypoints[id].position, roadWaypoints[n].position, Colors.Red, 0.1f, true, 1000);
			}
		}

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		foreach (var child in GenericUtils.NodeUtilities.FindChildren(this, (x) => x is MeshInstance3D))
		{
			var meshInstance = child as MeshInstance3D;
			meshInstance.CreateTrimeshCollision();
		}

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		var groundPlane = new MeshInstance3D();
		groundPlane.Position = Vector3.Down * 0.05f;
		groundPlane.Mesh = new PlaneMesh
		{
			Orientation = PlaneMesh.OrientationEnum.Y,
			Size = new Vector2(networkSize, networkSize),
			SubdivideDepth = networkSize / 10,
			SubdivideWidth = networkSize / 10
		};

		AddChild(groundPlane);
		groundPlane.CreateTrimeshCollision();

		var obstacleHeight = 12;

		var obstacleRadius = 4;
		var maxObstacleX = 80;
		var maxObstacleZ = 80;

		var startPos = new Vector3(-(int)networkBounds.Size.X / 2, 0, -(int)networkBounds.Size.Z / 2);
		var obsCount = 0;
		var transforms = new List<Transform3D>();
		watch.Reset();
		watch.Start();
		foreach (var x in Enumerable.Range(0, maxObstacleX))
		{
			foreach (var z in Enumerable.Range(0, maxObstacleZ))
			{
				var testPos = startPos + new Vector3(x, 0, z) * networkBounds.Size / maxObstacleX;
				var testRadius = obstacleRadius * 2;
				if (RoadNetworkGenerator.canPlacePoint(res.points, testPos, testRadius))
				{
					var finalPos = testPos + MathUtils.Functions.RandomDirectionXZ(random) * random.NextSingle() * testRadius;
					transforms.Add(new Transform3D(Basis.Identity.Rotated(Vector3.Up, random.NextSingle() * 2 * Mathf.Pi), finalPos));
					obsCount += 1;
				}
			}
		}
		watch.Stop();

		GD.Print($"Time To create obstacle transforms: {watch.Elapsed.TotalSeconds}");
		watch.Reset();
		watch.Start();
		foreach (var transform in transforms)
		{
			createObstacle(transform, obstacleRadius, obstacleHeight);
		}
		watch.Stop();
		GD.Print($"Time To place obstacles: {watch.Elapsed.TotalSeconds}");
		GD.Print($"Obstacle Count : {obsCount}");

		// var ramp = GenericUtils.MeshGeneration.generateRamp(new Vector3I(7, 6, 3));
		// var rampMesh = new MeshInstance3D();
		// rampMesh.Mesh = ramp;
		// AddChild(rampMesh);

		// rampMesh.Position = Vector3.Zero + Vector3.Forward * 10 - Vector3.Up;
		// rampMesh.RotateY(Mathf.DegToRad(90));
		// rampMesh.MaterialOverride = carMaterial;
		// rampMesh.CreateConvexCollision();



		var allMapCamera = new Camera3D();
		AddChild(allMapCamera);

		allMapCamera.Translate(Vector3.Up * networkSize * 0.8f);
		allMapCamera.RotateX(-Mathf.DegToRad(90));

		var carParameters = new CarScene.CarParameters();
		var frontWheelParameters = new CarScene.WheelParameters().createDefaultGripCurveFrontWheels();
		var backWheelParameters = new CarScene.WheelParameters().createDefaultGripCurveBackWheels();

		var carGenerationParams = new CarBuilder.CarGenerationParameters();
		carGenerationParams.height = carParameters.height;
		carGenerationParams.length = carParameters.length;
		carGenerationParams.width = carParameters.width;

		carParameters.frontWheelsWidthPercOffset = 0.9f;
		carParameters.backWheelsWidthPercOffset = 0.9f;

		carParameters.frontWheelsLenOffset = carGenerationParams.middleLPerc * carGenerationParams.length / 2 + carGenerationParams.frontLPerc * carGenerationParams.length / 2;
		carParameters.backWheelsLenOffset = carGenerationParams.middleLPerc * carGenerationParams.length / 2 + carGenerationParams.backLPerc * carGenerationParams.length / 2;

		var (carMeshNode, carCollisionShape) = CarBuilder.generate(carGenerationParams);

		var playerCarTransform = new Transform3D(Basis.Identity.Rotated(Vector3.Up, Mathf.DegToRad(180)), network.roadIntersections.First().position + Vector3.Up);
		playerCarScene = new CarScene(currCarId, this,
			carMeshNode, carCollisionShape,
			carGenerationParams,
			playerCarTransform,
			carParameters, frontWheelParameters, backWheelParameters, staticLayer, rbLayer, interactableLayer);
		currCarId += 1;
		playerCarScene.OnCharacterBodyCollided += applyImpactVelocityToCharacterScene;
		playerCarScene.OnStaticBodyCollided += onCarStaticBodyImpact;

		carScenes.Add(playerCarScene);

		foreach (var child in GenericUtils.NodeUtilities.FindChildren(playerCarScene, (x) => x is MeshInstance3D))
		{
			(child as MeshInstance3D).MaterialOverride = carMaterial;
		}

		var numOfAiCarToSpawn = 20;
		var maxSpawnRange = 200;
		var playerCarVisibilityRange = 70;

		carAiSpawner = new CarAiSpawner(numOfAiCarToSpawn, maxSpawnRange, playerCarVisibilityRange, random,
			getPlayerPosition: () => playerCharacter.GlobalPosition,

			getPossibleSpawnTransforms: (pos, range) =>
			{
				return findWaypointsInRadius(pos, range).Select((w) => new Transform3D(Basis.LookingAt(-w.direction, Vector3.Up), w.position + Vector3.Up * carParameters.height / 2));
			},
			spawnCar: (t) =>
			{

				var randomCarInfo = GenericUtils.RandomUtils.PickRandom(random, generatedCarInfos);
				return spawnAiCar(t, randomCarInfo.scene, randomCarInfo.shape, random, 
					randomCarInfo.carParameters, randomCarInfo.carGenerationParameters, 
					randomCarInfo.frontWheelParameters, randomCarInfo.backWheelParameters);
			},
			despawnCar: (c) =>
			{
				var sceneIdx = carScenes.FindIndex((x) => x == c);
				var scene = carScenes[sceneIdx];
				carScenes.RemoveAt(sceneIdx);
				aiControllers.RemoveAll((x) => x.carScene == scene);
				scene.QueueFree();
			}
		);

		var numOfRandomCar = 20;
		foreach (var i in Enumerable.Range(0, numOfRandomCar))
		{
			generateRandomCarInfo(random);
		}

		// carCameraController = new CarCameraController(testAiCar);


		playerCameraController = new FollowCameraController(playerCarScene);

		playerFollowCamera = playerCameraController.camera;
		playerFollowCamera.MakeCurrent();
		processAi = true;
		// allMapCamera.MakeCurrent();
		// topDownCamera.MakeCurrent();


		var playerCharacterTransform = playerCarTransform.Translated(Vector3.Left * 5);

		var playerCharacterParameters = new CharacterScene.CharacterParameters();
		playerCharacter = new CharacterScene(this, playerCharacterTransform, characterColor, playerCharacterParameters, staticLayer , rbLayer, characterLayer);
		characters.Add(playerCharacter);
		createCharacterMeshes(playerCharacter.characterBuilder);

		var testCharacterTransform = playerCarTransform.Translated(Vector3.Forward * 5);
		var testCharacter = new CharacterScene(this, testCharacterTransform, characterColor, playerCharacterParameters, staticLayer , rbLayer, characterLayer);
		characters.Add(testCharacter);

		setupModeHsm();
	}

	private CarScene findClosestCar(Vector3 position, float radius = 2.0f)
	{
		var res = PhysicsUtils.Queries.CollectAreasInRadius3D(spaceState3D, position, interactableLayer, radius);
		if (res.Count == 0)
		{
			return null;
		}
		return res.Select((x) => x.GetParent() as CarScene).OrderBy((x) => x.GlobalPosition.DistanceTo(position)).First();
	}

	private void setupModeHsm()
	{
		var mountVehicle = new Event("Mount");
		var disMountVehicle = new Event("DisMount");

		var onFootState = new AtomicState("On Foot", new StateCallbacks
		{
			onEnterAction = () =>
			{
				playerCameraController.setTarget(playerCharacter);	
			},
			onProcessAction = (delta) =>
			{
				var desiredDirection2d = Input.GetVector(leftAction, rightAction, forwardAction, backAction);
				var desiredDirection3d = playerFollowCamera.Basis.X * desiredDirection2d.X + (playerFollowCamera.Basis.Z * new Vector3(1, 0, 1)).Normalized() * desiredDirection2d.Y;
				playerCharacter.setDesiredMovementDirection(desiredDirection3d);
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(unhandledInputEvent))
				{
					if (lastUnhandledIput.IsActionPressed(getInVehicle))
					{
						var closestCar = findClosestCar(playerCharacter.GlobalPosition);
						if (closestCar == null)
						{
							return;
						}
						aiControllers.RemoveAll((x) => x.carScene == closestCar);
						playerCarScene = closestCar;
						var poseInfo = new CharacterScene.VehiclePoseInformation
						{
							hipLocalTransform = playerCarScene.getDriverLocalHipTransform(),
							lfootLocalPosition = playerCarScene.getDriverLocalLFootPos(),
							rfootLocalPosition = playerCarScene.getDriverLocalRFootPos(),
							lHandLocalPosition = playerCarScene.getDriverLocalLHandPos(),
							rHandLocalPosition = playerCarScene.getDriverLocalRHandPos(),
						};
						playerCharacter.setInVehicle(playerCarScene, poseInfo);
						playerModeHsm.handleEvent(mountVehicle);
					} 
				}
			}
		});

		var inVehicleState = new AtomicState("InVehicle", new StateCallbacks
		{
			onEnterAction = () =>
			{
				playerCameraController.setTarget(playerCarScene);	
			},
			onProcessAction = (delta) =>
			{
				var carAccellInput = Input.GetAxis(decelerateAction, accelerateAction);
				var turnInput = Input.GetAxis(turnRight, turnLeft);
				playerCarScene.setMotorInput(carAccellInput);
				playerCarScene.setTurnInput(turnInput);
				playerCarScene.setHandBrake(Input.IsActionPressed(handbrackeAction));
				playerCarScene.setBrake(Input.IsActionPressed(brackeAction));
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(unhandledInputEvent))
				{
					if (lastUnhandledIput.IsActionPressed(getOutOfVehicle))
					{
						playerCharacter.setOutOfVehicle(playerCarScene.getDismountTransform());
						playerModeHsm.handleEvent(disMountVehicle);	
					} 
				}
			}
		});

		playerModeHsm = new CompoundState("Player Mode", [onFootState, inVehicleState], new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				carPointClusterizer.setPoints(carScenes.Select((x) => new PointClusterizer.PointInfo
				{
					position = x.GlobalPosition,
					id = x.id 
				}).OrderBy((x) => x.position.DistanceSquaredTo(playerCharacter.GlobalPosition)));
				
				foreach (var clusterId in Enumerable.Range(0, carPointClusterizer.maxClusters))
				{
					var engineClipPlayer = spatialAudioManager.getClipPlayer(engineChid, clusterId);
					var skidClipPlayer = spatialAudioManager.getClipPlayer(skidChid, clusterId);
					var cluster = carPointClusterizer.getClusterById(clusterId);
					if (cluster == null)
					{
						engineClipPlayer.stop();
						skidClipPlayer.stop();
						continue;
					}
					DebugDraw2D.SetText($"Cluster {cluster.Value.id}", cluster.Value.rapresentativeId.ToString());
					engineClipPlayer.setLooping(true);
					skidClipPlayer.setLooping(true);
					engineClipPlayer.play();
					skidClipPlayer.play();

					DebugDraw3D.DrawSphere(cluster.Value.center, carPointClusterizer.clusterSize);
					var carScene = carScenes.First((x) => x.id == cluster.Value.rapresentativeId);
					engineClipPlayer.setPosition(carScene.GlobalPosition);
					engineClipPlayer.setPitchScale(Mathf.Lerp(1, 3, Mathf.Clamp(carScene.getCurrentMotorInput(), 0, 1)));

					skidClipPlayer.setPosition(carScene.GlobalPosition);
					skidClipPlayer.setVolume(Mathf.Lerp(0, -48, carScene.getIsSlipping() ? 0 : 1));
					skidClipPlayer.setPitchScale(Mathf.Lerp(0.7f, 1, Mathf.Clamp(Mathf.Abs(carScene.getSpeed())/maxCollisionVelocity, 0, 1)));
				}
				DebugDraw2D.SetText("Car id", playerCarScene.id.ToString());

				spatialAudioManager.process();
			}
		})
			.addTransition(onFootState.getId(), inVehicleState.getId(), mountVehicle)
			.addTransition(inVehicleState.getId(), onFootState.getId(), disMountVehicle);
		playerModeHsm.enterInitial();
	}


	private CompoundState playerModeHsm;

	private CharacterScene playerCharacter; 
	private CarAiSpawner carAiSpawner;

	private void applyImpactVelocityToCharacterScene(int id, CharacterBody3D characterBody, Vector3 velocity)
	{
		(characterBody.GetParent() as CharacterScene).setRbImpact(velocity);
	}

	private float maxCollisionVelocity = 20;
	private void onCarStaticBodyImpact(int carId, Node3D body, Vector3 position, Vector3 velocity)
	{
		playExplosionSfxAt(carId, position, Mathf.Clamp(velocity.Length()/maxCollisionVelocity, 0, 1));
	}

	private CarScene spawnAiCar(
		Transform3D aiCarTransform,
		Node3D bodyScene,
		CollisionShape3D collision, 

		Random random,
		CarScene.CarParameters carParameters, 
		CarBuilder.CarGenerationParameters carGenerationParameters, 
		CarScene.WheelParameters frontWheelParameters, 
		CarScene.WheelParameters backWheelParameters)
	{
		var aiCar = new CarScene(currCarId, this, 
			bodyScene, collision, carGenerationParameters,
			aiCarTransform,
			carParameters, frontWheelParameters, backWheelParameters, staticLayer, rbLayer, interactableLayer);
		currCarId += 1;
		
		aiCar.OnCharacterBodyCollided += applyImpactVelocityToCharacterScene;
		aiCar.OnStaticBodyCollided +=  onCarStaticBodyImpact;

		carScenes.Add(aiCar);

		foreach (var child in GenericUtils.NodeUtilities.FindChildren(aiCar, (x) => x is MeshInstance3D))
		{
			(child as MeshInstance3D).MaterialOverride = carMaterial;
		}


		var aiController = new CarAiController(
			aiCar,
			random,
			findClosestWaypoint: (pos) => findWaypointsInRadius(pos, 5).First().id,
			getNextWaypoints: (x) => {
				if (!roadWaypointsGraph.TryGetValue(x, out List<int> value))
				{
					return [];
				}
					return value;
				},
			getWaypointPosition: (id) => roadWaypoints[id].position,
			detectObstacle: (dist) =>
			{
				var from = aiCar.GlobalPosition;
				var to = from + aiCar.GlobalBasis.Z * dist;
				// DebugDraw3D.DrawLine(from, from + aiCar.GlobalBasis.Z * dist, Colors.Red);
				var res = PhysicsUtils.Queries.CheckStaticRaycastCollision3D(spaceState3D, staticLayer | rbLayer, from, to);
				if (res == null)
				{
					return false;
				}
				// DebugDraw3D.DrawSphere(res.Position, 0.1f, Colors.Green);
				return true;
			});

		aiControllers.Add(aiController);

		return aiCar;
	}


	private bool processAi;
	private List<CarAiController> aiControllers = [];

	public void buildRoadWaypointNetwork(RoadNetworkGenerator.RoadNetwork roadNetwork, Dictionary<RoadNetworkGenerator.RoadPiece, Curve3D> roadPieceToCurve)
	{
		var numOfPointsPerUnit = pointsPerUnitLength/2;
		 
		foreach (var roadPiece in roadNetwork.roadPieces)
		{
			var curve = roadPieceToCurve[roadPiece];
			var curveLen = curve.GetBakedLength();
			var totalNumOfPoints = (int)MathF.Ceiling(curveLen * numOfPointsPerUnit);
			var waypointWidth = roadPiece.width/2; 

			var lIds = new List<int> ();
			var rIds = new List<int> ();
			foreach (var i in Enumerable.Range(0, totalNumOfPoints+1))
			{
				var offset = (float)i / numOfPointsPerUnit;
				var (rpoint, lpoint, transform) = GenericUtils.CurveUtils.sampleRLPointAlongCurveWithTranform(curve, waypointWidth, offset);
				var rid = addRoadWaypoint(rpoint, -transform.Basis.Z);
				var lid = addRoadWaypoint(lpoint, transform.Basis.Z);
				lIds.Add(lid);
				rIds.Add(rid);
			}

			foreach (var i in Enumerable.Range(0, rIds.Count-1))
			{
				connectWaypoints(rIds[i], rIds[i+1]);
			}

			for (var i = lIds.Count-1; i >= 1; i -= 1)
			{
				connectWaypoints(lIds[i], lIds[i-1]);
			}
		}

		foreach (var intersection in roadNetwork.roadIntersections)
		{
			foreach (var juncA in intersection.roadJunctions)
			{
				var curveA = roadPieceToCurve[juncA.roadPiece];
				var offsetA = juncA.isStart ? 0f : curveA.GetBakedLength(); 

				var (rpointA, lpointA, transformA) 
					= GenericUtils.CurveUtils.sampleRLPointAlongCurveWithTranform(curveA, juncA.roadPiece.width/2, offsetA);
				
				var pointA = juncA.isStart ? lpointA : rpointA;
				var waypointA = findWaypointsInRadius(pointA).First();
 
				foreach (var juncB in intersection.roadJunctions)
				{
					if (juncB == juncA)
					{
						continue;
					}

					var curveB = roadPieceToCurve[juncB.roadPiece];
					var offsetB = juncB.isStart ? 0f : curveB.GetBakedLength(); 

					var (rpointB, lpointB, transformB)
						= GenericUtils.CurveUtils.sampleRLPointAlongCurveWithTranform(curveB, juncB.roadPiece.width / 2, offsetB);

					var pointB = juncB.isStart ? rpointB : lpointB;
					var waypointB = findWaypointsInRadius(pointB).First();

					var vecA = -transformA.Basis.Z;
					var vecB = -transformB.Basis.Z;

					connectCurved(vecA, vecB, waypointA.id, waypointB.id, pointA, pointB);

				}
			}
		}
	}

	private void connectCurved(Vector3 vecA, Vector3 vecB, int waypointAid, int waypointBid, Vector3 a, Vector3 b)
	{
		var res = Geometry2D.LineIntersectsLine(new Vector2(a.X, a.Z), new Vector2(vecA.X, vecA.Z), new Vector2(b.X, b.Z), new Vector2(vecB.X, vecB.Z));

		var controlPointPos = (a + b) / 2;
		if (res.VariantType != Variant.Type.Nil)
		{
			var inters = res.AsVector2();
			controlPointPos = new Vector3(inters.X, a.Y, inters.Y);
		}
		if (Mathf.Abs(vecA.Dot(vecB)) == 1)
		{
			controlPointPos = (a + b) / 2;
		}

		var bezCurve = new Curve3D();
		bezCurve.AddPoint(a);
		bezCurve.AddPoint(b);
		bezCurve.SetPointOut(0, controlPointPos - a);
		bezCurve.SetPointIn(1, controlPointPos - b);

		var ids = new List<int>();
		foreach (var point in bezCurve.Tessellate(2))
		{
			var offset = bezCurve.GetClosestOffset(point);
			var tr = bezCurve.SampleBakedWithRotation(offset);
			var id = addRoadWaypoint(point, -tr.Basis.Z);
			ids.Add(id);
		}

		foreach (var i in Enumerable.Range(0, ids.Count - 1))
		{
			connectWaypoints(ids[i], ids[i + 1]);
		}
		connectWaypoints(waypointAid, ids[0]);
		connectWaypoints(ids.Last(), waypointBid);
	}


	private Node3D createObstacle(Transform3D transform, float size, float height)
	{
		var obstacle = new Node3D();
		var mesh = new BoxMesh{Size = new Vector3{X=size, Y=height, Z=size}};
		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = mesh;
		obstacle.AddChild(meshInstance);
		AddChild(obstacle);
		meshInstance.Position = Vector3.Up * height/2;

		var staticBody = new StaticBody3D();
		var collisionShape = new CollisionShape3D();
		collisionShape.Shape = new BoxShape3D{Size = mesh.Size};
		staticBody.AddChild(collisionShape);

		meshInstance.AddChild(staticBody);

		obstacle.Transform = transform;
		meshInstance.MaterialOverride = new StandardMaterial3D
		{
			AlbedoColor = Colors.DarkGray
		};
		return obstacle;


	}

	private void test4wayJunction()
	{
		var nearIntrval = 0.5f;
		var farIntrval = 2;

		var (curveA, meshA) = addTestRoad([new Vector3(-farIntrval, 0, 0), new Vector3(-nearIntrval, 0, 0)], roadWidth);
		var (curveB, meshB) = addTestRoad([new Vector3(0, 0, -farIntrval), new Vector3(0, 0, -nearIntrval)], roadWidth);

		// addTestRoad ([new Vector3(farIntrval, 0, 0), new Vector3(nearIntrval, 0, 0)]);

		var (curveC, meshC) = addTestRoad([new Vector3(nearIntrval, 0, 0), new Vector3(farIntrval, 0, 0)], roadWidth);

		var (curveD, meshD) = addTestRoad([new Vector3(0, 0, farIntrval), new Vector3(0, 0, nearIntrval)], roadWidth);

		var intersection = new RoadBuilder.Intersection();
		intersection.addJunction(curveC, RoadBuilder.Junction.Offset.Start, roadWidth);
		intersection.addJunction(curveA, RoadBuilder.Junction.Offset.End, roadWidth);
		intersection.addJunction(curveD, RoadBuilder.Junction.Offset.End, roadWidth);
		intersection.addJunction(curveB, RoadBuilder.Junction.Offset.End, roadWidth);

		addIntersection(intersection);
	}

	private void addIntersection(RoadBuilder.Intersection intersection)
	{
		var intersectionMesh = RoadBuilder.buildIntersectionMesh(intersection);
		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = intersectionMesh;
		meshInstance.MaterialOverride = intersectionMaterial;

		AddChild(meshInstance);
	}

	private (Curve3D, Mesh) addTestRoad(List<Vector3> points, float width)
	{
		var curve = createCurve(points);

		// DebugDraw3D.DrawSphere(curve.GetPointPosition(0), 0.1f, Colors.Green, 1000);
		// DebugDraw3D.DrawSphere(curve.GetPointPosition(curve.PointCount-1), 0.1f, Colors.Red, 1000);
		var meshInstance = new MeshInstance3D();
		var mesh = RoadBuilder.buildRoadMesh(curve, width, pointsPerUnitLength);

		meshInstance.Mesh = mesh;
		meshInstance.MaterialOverride = roadMaterial;
		AddChild(meshInstance);
		return (curve, mesh);
	}

	//take consecutive 3 points and build curve

	private Curve3D createCurve (List<Vector3> points)
	{
		var curve = new Curve3D();
		var i = 0;
		var pointDefinitions = new List<Vector3>();
		var ins = new Dictionary<int, Vector3>();
		var outs = new Dictionary<int, Vector3>();
		while (i < points.Count)
		{
			if (i == points.Count - 1)
			{
				pointDefinitions.Add(points[i]);
				break;
			}
			if (i + 2 < points.Count)
			{
				var a = points[i];
				var middle = points[i + 1];
				var b = points[i + 2];
				pointDefinitions.Add(a);
				outs[pointDefinitions.Count-1] = middle - a;

				ins[pointDefinitions.Count] = middle - b;

				i += 2;
				continue;
			}
			else
			{
				if (i + 1 < points.Count)
				{
					pointDefinitions.Add(points[i]);
					pointDefinitions.Add(points[i+1]);
					break;
				}
			}
			Debug.Assert(false);
		}

		foreach (var idx in Enumerable.Range(0, pointDefinitions.Count))
		{
			curve.AddPoint(pointDefinitions[idx]);
			if (ins.TryGetValue(idx, out Vector3 valIn))
			{
				curve.SetPointIn(idx, valIn);
			}
			if (outs.TryGetValue(idx, out Vector3 valOut))
			{
				curve.SetPointOut(idx, valOut);
			}
		}

		return curve;
	}

	private float cameraSpeed = 10;
	private float topDownCameraYoffset = 30;
	private Vector2 cameraXZoffset = new Vector2(10, 10);
	public void process(float delta)
	{
		if (playerCarScene == null)
		{
			return;
		}

		playerCameraController.process(delta);

		playerModeHsm.onProcess(delta);

		// var dir = Input.GetVector(leftAction, rightAction, forwardAction, backAction);
		// DebugDraw2D.SetText("dir", dir.ToString());

		foreach (var car in carScenes)
		{
			car.process(delta);
		}

		foreach (var character in characters)
		{
			character.process(delta);
		}

		topDownCamera.GlobalPosition = new Vector3(
			playerCarScene.GlobalPosition.X + cameraXZoffset.X, 
			playerCarScene.GlobalPosition.Y + 
			topDownCameraYoffset, playerCarScene.GlobalPosition.Z + cameraXZoffset.Y);
		topDownCamera.LookAt(playerCarScene.GlobalPosition);

		if (processAi)
		{
			foreach(var aiController in aiControllers)
			{
				aiController.process(delta);
			}
		}

		carAiSpawner.process(delta);
	}
	public override void _PhysicsProcess(double delta)
	{
		process((float)delta);
	}

	private Event unhandledInputEvent = new Event("UnhandledInput");
	private InputEvent lastUnhandledIput;

	public override void _UnhandledInput(InputEvent e)
	{
		if (playerCameraController == null)
		{
			return;
		}

		playerCameraController.handleInput(e);
		lastUnhandledIput = e;
		playerModeHsm.handleEvent(unhandledInputEvent);
	}




}
