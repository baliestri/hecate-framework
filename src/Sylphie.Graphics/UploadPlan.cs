// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>Divides what goes to the GPU in steps that are small enough for a frame.</summary>
internal sealed class UploadPlan {
  /// <summary>Parts have a multiple of this number of bytes, which WebGPU asks for.</summary>
  internal const int ALIGNMENT = 4;

  /// <summary>
  ///   Most buffers that a step can start. Creating one takes about 0.27 ms on an RTX 3060, whatever its size, so many
  ///   small meshes would stop a frame without coming near the limit of bytes.
  /// </summary>
  private const int NEW_BUFFERS = 8;

  private readonly List<UploadPart> _parts = [];
  private readonly int[] _sizes;
  private int _buffer;
  private int _offset;
  private long _sent;

  /// <param name="sizes">Bytes of each buffer, which are multiples of <see cref="ALIGNMENT" />.</param>
  /// <param name="limit">Most bytes that a step can have, which is at least <see cref="ALIGNMENT" />.</param>
  internal UploadPlan(IEnumerable<int> sizes, int limit) {
    ArgumentOutOfRangeException.ThrowIfLessThan(limit, ALIGNMENT);
    _sizes = [.. sizes];
    Total = _sizes.Sum(size => (long)size);
    StepSize = (int)Math.Min(limit - limit % ALIGNMENT, Total);
  }

  /// <summary>Most bytes that a step of this plan has.</summary>
  internal int StepSize { get; }

  internal long Total { get; }

  internal bool IsComplete => _buffer == _sizes.Length;

  /// <summary>Part of the bytes that the steps so far have, from 0 to 1.</summary>
  internal float Progress => IsComplete ? 1 : (float)((double)_sent / Total);

  /// <summary>Returns the next step, in a list that the following call uses again.</summary>
  internal IReadOnlyList<UploadPart> Next() {
    _parts.Clear();
    var (length, started) = (0, 0);
    while (length < StepSize &&
           !IsComplete) {
      if (_offset == 0 &&
          ++started > NEW_BUFFERS) { break; }

      var part = new UploadPart(_buffer, _offset, Math.Min(_sizes[_buffer] - _offset, StepSize - length), length);
      _parts.Add(part);
      length += part.Length;
      _offset += part.Length;
      if (_offset == _sizes[_buffer]) { (_buffer, _offset) = (_buffer + 1, 0); }
    }

    _sent += length;
    return _parts;
  }
}
