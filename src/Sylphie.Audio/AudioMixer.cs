// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Concurrent;
using System.Numerics;
using Sylphie.Assets;

namespace Sylphie.Audio;

/// <summary>Plays sounds and mixes them into one stereo stream.</summary>
/// <remarks>
///   The game uses the mixer in one thread, and <see cref="Read" /> can run in another one. What the game asks for is
///   heard from the next block on.
/// </remarks>
public sealed class AudioMixer {
  /// <summary>How many sounds can play at the same time.</summary>
  public const int MAXIMUM_VOICES = 64;

  /// <summary>Sounds that can wait for the next block. More than these would only pile up while nobody reads.</summary>
  private const int MAXIMUM_WAITING = MAXIMUM_VOICES * 4;

  /// <summary>From the oldest to the newest. The ones that gave their places away are here for a moment.</summary>
  private readonly List<Voice> _voices = new(MAXIMUM_WAITING);

  private readonly ConcurrentQueue<Voice> _waiting = new();
  private volatile AudioListener _listener = new(Vector3.Zero, Vector3.UnitX);
  private volatile float _volume = 1;

  /// <summary>Volume of everything, from 0 to 1.</summary>
  public float Volume { get => _volume; set => _volume = Audio.Volume.Check(value); }

  /// <summary>Who hears the sounds that have a position. At first, it is in the origin, with X to the right.</summary>
  public AudioListener Listener {
    get => _listener;
    set
    {
      ArgumentNullException.ThrowIfNull(value);
      _listener = value;
    }
  }

  /// <summary>The music, which follows the volume of the mixer and is not one of the sounds that fit in it.</summary>
  public Music Music { get; } = new();

  /// <summary>Adds a group with a volume of its own.</summary>
  public AudioGroup AddGroup()
    => new(this);

  /// <summary>
  ///   Plays a sound from its beginning. With <see cref="MAXIMUM_VOICES" /> already playing, the one with the lowest
  ///   volume ends, which may be the new one.
  /// </summary>
  /// <param name="sound">Sound to play, which can be playing already.</param>
  /// <param name="group">Group of this mixer whose volume it follows.</param>
  /// <param name="options">How it plays, or null for the defaults.</param>
  public Voice Play(SoundData sound, AudioGroup group, PlayOptions? options = null) {
    ArgumentNullException.ThrowIfNull(sound);
    ArgumentNullException.ThrowIfNull(group);
    if (group.Mixer != this) { throw new ArgumentException("The group belongs to another mixer.", nameof(group)); }

    if (sound.Channels is not (1 or 2) ||
        sound.Samples.Length == 0 ||
        sound.Samples.Length % sound.Channels != 0) {
      throw new ArgumentException("A sound needs one or two channels, with complete samples.", nameof(sound));
    }

    var voice = new Voice(sound, group, options ?? PlayOptions.Default, _waiting.Count < MAXIMUM_WAITING);
    if (voice.IsPlaying) { _waiting.Enqueue(voice); }

    return voice;
  }

  /// <summary>Replaces the content of a block with the next samples of the mix.</summary>
  /// <param name="block">
  ///   Samples of the left and of the right, which take turns, at <see cref="SoundData.SAMPLE_RATE" />.
  /// </param>
  public void Read(Span<float> block) {
    if (block.Length % 2 != 0) {
      throw new ArgumentException("A block needs both sides of each frame.", nameof(block));
    }

    block.Clear();
    if (block.IsEmpty) { return; }

    var listener = _listener;
    while (_waiting.TryDequeue(out var voice)) Start(voice, listener);

    var volume = _volume;
    var kept = 0;
    for (var index = 0; index < _voices.Count; index++) {
      var voice = _voices[index];
      if (voice.Mix(block, volume, listener)) { _voices[kept++] = voice; }
      else { voice.End(); }
    }

    _voices.RemoveRange(kept, _voices.Count - kept);
    Music.Mix(block, volume);
    foreach (ref var sample in block) sample = Limit(sample);
  }

  private void Start(Voice voice, AudioListener listener) {
    if (voice.IsStopping) {
      voice.End();
      return;
    }

    var count = 0;
    Voice? weakest = null;
    var least = float.PositiveInfinity;
    foreach (var other in _voices) {
      if (other.IsLeaving) { continue; }

      count++;
      var strength = other.GetStrength(listener);
      if (strength < least) { (weakest, least) = (other, strength); }
    }

    if (count == MAXIMUM_VOICES) {
      if (voice.GetStrength(listener) < least) {
        voice.End();
        return;
      }

      if (weakest!.WasHeard) { weakest.Leave(); }
      else {
        weakest.End();
        _voices.Remove(weakest);
      }
    }

    _voices.Add(voice);
  }

  /// <summary>Keeps what is not too loud, and bends the rest so that it never passes 1.</summary>
  private static float Limit(float sample) {
    const float KNEE = 0.8f;
    var size = MathF.Abs(sample);
    return size <= KNEE
      ? sample
      : MathF.CopySign(KNEE + (1 - KNEE) * MathF.Tanh((size - KNEE) / (1 - KNEE)), sample);
  }
}
