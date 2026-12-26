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

public class GeneratedSoundClipPlayer
{
	public SoundClipInfo clip;
	private AudioStreamGeneratorPlayback playback;
	private AudioStreamPlayer3D audioStreamPlayer;
	private bool isPlaying;
	private bool isLooping;
	public GeneratedSoundClipPlayer(SoundClipInfo clip, AudioStreamPlayer3D audioStreamPlayer, AudioStreamGeneratorPlayback playback)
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

public class RealtimePlayer
{
	private AudioStreamGeneratorPlayback playback;
	private AudioStreamPlayer audioStreamPlayer;
	private bool isPlaying;
	private Action<Vector2[], int> fillBuffer;
	private Vector2[] frames;
	public RealtimePlayer(Node node, String bus, double sampleRate, double duration, Action<Vector2[], int> fillBuffer)
	{
		frames = new Vector2[(int)Mathf.Ceil(duration * sampleRate)];
		var (audioStreamPlayer, playback) = Utils.addAudioStreamPlayer(node, sampleRate, duration, bus);
		this.playback = playback;
		this.audioStreamPlayer = audioStreamPlayer;
		this.fillBuffer = fillBuffer;
	}
	public bool getIsPlaying()
	{
		return isPlaying;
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
	public int addClip(SoundClipInfo clipInfo, int maxVoices, String bus)
	{
		var id = currId;
		channelToClipPlayers[id] = new List<GeneratedSoundClipPlayer>();
		foreach (var i in Enumerable.Range(0, maxVoices))
		{
			var (player, playback) = Utils.addAudioStreamPlayer3D(parent, sampleRate, clipInfo.duration, bus);
			var clipPlayer = new GeneratedSoundClipPlayer(clipInfo, player, playback);
			channelToClipPlayers[id].Add(clipPlayer);
			currId += 1;
		}
		return id;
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