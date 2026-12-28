// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI;

/// <summary>How an element is when it is not on the screen. It enters from there and leaves to there.</summary>
public sealed record Transition {
  /// <summary>From 0, invisible, to 1. It includes everything inside the element.</summary>
  public float Opacity { get; init; } = 1;

  /// <summary>Size in relation to the normal one.</summary>
  public float Scale {
    get;
    init
    {
      ArgumentOutOfRangeException.ThrowIfNegative(value);
      field = value;
    }
  } = 1;

  /// <summary>Point of the element that stays in place while the size changes.</summary>
  public Alignment Origin { get; init; } = Alignment.Center;

  /// <summary>Distance from the normal place, in pixels of a screen that is 1080 pixels tall.</summary>
  public Vector2 Offset { get; init; }

  /// <summary>How the element enters.</summary>
  public Motion Motion { get; init; } = Motion.Smooth(0.2f);

  /// <summary>How the element leaves.</summary>
  public Motion Leave { get; init; } = Motion.Smooth(0.1f);

  /// <summary>Changes what the canvas draws, until <see cref="Canvas.PopTransform" />.</summary>
  /// <param name="canvas">Where the element will be drawn.</param>
  /// <param name="area">Normal place of the element.</param>
  /// <param name="presence">From 0, out of the screen, to 1, in the normal place. It may pass a little of 1.</param>
  /// <param name="scale">Size of the interface.</param>
  internal void Push(Canvas canvas, RectangleF area, float presence, float scale) {
    var (row, column) = Math.DivRem((int)Origin, 3);
    var offset = Offset * (scale * (1 - presence));
    canvas.PushTransform(new Vector2(area.X + area.Width * column / 2, area.Y + area.Height * row / 2),
      float.Lerp(Scale, 1, presence),
      // Text that only moves stays sharp.
      new Vector2(MathF.Round(offset.X), MathF.Round(offset.Y)), float.Lerp(Opacity, 1, MathF.Min(presence, 1)));
  }
}
