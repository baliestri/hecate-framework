// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using StbVorbisSharp;

namespace Sylphie.Assets;

/// <summary>
///   Decodes music, from its first frame to the last one. The memory of the decoder is only given back by
///   <see cref="Dispose" />.
/// </summary>
public sealed unsafe class MusicReader : IDisposable {
  /// <summary>The decoder only has a pointer to the file, so this keeps it in memory.</summary>
  private readonly byte[] _file;

  private StbVorbis.stb_vorbis? _decoder;

  /// <param name="file">File in an array that the garbage collector does not move.</param>
  /// <exception cref="InvalidDataException">The decoder does not accept the file.</exception>
  internal MusicReader(byte[] file) {
    _file = file;
    var error = 0;
    _decoder = StbVorbis.stb_vorbis_open_memory((byte*)Marshal.UnsafeAddrOfPinnedArrayElement(_file, 0), _file.Length,
      &error);

    if (_decoder is null) { throw new InvalidDataException($"Its content is not Vorbis (error {error})."); }

    var info = StbVorbis.stb_vorbis_get_info(_decoder);
    (SampleRate, Channels) = (info.sample_rate, info.channels);
  }

  internal uint SampleRate { get; }

  internal int Channels { get; }

  /// <inheritdoc />
  public void Dispose() {
    if (_decoder is null) { return; }

    StbVorbis.stb_vorbis_close(_decoder);
    _decoder = null;
  }

  /// <summary>Replaces the content of a block with the next frames, and returns how many there were.</summary>
  /// <param name="block">
  ///   Samples of the left and of the right, which take turns, at <see cref="SoundData.SAMPLE_RATE" />. What comes after
  ///   the end of the music is silence, and mono music goes to both sides.
  /// </param>
  public int Read(Span<float> block) {
    ObjectDisposedException.ThrowIf(_decoder is null, this);
    if (block.Length % 2 != 0) {
      throw new ArgumentException("A block needs both sides of each frame.", nameof(block));
    }

    int frames;
    fixed (float* samples = block) {
      frames = StbVorbis.stb_vorbis_get_samples_float_interleaved(_decoder, 2, samples, block.Length);
    }

    GC.KeepAlive(_file);
    block[(frames * 2)..].Clear();
    if (Channels == 1) {
      for (var index = 0; index < frames * 2; index += 2) block[index + 1] = block[index];
    }

    return frames;
  }

  /// <summary>Goes back to the first frame.</summary>
  public void Restart() {
    ObjectDisposedException.ThrowIf(_decoder is null, this);
    _ = StbVorbis.stb_vorbis_seek_start(_decoder);
  }
}
