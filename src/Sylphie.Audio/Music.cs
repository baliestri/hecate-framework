// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Audio;

/// <summary>Plays one music at a time, which starts again when it ends, and fades from one to another.</summary>
/// <remarks>As in the mixer, what the game asks for is heard from the next block on.</remarks>
public sealed class Music {
  /// <summary>Frames that are decoded at a time.</summary>
  private const int FRAMES = 512;

  private readonly float[] _buffer = new float[FRAMES * 2];

  /// <summary>The one that plays, and the ones that are leaving.</summary>
  private readonly List<MusicTrack> _tracks = new(8);

  /// <summary>Frames of the last fade that the game asked for.</summary>
  private int _fade = Ramp.FRAMES;

  /// <summary>Volume of the last frame, which follows the one that was asked for.</summary>
  private float _last;

  /// <summary>What the next block has to start with. Only the last request counts.</summary>
  private Request? _request;

  private volatile float _volume = 1;

  internal Music() { }

  /// <summary>Volume of any music, from 0 to 1.</summary>
  public float Volume { get => _volume; set => _volume = Audio.Volume.Check(value); }

  /// <summary>The music that was asked for, or null after <see cref="Stop" />.</summary>
  public MusicData? Current { get; private set; }

  /// <summary>
  ///   Changes to another music, from its beginning. One that is still leaving comes back from where it is, and the one
  ///   that already plays goes on as if nothing was asked.
  /// </summary>
  /// <param name="music">Music to play.</param>
  /// <param name="fade">Seconds that the change takes. With zero, the new one starts with its full volume.</param>
  public void Play(MusicData music, float fade = 0) {
    ArgumentNullException.ThrowIfNull(music);
    var frames = Ramp.GetFrames(fade);
    if (music == Current) { return; }

    // Opening a music takes some milliseconds, so it does not wait for the thread that mixes.
    Ask(new Request(new MusicTrack(music, fade == 0), frames));
    Current = music;
  }

  /// <summary>Ends the music. When it is already stopping, the shortest fade counts.</summary>
  /// <param name="fade">Seconds until the silence. Even zero takes a moment, so that it does not click.</param>
  public void Stop(float fade = 0) {
    var frames = Ramp.GetFrames(fade);
    Ask(new Request(null, Current is null ? Math.Min(frames, _fade) : frames));
    Current = null;
  }

  /// <summary>Adds the next frames to a block.</summary>
  internal void Mix(Span<float> block, float mixerVolume) {
    var goal = _volume * mixerVolume;
    if (_tracks.Count == 0) { _last = goal; }

    if (Interlocked.Exchange(ref _request, null) is { } request) { Start(request); }

    if (_tracks.Count == 0) { return; }

    var volume = _last;
    while (!block.IsEmpty) {
      var part = block[..Math.Min(block.Length, _buffer.Length)];
      var kept = 0;
      for (var index = 0; index < _tracks.Count; index++) {
        var track = _tracks[index];
        if (track.Mix(part, _buffer.AsSpan(0, part.Length), volume, goal)) { _tracks[kept++] = track; }
        else { track.Close(); }
      }

      _tracks.RemoveRange(kept, _tracks.Count - kept);
      for (var frame = 0; frame < part.Length; frame += 2) volume = Ramp.Approach(volume, goal);

      block = block[part.Length..];
    }

    _last = volume;
  }

  private void Ask(Request request) {
    _fade = request.Frames;
    // Nobody heard the one that was still waiting.
    Interlocked.Exchange(ref _request, request)?.Track?.Close();
  }

  private void Start(Request request) {
    var (track, frames) = request;
    MusicTrack? back = null;
    foreach (var other in _tracks)
      if (other.Music == track?.Music) { back = other; }
      else { other.Leave(frames); }

    if (back is not null) {
      track!.Close();
      back.Enter(frames);
    }
    else if (track is not null) {
      track.Enter(frames);
      _tracks.Add(track);
    }
  }

  private sealed record Request(MusicTrack? Track, int Frames);
}
