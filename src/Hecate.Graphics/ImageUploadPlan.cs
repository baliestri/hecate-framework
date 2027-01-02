// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Graphics;

/// <summary>Divides the images that go to the GPU in steps that are small enough for a frame.</summary>
/// <remarks>
///   It only knows rows and bytes. Each step is calculated when it is asked for, and always does something: it has rows,
///   or a texture to create.
/// </remarks>
internal sealed class ImageUploadPlan {
  /// <summary>Least limit of a step, which has a row of any image.</summary>
  internal const int LEAST_LIMIT = 64 * 1024;

  /// <summary>
  ///   Direct3D 12 asks for rows that start at a multiple of this number of bytes, and for parts that start at a multiple
  ///   of <see cref="PART_ALIGNMENT" />. SDL makes another copy of what does not, unless the graphics card accepts it.
  /// </summary>
  internal const int ROW_ALIGNMENT = 256;

  internal const int PART_ALIGNMENT = 512;

  /// <summary>
  ///   Most textures that a step can create. One takes about 0.4 ms on an RTX 3060, even when it is small, so many small
  ///   images would stop a frame without coming near the limit of bytes.
  /// </summary>
  internal const int NEW_TEXTURES = 4;

  private readonly ImageRows[] _images;
  private readonly int _limit;
  private readonly List<ImagePart> _parts = [];
  private readonly long _total;
  private int _image;
  private bool _isCreated;
  private int _row;
  private long _sent;

  /// <param name="images">Images, none of them empty, whose rows have at most <see cref="LEAST_LIMIT" /> bytes.</param>
  /// <param name="limit">Most bytes that a step can have, with the space between the rows and between the parts.</param>
  internal ImageUploadPlan(IEnumerable<ImageRows> images, int limit) {
    ArgumentOutOfRangeException.ThrowIfLessThan(limit, LEAST_LIMIT);
    (_images, _limit) = ([.. images], limit);
    _total = _images.Sum(image => image.Size);
    StepSize = (int)Math.Min(limit, _images.Sum(image => Align(GetOccupied(image), PART_ALIGNMENT)));
  }

  /// <summary>Most bytes that a step of this plan has, with the space between the rows and between the parts.</summary>
  internal int StepSize { get; }

  internal bool IsComplete => _image == _images.Length;

  /// <summary>Part of the bytes of the images that the steps so far have, from 0 to 1.</summary>
  internal float Progress => IsComplete ? 1 : (float)((double)_sent / _total);

  /// <summary>Returns the bytes from the start of a row to the start of the next one.</summary>
  internal static int GetPitch(int rowSize)
    => (int)Align(rowSize, ROW_ALIGNMENT);

  /// <summary>Returns the next step, in a list that the following call uses again.</summary>
  internal IReadOnlyList<ImagePart> Next() {
    _parts.Clear();
    var (end, created) = (0, 0);
    while (!IsComplete) {
      var image = _images[_image];
      var isLarge = GetOccupied(image) > _limit;
      if (!_isCreated &&
          (created == NEW_TEXTURES || isLarge && _parts.Count > 0)) { break; }

      if (!_isCreated && isLarge) {
        // Creating a large texture takes longer, and sending a whole step after it would take a frame twice the time.
        _parts.Add(new ImagePart(_image, 0, 0, 0));
        _isCreated = true;
        break;
      }

      var pitch = GetPitch(image.RowSize);
      var start = (int)Math.Min(Align(end, PART_ALIGNMENT), _limit);
      var rows = Math.Min(image.Rows - _row, (_limit - start) / pitch);
      if (rows == 0) { break; }

      created += _isCreated ? 0 : 1;
      _parts.Add(new ImagePart(_image, _row, rows, start));
      end = start + rows * pitch;
      _sent += (long)rows * image.RowSize;
      (_row, _isCreated) = (_row + rows, true);
      if (_row == image.Rows) { (_image, _row, _isCreated) = (_image + 1, 0, false); }
    }

    return _parts;
  }

  private static long GetOccupied(ImageRows image)
    => (long)GetPitch(image.RowSize) * image.Rows;

  private static long Align(long size, int alignment)
    => (size + alignment - 1) / alignment * alignment;
}
