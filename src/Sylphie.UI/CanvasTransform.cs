// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Change in what a canvas draws, with every one around it already included.</summary>
/// <param name="Scale">Size in relation to the normal one.</param>
/// <param name="Offset">Where the top left of the window goes, in pixels.</param>
/// <param name="Opacity">From 0, invisible, to 1.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct CanvasTransform(float Scale, Vector2 Offset, float Opacity) {
  internal static CanvasTransform None { get; } = new(1, Vector2.Zero, 1);

  internal Vector2 Apply(Vector2 point)
    => point * Scale + Offset;

  internal RectangleF Apply(RectangleF area)
    => this == None
      ? area
      : new RectangleF(area.X * Scale + Offset.X, area.Y * Scale + Offset.Y, area.Width * Scale, area.Height * Scale);
}
