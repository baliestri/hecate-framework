// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;

namespace Prototype.Loading;

/// <summary>Builds the head of the logo out of blocks that fall into their places, from the bottom to the top.</summary>
internal sealed class HeadAssembly {
  private const int SIDE = 14; // Blocks in each row, and rows.
  private const int FALLING = 12; // Blocks that fall at the same time.
  private const float HEIGHT = 0.08f; // From where they fall, as a part of the head.

  private readonly Point[] _blocks;
  private readonly RectangleF _part;

  /// <param name="image">Image with the head.</param>
  /// <param name="part">Where the head is, in pixels.</param>
  public HeadAssembly(ImageData image, Rectangle part) {
    _part = new RectangleF((float)part.X / image.Width, (float)part.Y / image.Height, (float)part.Width / image.Width,
      (float)part.Height / image.Height);
    _blocks = [
      .. Enumerable.Range(0, SIDE * SIDE).Select(index => new Point(index % SIDE, index / SIDE))
        .Where(block => IsSeen(image, part, block)).OrderBy(GetTurn)
    ];
  }

  /// <summary>Adds the blocks that are already seen to a list.</summary>
  /// <param name="quads">List that receives them.</param>
  /// <param name="area">Place of the whole head, in pixels.</param>
  /// <param name="progress">From 0, without any, to 1, with all of them in their places.</param>
  /// <param name="opacity">Opacity of all of them.</param>
  public void Draw(ICollection<OverlayQuad> quads, RectangleF area, float progress, float opacity) {
    var first = progress * (_blocks.Length + FALLING);
    for (var index = 0; index < _blocks.Length; index++) {
      var landed = Math.Clamp((first - index) / FALLING, 0, 1);
      if (landed <= 0) { break; }

      // Whole pixels, or a line would appear between the blocks.
      var block = _blocks[index];
      var place = RectangleF.FromLTRB(MathF.Round(area.X + area.Width * block.X / SIDE),
        MathF.Round(area.Y + area.Height * block.Y / SIDE), MathF.Round(area.X + area.Width * (block.X + 1) / SIDE),
        MathF.Round(area.Y + area.Height * (block.Y + 1) / SIDE));
      var source = new RectangleF(_part.X + (place.X - area.X) / area.Width * _part.Width,
        _part.Y + (place.Y - area.Y) / area.Height * _part.Height, place.Width / area.Width * _part.Width,
        place.Height / area.Height * _part.Height);
      place.Offset(0, -MathF.Round((1 - landed) * (1 - landed) * HEIGHT * area.Height));
      quads.Add(new OverlayQuad(place, source, new Vector4(1, 1, 1, landed * opacity), place));
    }
  }

  /// <summary>The lowest rows come first, and each one starts before the previous one ends.</summary>
  private static float GetTurn(Point block)
    => SIDE - block.Y + (block.X * 7 + block.Y * 3) % 5 * 0.45f;

  private static bool IsSeen(ImageData image, Rectangle part, Point block) {
    var (left, right) = (part.X + part.Width * block.X / SIDE, part.X + part.Width * (block.X + 1) / SIDE);
    var (top, bottom) = (part.Y + part.Height * block.Y / SIDE, part.Y + part.Height * (block.Y + 1) / SIDE);
    for (var y = top; y < bottom; y++)
      for (var x = left; x < right; x++)
        if (image.Pixels[(y * image.Width + x) * 4 + 3] > 0) { return true; }

    return false;
  }
}
