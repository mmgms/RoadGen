using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace AudioManager;
public static class Utils
{
	public static (AudioStreamPlayer3D, AudioStreamGeneratorPlayback) addAudioStreamPlayer3D(Node3D parent, double sampleRate, double generatorDuration, String bus)
	{
		var player = new AudioStreamPlayer3D();
		parent.AddChild(player);
		var generator = new AudioStreamGenerator();
		generator.MixRate = (float)sampleRate;
		generator.BufferLength = (float)generatorDuration;

		player.Stream = generator;
		player.Bus = bus;

		player.Play();
		var playback = (AudioStreamGeneratorPlayback)player.GetStreamPlayback();
		return (player, playback);
	}
	public static (AudioStreamPlayer, AudioStreamGeneratorPlayback) addAudioStreamPlayer(Node parent, double sampleRate, double generatorDuration, String bus)
	{
		var player = new AudioStreamPlayer();
		parent.AddChild(player);
		var generator = new AudioStreamGenerator();
		generator.MixRate = (float)sampleRate;
		generator.BufferLength = (float)generatorDuration;

		player.Stream = generator;
		player.Bus = bus;

		player.Play();
		var playback = (AudioStreamGeneratorPlayback)player.GetStreamPlayback();
		return (player, playback);
	}
}
public class SoundClipInfo
{
	public double sampleRate;
	public double duration;
	public Vector2[] buffer;
}

public class ClipPlaybackUpdater
{
	public SoundClipInfo clip;
	private AudioStreamGeneratorPlayback playback;
	private bool isPlaying;
	private bool isLooping;
	public ClipPlaybackUpdater(SoundClipInfo clip, AudioStreamGeneratorPlayback playback)
	{
		this.clip = clip;
		this.playback = playback;
	}

	public void setLooping(bool val)
	{
		isLooping = val;
	}

	public bool getIsPlaying()
	{
		return isPlaying;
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

public class RealtimePlaybackUpdater
{
	private AudioStreamGeneratorPlayback playback;
	private bool isPlaying;
	private Action<Vector2[], int> fillBuffer;
	private Vector2[] frames;
	public RealtimePlaybackUpdater(AudioStreamGeneratorPlayback playback, double sampleRate, double duration, Action<Vector2[], int> fillBuffer)
	{
		frames = new Vector2[(int)Mathf.Ceil(duration * sampleRate)];
		this.playback = playback;
		this.fillBuffer = fillBuffer;
	}
	public bool getIsPlaying()
	{
		return isPlaying;
	}
	public void play()
	{
		if(isPlaying)
		{
			return;
		}
		isPlaying = true;
	}
	public void stop()
	{
		isPlaying = false;
	}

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
		var framesToFill = Mathf.Min(framesAvailable, frames.Length);
		fillBuffer(frames, framesToFill);
		playback.PushBuffer(frames.AsSpan().Slice(0, framesToFill));
	}
}
public class StreamPlayersManager
{
	public enum StreamPlayerType{Normal, Spatial}
	public enum PlaybackUpdaterType{Clip, RealTime}
	public class StreamPlayerInstance
	{
		public StreamPlayerType streamPlayerType;
		public PlaybackUpdaterType playbackUpdaterType;
		public AudioStreamPlayer audioStreamPlayer;
		public AudioStreamPlayer3D audioStreamPlayer3D;

		public ClipPlaybackUpdater clipPlaybackUpdater;
		public RealtimePlaybackUpdater realtimePlaybackUpdater;

		public void setLooping(bool val)
		{
			if (playbackUpdaterType == PlaybackUpdaterType.Clip)
			{
				clipPlaybackUpdater.setLooping(val);
			}
		}
		public void play()
		{
			if (playbackUpdaterType == PlaybackUpdaterType.Clip)
			{
				clipPlaybackUpdater.play();
			}
			else
			{
				realtimePlaybackUpdater.play();
			}
		}
		public void stop()
		{
			if (playbackUpdaterType == PlaybackUpdaterType.Clip)
			{
				clipPlaybackUpdater.stop();
			}
			else
			{
				realtimePlaybackUpdater.stop();
			}
		}

		public void setVolumeDb(float val)
		{
			if (streamPlayerType == StreamPlayerType.Normal)
			{
				audioStreamPlayer.VolumeDb = val;
			} 
			else
			{
				audioStreamPlayer3D.VolumeDb = val;
			}
		}
		public void setPitchScale(float val)
		{
			if (streamPlayerType == StreamPlayerType.Normal)
			{
				audioStreamPlayer.PitchScale = val;
			} 
			else
			{
				audioStreamPlayer3D.PitchScale = val;
			}
		}
		public void setPosition(Vector3 val)
		{
			if (streamPlayerType == StreamPlayerType.Spatial)
			{
				audioStreamPlayer3D.GlobalPosition = val;
			}
		}
	}
	private Dictionary<int, List<StreamPlayerInstance>> channelToClipPlayers = [];

	private Node3D parent;
	private double sampleRate;
	public StreamPlayersManager(Node3D parent, double sampleRate)
	{
		this.parent = parent;
		this.sampleRate = sampleRate;
	}
	public StreamPlayerInstance getStreamInstance(int channel, int id)
	{
		if (!channelToClipPlayers.TryGetValue(channel, out List<StreamPlayerInstance> value))
		{
			return null;
		}
		if (id >= value.Count )
		{
			return null;
		}
		return value[id];
	}
	private AudioStreamGeneratorPlayback createStreamPlayerPerInstance(double duration, string bus, StreamPlayerType streamPlayerType, StreamPlayerInstance instance)
	{
		AudioStreamGeneratorPlayback playback;
		if (streamPlayerType == StreamPlayerType.Normal)
		{
			var (player, playbackSp) = Utils.addAudioStreamPlayer(parent, sampleRate, duration, bus);
			instance.audioStreamPlayer = player;
			playback = playbackSp;
		}
		else
		{
			var (player, playbackNr) = Utils.addAudioStreamPlayer3D(parent, sampleRate, duration, bus);
			instance.audioStreamPlayer3D = player;
			playback = playbackNr;
		}

		return playback;
	}

	private int currId = 0;
	public int addChannelClip(SoundClipInfo clipInfo, int maxVoices, String bus, StreamPlayerType streamPlayerType)
	{
		var id = currId;
		channelToClipPlayers[id] = new List<StreamPlayerInstance>();
		foreach (var i in Enumerable.Range(0, maxVoices))
		{
			var instance = new StreamPlayerInstance();
			instance.streamPlayerType = streamPlayerType;
			instance.playbackUpdaterType = PlaybackUpdaterType.Clip;

			var playback = createStreamPlayerPerInstance(clipInfo.duration, bus, streamPlayerType, instance);

			var clipPlayer = new ClipPlaybackUpdater(clipInfo, playback);
			instance.clipPlaybackUpdater = clipPlayer;
			channelToClipPlayers[id].Add(instance);
			currId += 1;
		}
		return id;
	}

	public int addChannelRealtime(double duration, double sampleRate, Action<Vector2[], int> fillBuffer, String bus, StreamPlayerType streamPlayerType)
	{
		var id = currId;
		channelToClipPlayers[id] = new List<StreamPlayerInstance>();

		var instance = new StreamPlayerInstance();
		instance.streamPlayerType = streamPlayerType;
		instance.playbackUpdaterType = PlaybackUpdaterType.RealTime;

		var playback = createStreamPlayerPerInstance(duration, bus, streamPlayerType, instance);

		var clipPlayer = new RealtimePlaybackUpdater(playback, sampleRate, duration, fillBuffer);
		instance.realtimePlaybackUpdater = clipPlayer;

		channelToClipPlayers[id].Add(instance);

		currId += 1;
		return id;
	}
	public void process()
	{
		foreach (var (id, instances) in channelToClipPlayers)
		{
			foreach (var instance in instances)
			{
				if (instance.playbackUpdaterType == PlaybackUpdaterType.Clip)
				{
					instance.clipPlaybackUpdater.process();
				}
				else
				{
					instance.realtimePlaybackUpdater.process();
				}
			}
		}
	}
}