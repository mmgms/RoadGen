using Synth;	
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

using SF = Synth.SimpleFilters;
using SVF = Synth.SVF;
using AudioManager;
using System.Linq;

public static class SoundGeneration
{
	public class RealTimeSynthPlayer
	{
		private double time = 0;
		private double sampleRate;
		private Func<double, Vector2> getSample;

		public RealTimeSynthPlayer(double sampleRate, Func<double, Vector2> getSample)
		{
			this.sampleRate = sampleRate;
			this.getSample = getSample;
		}

		public void fillBuffer(Vector2[] buffer, int nFrames)
		{
			double timestep = 1/sampleRate;

			for (var i=0; i<nFrames; i++)
			{
				var sample = getSample(time);
				buffer[i] = sample;
				time += timestep;
			}
		}
	}	

	public class InfiniteSongPlayer
	{
		public Action<Song.NoteCommand> executeCommand;
		public List<(string, int)> scale;
		public double beatTime;

		public NoteUtils noteUtils;
		public int instrument;
		public InfiniteSongPlayer(Action<Song.NoteCommand> executeCommand, int instrument)
		{
			this.instrument = instrument;
			noteUtils = new NoteUtils();
			scale = noteUtils.getMajorScale("C", 0).ToList();
			var tempo = 60;
			var subbeats = 4;

			beatTime = (60d / tempo) / (double)subbeats;

			this.executeCommand = executeCommand;
		}
		public Song.NoteCommand nextNoteCommand;
		public void updateNextNoteCommand(double time)
		{
			var amountOfSubbeats = (int)GenericUtils.RandomUtils.range(Random.Shared, 1, 3);
			var (note, octave) = GenericUtils.RandomUtils.PickRandom(Random.Shared, scale);
			var hz = noteUtils.getFrequencyPerNote(note, octave);
			var command = new Song.NoteCommand
			{
				type = Song.NoteCommand.Type.Play,
				timestamp = time + beatTime * amountOfSubbeats,
				duration = beatTime,
				hz = hz,
				instrument = instrument
			};
			nextNoteCommand = command;
		}
		public void update(double time)
		{
			if(nextNoteCommand == null)
			{
				updateNextNoteCommand(time);
				return;
			}
			if (time > nextNoteCommand.timestamp)
			{
				executeCommand(nextNoteCommand);
				nextNoteCommand = null;
			}
		}
	}
	public static RealTimeSynthPlayer getInfiniteSong(double sampleRate)
	{

		var syntesizer = new Syntesizer();
		var compressor = new Compressor();

		var bell = new Bell(0.05);

		var bellId = syntesizer.addInstrument(bell);
		var infiniteSongPlayer = new InfiniteSongPlayer(((comm) =>
		{
			if (comm.type == Song.NoteCommand.Type.Play)
			{
				syntesizer.playNote(comm.hz, comm.timestamp, comm.duration, comm.instrument);
			}
			else
			{
				syntesizer.stopNote(comm.hz, comm.instrument, comm.timestamp);
			}
		}), bellId);

		var player = new RealTimeSynthPlayer(sampleRate, (time) =>
		{
			infiniteSongPlayer.update(time);
			var monoSample = syntesizer.sound(time);
			monoSample = compressor.updateSingle(monoSample, 1/sampleRate);
			monoSample = Limiter.limit(monoSample);
			return Vector2.One * (float)monoSample;
		});
		return player;

	}
	public static RealTimeSynthPlayer getSoundTrackPlayerTestBeat(double sampleRate)
	{
		var syntesizer = new Syntesizer();
		var compressor = new Compressor();

		var bell = new Bell(0.05);
		var drumKick = new DrumKick(0.25);
		var drumSnare = new DrumSnare(0.25);
		var drumHiHat = new DrumHiHat(0.25);

		var bellId = syntesizer.addInstrument(bell);
		var drumKickId = syntesizer.addInstrument(drumKick);
		var drumSnareId = syntesizer.addInstrument(drumSnare);
		var drumHiHatId = syntesizer.addInstrument(drumHiHat);

		var sequencer = new Song.Sequencer(90, 4, 4);
		sequencer.addChannel(drumKickId,   "X...X...X..X.X..", 60);
		sequencer.addChannel(drumSnareId,  "..X...X...X...X.", 165);
		sequencer.addChannel(drumHiHatId,  "X.X.X.X.X.X.X.XX", 300);
		sequencer.setExecuteCommand((comm) =>
		{
			if (comm.type == Song.NoteCommand.Type.Play)
			{
				syntesizer.playNote(comm.hz, comm.timestamp, comm.duration, comm.instrument);
			}
			else
			{
				syntesizer.stopNote(comm.hz, comm.instrument, comm.timestamp);
			}
		});

		var player = new RealTimeSynthPlayer(sampleRate, (time) =>
		{
			sequencer.update(time);
			var monoSample = syntesizer.sound(time);
			monoSample = compressor.updateSingle(monoSample, 1/sampleRate);
			monoSample = Limiter.limit(monoSample);
			return Vector2.One * (float)monoSample;
		});
		return player;

	}
	public static SoundClipInfo storeInstrumentIntoClip(IInstrument instrument, double sampleRate, double duration, double hz)
	{
		var syntesizer = new Syntesizer();
		var compressor = new Compressor();

		var song = new Song((comm) =>
		{
			if (comm.type == Song.NoteCommand.Type.Play)
			{
				syntesizer.playNote(comm.hz, comm.timestamp, comm.duration, comm.instrument);
			}
			else
			{
				syntesizer.stopNote(comm.hz, comm.instrument, comm.timestamp);
			}
		});

		var testInstrument = instrument;
		var instrumentId = syntesizer.addInstrument(testInstrument);
		song.addNote(instrumentId, 0, duration, hz);
		song.commit();

		double timestep = 1/sampleRate;
		double time = 0;
		int framesAvailable = (int)Mathf.Ceil(duration/timestep);

		var frames = new double[framesAvailable];

		for (var i=0; i<framesAvailable; i++)
		{
			song.update(time);
			var val = syntesizer.sound(time);
			frames[i] = val;
			time += timestep;
		}

		compressor.update(frames, timestep);
		Limiter.limitAudioBuffer(frames);

		var framesLR = new Vector2[framesAvailable];

		for (int i=0; i < frames.Length; i++)
		{
			framesLR[i] = Vector2.One * (float)frames[i];
		}

		var clipInfo = new SoundClipInfo();
		clipInfo.duration = duration;
		clipInfo.buffer = framesLR;
		clipInfo.sampleRate = sampleRate;
		return clipInfo;

	}
	public static SoundClipInfo generateExplosionSoundClip(double sampleRate, double duration)
	{
		var hz = new NoteUtils().getFrequencyPerNote("C", -2);
		var instrument = new ExplosionSfx(0.1, sampleRate);
		return storeInstrumentIntoClip(instrument, sampleRate, duration, hz);
	}
	public static SoundClipInfo generateEngineSoundClip(double sampleRate)
	{
		var hz = new NoteUtils().getFrequencyPerNote("C", -2);

		var duration = 1/hz * 50;
		var intrument = new EngineSfx(0.05, sampleRate, null);

		return storeInstrumentIntoClip(intrument, sampleRate, duration, hz);
	}
	public static SoundClipInfo generateSkidSoundClip(double sampleRate)
	{
		var hz = new NoteUtils().getFrequencyPerNote("C", -2);
		double lfoHz = 8;

		var duration = 1/lfoHz * 4;
		var testInstrument = new SkidSfx(0.05, sampleRate, lfoHz);

		return storeInstrumentIntoClip(testInstrument, sampleRate, duration, hz);
	}

}

public class ExplosionSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	private SF.Filter filter;
	private double vol;
	private double baseCutoff;

	private double resonance = 0.3;
	public ExplosionSfx(double vol, double sampleRate)
	{
		baseCutoff = 0.05;
		filter = new SF.Filter(SF.Filter.Mode.LowPass, baseCutoff, resonance);
		this.vol = vol * 16;
		envAmplitude = new AdrsEnvelope(0, 0.25, 0.25, 0.0);
	}

	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double envAmp = envAmplitude.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (envAmp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var sinW = Oscillators.getValue(Oscillators.Type.Sine, note.hz/4, time - note.timeStampOn);

		var noise = Oscillators.getValue(Oscillators.Type.Noise, 0, time - note.timeStampOn); 
		var noisePerc = 0.9;
		var sound = 
			 + noisePerc * noise +
			 (1- noisePerc) * sinW;

		sound = filter.process(sound);

		sound = Limiter.limit(sound, 0.09) * 1.5;

		return (sound * envAmp * vol , finished);
	}
}
public class LaserSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	public AdrsEnvelope envFilter;	
	private SVF.Filter lowPassFilter;
	private double vol;
	private double baseFreq = 200;
	private double qFactor = 1;
	private Action<String, double, Color> pushDebugSample;
	public LaserSfx(double vol, double sampleRate, Action<String, double, Color> pushDebugSample)
	{
		lowPassFilter = new SVF.Filter(SVF.Filter.Mode.LowPass, sampleRate, baseFreq, qFactor);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.02, 0.6, 0, 0.0);
		envFilter = new AdrsEnvelope(0.02, 0.3, 0, 0.0);
		this.pushDebugSample = pushDebugSample;
	}

	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = envAmplitude.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		double ampFilter = envFilter.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);

		double pitchOffset = Mathf.Lerp(1, 4, amp);
		double filterFreq = Mathf.Lerp(baseFreq, 10000, ampFilter);

		pushDebugSample("pitchOffset", filterFreq/10000, Colors.Red);

		var sound = 
			+ Oscillators.getValue(Oscillators.Type.Square, note.hz * pitchOffset, time - note.timeStampOn);

		lowPassFilter.updateCoefficients(filterFreq, qFactor);

		sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}
}

public class EngineSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	public AdrsEnvelope envFilter;	
	private SVF.Filter lowPassFilter;
	private SF.Filter noiseFilter;
	private double vol;
	private double baseFreq = 250;
	private double qFactor = 1;
	private Action<String, double, Color> pushDebugSample;
	public EngineSfx(double vol, double sampleRate, Action<String, double, Color> pushDebugSample)
	{
		lowPassFilter = new SVF.Filter(SVF.Filter.Mode.LowPass, sampleRate, baseFreq, qFactor);

		noiseFilter = new SF.Filter(SF.Filter.Mode.LowPass, 0.2, 0);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.0, 0, 0.5, 1.0);
		envFilter = new AdrsEnvelope(0.02, 0.3, 0, 0.0);
		this.pushDebugSample = pushDebugSample;
	}

	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = envAmplitude.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var pw = 0.1;
		var noteDiv = 24;
		var cylinders = 
			+ Oscillators.getValueSquare(note.hz / noteDiv, time - note.timeStampOn, pw, 0)
			+ Oscillators.getValueSquare(note.hz / noteDiv, time - note.timeStampOn, pw, Mathf.Pi)
			+ Oscillators.getValueSquare(note.hz / noteDiv, time - note.timeStampOn, pw, Mathf.Pi/2);

		cylinders = 0.5 + cylinders;
		cylinders = lowPassFilter.process(cylinders);

		var noise = Oscillators.getValue(Oscillators.Type.Noise, 0, 0);

		noise = noiseFilter.process(noise);
		// noise = 1;
		var sound = cylinders * noise;

		// sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}

}
public class SkidSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	public AdrsEnvelope envFilter;	
	private SVF.Filter noiseFilter;
	private double vol;
	private double baseFreq = 1500;
	private double qFactor = 32;
	private double lfoHz;
	public SkidSfx(double vol, double sampleRate, double lfoHz)
	{
		this.lfoHz = lfoHz;
		noiseFilter = new SVF.Filter(SVF.Filter.Mode.BandPass, sampleRate, baseFreq, qFactor);

		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.0, 0, 0.0, 1.0);
		envFilter = new AdrsEnvelope(0.02, 0.3, 0, 0.0);
	}

	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = envAmplitude.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var cutoffLfo = 100 * Oscillators.getValue(Oscillators.Type.Sine, lfoHz, time - note.timeStampOn);
		var noise = Oscillators.getValue(Oscillators.Type.Noise, 0, 0);
		noiseFilter.updateCoefficients(baseFreq + cutoffLfo, qFactor);
		noise = noiseFilter.process(noise);
		var sound = noise * 4;

		// sound = lowPassFilter.process(sound);

		sound = Limiter.limit(sound, 0.2) * 1.5;
		return (sound * amp * vol , finished);
	}

}


public class Bell: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public Bell(double vol = 1)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.01, 1.0, 1.0, 0.0);
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var sound = 
			+ 1 * Oscillators.getValue(Oscillators.Type.Sine, note.hz, time - note.timeStampOn, 5, 0.001)
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Sine, note.hz * 2, time - note.timeStampOn)
			+ 0.25 * Oscillators.getValue(Oscillators.Type.Sine, note.hz * 4, time - note.timeStampOn);
		return (sound * amp * vol , finished);
	}
}
public class Bell8: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public Bell8(double vol = 1)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.01, 0.5, 1.0, 0.8);
	}
	public (double, bool) sound(double time, Note note)
	{

		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}
		var sound = 
			+ 1 * Oscillators.getValue(Oscillators.Type.Square, note.hz, time - note.timeStampOn, 5, 0.001)
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Sine, note.hz * 2, time - note.timeStampOn)
			+ 0.25 * Oscillators.getValue(Oscillators.Type.Sine, note.hz * 4, time - note.timeStampOn);
		return (sound * amp * vol , finished);
	}
}
public class Harmonica: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public Harmonica(double vol = 0.3)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.0, 1.0, 0.1, 0.95);
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var sound = 
			+ 1 * Oscillators.getValue(Oscillators.Type.SawAnalog, note.hz/2, time - note.timeStampOn, 5, 0.001)
			+ 1 * Oscillators.getValue(Oscillators.Type.Square, note.hz, time - note.timeStampOn, 5, 0.001)
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Square, note.hz * 2, time - note.timeStampOn)
			+ 0.05 * Oscillators.getValue(Oscillators.Type.Noise, note.hz * 4, time - note.timeStampOn);
		return (sound * amp * vol , finished);
	}
}


public class DrumKick: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public double maxLifetime;

	public DrumKick(double vol = 1)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.01, 0.15, 0.0, 0.0);
		maxLifetime = 1.5;
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (maxLifetime > 0 && (time - note.timeStampOn) > maxLifetime)
		{
			finished = true;
		}

		var sound = 
			+ 0.99 * Oscillators.getValue(Oscillators.Type.Sine, note.hz, time - note.timeStampOn, 1, 1)
			+ 0.01 * Oscillators.getValue(Oscillators.Type.Noise, 0, time - note.timeStampOn);
		return (sound * amp * vol , finished);


	}
}

public class DrumSnare: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public double maxLifetime;

	public DrumSnare(double vol = 1)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.0, 0.2, 0.0, 0.0);
		maxLifetime = 1.0;
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (maxLifetime > 0 && (time - note.timeStampOn) > maxLifetime)
		{
			finished = true;
		}

		var sound = 
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Sine, note.hz, time - note.timeStampOn, 0.5, 1)
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Noise, 0, time - note.timeStampOn);
		return (sound * amp * vol , finished);


	}

}
public class DrumHiHat: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public double maxLifetime;

	public DrumHiHat(double vol = 0.5)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.01, 0.05, 0.0, 0.0);
		maxLifetime = 1.0;
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (maxLifetime > 0 && (time - note.timeStampOn) > maxLifetime)
		{
			finished = true;
		}

		var sound = 
			+ 0.1 * Oscillators.getValue(Oscillators.Type.Square, note.hz, time - note.timeStampOn, 1.5, 1)
			+ 0.9 * Oscillators.getValue(Oscillators.Type.Noise, 0, time - note.timeStampOn);
		return (sound * amp * vol , finished);
	}
}