// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Audio;

/// <summary>Music that is playing, alone or while another one takes its place.</summary>
internal sealed class MusicTrack(MusicData music, bool isWhole) {
  private readonly MusicReader _reader = music.Open();

  /// <summary>Goes from 0 to 1 while the music appears, and back while it leaves.</summary>
  private double _progress = isWhole ? 1 : 0;

  /// <summary>What each frame adds to the progress.</summary>
  private double _step;

  internal MusicData Music { get; } = music;

  /// <summary>Appears from what is heard of it now.</summary>
  internal void Enter(int frames)
    => _step = 1.0 / frames;

  /// <summary>Leaves from what is heard of it now. When it is already leaving, the shortest time counts.</summary>
  internal void Leave(int frames)
    => _step = Math.Min(Math.Min(_step, 0), -_progress / frames);

  /// <summary>Gives back the memory of the decoder.</summary>
  internal void Close()
    => _reader.Dispose();

  /// <summary>Adds the next frames to a block, and returns whether there is more for the next one.</summary>
  /// <param name="block">Block of the mix.</param>
  /// <param name="buffer">Space for the frames of the music, with the size of the block.</param>
  /// <param name="volume">Volume of the last frame that was mixed.</param>
  /// <param name="goal">Volume that was asked for.</param>
  internal bool Mix(Span<float> block, Span<float> buffer, float volume, float goal) {
    Decode(buffer);
    for (var frame = 0; frame < block.Length; frame += 2) {
      volume = Ramp.Approach(volume, goal);
      var level = volume * GetLevel((float)_progress);
      block[frame] += buffer[frame] * level;
      block[frame + 1] += buffer[frame + 1] * level;
      _progress = Math.Clamp(_progress + _step, 0, 1);
    }

    // The tolerance keeps the last frame of a fade from depending on how it was rounded.
    return _step >= 0 || _progress > 1e-6;
  }

  /// <summary>
  ///   Bends the progress so that the power of two musics that change places stays almost the same. In the middle, half
  ///   of each one would sound weaker than any of them.
  /// </summary>
  private static float GetLevel(float progress)
    => progress * (3 - progress * progress) / 2;

  /// <summary>Fills a block with the next frames, and starts again at the end of the music.</summary>
  private void Decode(Span<float> block) {
    while (true) {
      block = block[(_reader.Read(block) * 2)..];
      if (block.IsEmpty) { return; }

      _reader.Restart();
    }
  }
}
