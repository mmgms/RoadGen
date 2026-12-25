using Synth;	
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

using SF = Synth.SimpleFilters;
using SVF = Synth.SVF;

public static class SoundGeneration
{
	public class SoundClipInfo
	{
		public double sampleRate;
		public double duration;
		public Vector2[] buffer;
	}
	public static SoundClipInfo generateExplosionSoundClip(double sampleRate, double duration)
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

		var testInstrument = new ExplosionSfx(0.1, sampleRate);
		var instrumentId = syntesizer.addInstrument(testInstrument);
		var noteUtils = new NoteUtils();
		var randomNote = GenericUtils.RandomUtils.PickRandom(Random.Shared, noteUtils.notes);
		randomNote = "C";
		var hz = noteUtils.getFrequencyPerNote(randomNote, -2);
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
	public static SoundClipInfo generateEngineSoundClip(double sampleRate)
	{
		var noteUtils = new NoteUtils();
		var randomNote = GenericUtils.RandomUtils.PickRandom(Random.Shared, noteUtils.notes);
		randomNote = "C";
		var hz = noteUtils.getFrequencyPerNote(randomNote, -2);

		var duration = 1/hz * 50;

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

		var testInstrument = new EngineSfx(0.05, sampleRate, null);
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
	public static SoundClipInfo generateSkidSoundClip(double sampleRate)
	{
		var noteUtils = new NoteUtils();
		var randomNote = GenericUtils.RandomUtils.PickRandom(Random.Shared, noteUtils.notes);
		double lfoHz = 8;

		var duration = 1/lfoHz * 4;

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

		var testInstrument = new SkidSfx(0.05, sampleRate, lfoHz);
		var instrumentId = syntesizer.addInstrument(testInstrument);
		song.addNote(instrumentId, 0, duration, lfoHz);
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

