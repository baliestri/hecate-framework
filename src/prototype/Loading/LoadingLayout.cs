// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Loading;

/// <summary>Where the head and the name are in the window, in pixels.</summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct LoadingLayout(RectangleF Head, RectangleF Name) {
  private const float HEAD_HEIGHT = 0.5f; // Of the window, as the others.
  private const float NAME_HEIGHT = 0.1f;
  private const float GAP = 0.07f;

  /// <summary>Returns the layout for a window, which is smaller when the window is narrow.</summary>
  public static LoadingLayout Create(Vector2 size) {
    var unit = MathF.Min(size.Y, size.X);
    var top = (size.Y - (HEAD_HEIGHT + GAP + NAME_HEIGHT) * unit) / 2;
    return new LoadingLayout(Place(LoadingImage.Head, HEAD_HEIGHT, top),
      Place(LoadingImage.Name, NAME_HEIGHT, top + (HEAD_HEIGHT + GAP) * unit));

    RectangleF Place(Rectangle part, float height, float y) {
      var width = height * unit * part.Width / part.Height;
      return new RectangleF(MathF.Round((size.X - width) / 2), MathF.Round(y), MathF.Round(width),
        MathF.Round(height * unit));
    }
  }
}
