// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;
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

  private readonly float _radius;

  private readonly SoundData _sound;

  /// <summary>How much is left of the sound while it stops, from 1 to 0.</summary>
  private double _fade = 1;

  /// <summary>Frames that stopping takes, or 0 while nobody asked for it.</summary>
  private volatile int _fadeFrames;

  private volatile bool _isPlaying;

  /// <summary>Volume of the left in the last sample, which follows the one that was asked for.</summary>
  private float _left;

  /// <summary>A box, because the two threads could not share a value of this size.</summary>
  private volatile StrongBox<Vector3>? _place;

  private int _position;

  /// <summary>Volume of the right in the last sample.</summary>
  private float _right;

  private volatile float _volume;

  internal Voice(SoundData sound, AudioGroup group, PlayOptions options, bool isPlaying) {
    (_sound, _group, _isPlaying) = (sound, group, isPlaying);
    (_volume, _isLooping, _radius) = (options.Volume, options.IsLooping, options.Radius);
    Position = options.Position;
    _length = sound.Samples.Length / sound.Channels;
  }

  /// <summary>Whether the sound did not end yet. It may be waiting for the next block of the mix.</summary>
  public bool IsPlaying => _isPlaying;

  /// <summary>Volume of this sound, from 0 to 1.</summary>
  public float Volume { get => _volume; set => _volume = Audio.Volume.Check(value); }

  /// <summary>
  ///   Where this sound is, in meters, or null to play the same everywhere. A sound in stereo that has a position plays
  ///   in mono.
  /// </summary>
  public Vector3? Position {
    get => _place?.Value;
    set
    {
      if (value != Position) {
        _place = value is { } place ? new StrongBox<Vector3>(Place.Check(place, nameof(value))) : null;
      }
    }
  }

  /// <summary>Whether it gave its place to another sound, and is only fading.</summary>
  internal bool IsLeaving { get; private set; }

  /// <summary>Whether a part of it was already mixed.</summary>
  internal bool WasHeard { get; private set; }

  internal bool IsStopping => _fadeFrames > 0;

  /// <summary>Ends the sound. When it is already stopping, the shortest fade counts.</summary>
  /// <param name="fade">Seconds until the silence. Even zero takes a moment, so that it does not click.</param>
  public void Stop(float fade = 0) {
    if (!float.IsFinite(fade)) { throw new ArgumentOutOfRangeException(nameof(fade), fade, "It must be a number."); }

    ArgumentOutOfRangeException.ThrowIfNegative(fade);
    var frames = (int)Math.Clamp((double)fade * SoundData.SAMPLE_RATE, RAMP, int.MaxValue);
    _fadeFrames = IsStopping ? Math.Min(_fadeFrames, frames) : frames;
  }

  /// <summary>Returns how strong it is next to the others.</summary>
  internal float GetStrength(AudioListener listener) {
    var volume = _volume * _group.Volume * (float)_fade;
    return _place is { } place ? volume * listener.GetVolume(place.Value, _radius) : volume;
  }

  internal void End()
    => _isPlaying = false;

  /// <summary>Gives its place to another sound.</summary>
  internal void Leave()
    => IsLeaving = true;

  /// <summary>Adds the next frames to a block, and returns whether there is more for the next one.</summary>
  internal bool Mix(Span<float> block, float mixerVolume, AudioListener listener) {
    var volume = _volume * _group.Volume * mixerVolume;
    var goal = (Left: volume, Right: volume);
    var place = _place;
    if (place is not null) {
      var (left, right) = listener.GetSides(place.Value, _radius);
      volume *= listener.GetVolume(place.Value, _radius);
      goal = (volume * left, volume * right);
    }

    if (!WasHeard) { (_left, _right) = goal; }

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
      Add(block.Slice(done * 2, count * 2), goal, fadeStep, place is not null);
      done += count;
      _position += count;
      if (_isLooping && _position == _length) { _position = 0; }
    }

    return done == block.Length / 2 && _position < _length && _fade > 1e-6;
  }

  /// <summary>Adds frames that follow each other in the sound.</summary>
  private void Add(Span<float> block, (float Left, float Right) goal, double fadeStep, bool isMono) {
    var frames = block.Length / 2;
    var fade = _fade;
    _fade -= fadeStep * frames;
    // A sound that is too far only counts the time.
    if (goal is (0, 0) &&
        (_left, _right) is (0, 0)) { return; }

    var channels = _sound.Channels;
    var samples = _sound.Samples.AsSpan(_position * channels);
    for (var frame = 0; frame < frames; frame++) {
      _left = Approach(_left, goal.Left);
      _right = Approach(_right, goal.Right);
      var level = (float)(fade - fadeStep * frame);
      var (left, right) = (samples[frame * channels], samples[frame * channels + channels - 1]);
      if (isMono) { left = right = (left + right) / 2; }

      block[frame * 2] += left * (_left * level);
      block[frame * 2 + 1] += right * (_right * level);
    }
  }

  private static float Approach(float volume, float goal) {
    const float STEP = 1f / RAMP;
    return volume < goal ? MathF.Min(volume + STEP, goal) : MathF.Max(volume - STEP, goal);
  }
}
