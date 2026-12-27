// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Audio;

/// <summary>A sound that is playing, or that already ended. Nothing that is asked of it after the end has effect.</summary>
/// <remarks>
///   The game writes the volume and the fade, and the mixer reads them at the beginning of each block. Everything else
///   belongs to the thread that mixes.
/// </remarks>
public sealed class Voice {
  /// <summary>Frames that a change of volume takes, at most, so that it does not click.</summary>
  private const int RAMP = SoundData.SAMPLE_RATE / 100;

  private readonly AudioGroup _group;
  private readonly bool _isLooping;

  /// <summary>Frames of the sound.</summary>
  private readonly int _length;

  private readonly SoundData _sound;

  /// <summary>How much is left of the sound while it stops, from 1 to 0.</summary>
  private double _fade = 1;

  /// <summary>Frames that stopping takes, or 0 while nobody asked for it.</summary>
  private volatile int _fadeFrames;

  /// <summary>Volume in the last sample, which follows the one that was asked for.</summary>
  private float _gain;

  private volatile bool _isPlaying;
  private int _position;
  private volatile float _volume;

  internal Voice(SoundData sound, AudioGroup group, PlayOptions options, bool isPlaying) {
    (_sound, _group, _isPlaying) = (sound, group, isPlaying);
    (_volume, _isLooping) = (options.Volume, options.IsLooping);
    _length = sound.Samples.Length / sound.Channels;
  }

  /// <summary>Whether the sound did not end yet. It may be waiting for the next block of the mix.</summary>
  public bool IsPlaying => _isPlaying;

  /// <summary>Volume of this sound, from 0 to 1.</summary>
  public float Volume { get => _volume; set => _volume = Audio.Volume.Check(value); }

  /// <summary>Whether it gave its place to another sound, and is only fading.</summary>
  internal bool IsLeaving { get; private set; }

  /// <summary>Whether a part of it was already mixed.</summary>
  internal bool WasHeard { get; private set; }

  internal bool IsStopping => _fadeFrames > 0;

  /// <summary>How strong it is next to the others.</summary>
  internal float Strength => _volume * _group.Volume * (float)_fade;

  /// <summary>Ends the sound. When it is already stopping, the shortest fade counts.</summary>
  /// <param name="fade">Seconds until the silence. Even zero takes a moment, so that it does not click.</param>
  public void Stop(float fade = 0) {
    if (!float.IsFinite(fade)) { throw new ArgumentOutOfRangeException(nameof(fade), fade, "It must be a number."); }

    ArgumentOutOfRangeException.ThrowIfNegative(fade);
    var frames = (int)Math.Clamp((double)fade * SoundData.SAMPLE_RATE, RAMP, int.MaxValue);
    _fadeFrames = IsStopping ? Math.Min(_fadeFrames, frames) : frames;
  }

  internal void End()
    => _isPlaying = false;

  /// <summary>Gives its place to another sound.</summary>
  internal void Leave()
    => IsLeaving = true;

  /// <summary>Adds the next frames to a block, and returns whether there is more for the next one.</summary>
  internal bool Mix(Span<float> block, float mixerVolume) {
    var goal = _volume * _group.Volume * mixerVolume;
    if (!WasHeard) { _gain = goal; }

    WasHeard = true;
    var fadeFrames = IsLeaving ? RAMP : _fadeFrames;
    var fadeStep = fadeFrames > 0 ? 1.0 / fadeFrames : 0;
    var frames = block.Length / 2;
    // The tolerance keeps the last frame of a fade from depending on how it was divided in blocks.
    if (fadeFrames > 0) { frames = (int)Math.Min(frames, Math.Ceiling(_fade / fadeStep - 1e-6)); }

    var done = 0;
    while (done < frames &&
           _position < _length) {
      var count = Math.Min(frames - done, _length - _position);
      Add(block.Slice(done * 2, count * 2), goal, fadeStep);
      done += count;
      _position += count;
      if (_isLooping && _position == _length) { _position = 0; }
    }

    return done == block.Length / 2 && _position < _length && _fade > 1e-6;
  }

  /// <summary>Adds frames that follow each other in the sound.</summary>
  private void Add(Span<float> block, float goal, double fadeStep) {
    var channels = _sound.Channels;
    var samples = _sound.Samples.AsSpan(_position * channels);
    var frames = block.Length / 2;
    for (var frame = 0; frame < frames; frame++) {
      const float STEP = 1f / RAMP;
      _gain = _gain < goal ? MathF.Min(_gain + STEP, goal) : MathF.Max(_gain - STEP, goal);
      var level = _gain * (float)(_fade - fadeStep * frame);
      block[frame * 2] += samples[frame * channels] * level;
      block[frame * 2 + 1] += samples[frame * channels + channels - 1] * level;
    }

    _fade -= fadeStep * frames;
  }
}
