// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>
///   Shadow of an element, which follows the corners of the background and takes no space. Without an offset, and with a
///   light color, it is a glow. Sizes are in pixels of a screen that is 1080 pixels tall.
/// </summary>
/// <param name="Color">Color written as 0xRRGGBB.</param>
/// <param name="Blur">Distance from the edges at which it disappears, or 0 for a sharp one.</param>
/// <param name="Offset">Distance from the element.</param>
/// <param name="Spread">How much larger than the element it is, at each side. A negative one makes it smaller.</param>
/// <param name="Opacity">From 0, invisible, to 1.</param>
public sealed record Shadow(uint Color, float Blur, Vector2 Offset = default, float Spread = 0, float Opacity = 1) {
  /// <summary>Distance from the edges at which it disappears, or 0 for a sharp one.</summary>
  public float Blur { get; init => field = VerifyBlur(value); } = VerifyBlur(Blur);

  /// <summary>Distance from the element.</summary>
  public Vector2 Offset { get; init => field = VerifyOffset(value); } = VerifyOffset(Offset);

  /// <summary>How much larger than the element it is, at each side. A negative one makes it smaller.</summary>
  public float Spread { get; init => field = VerifySpread(value); } = VerifySpread(Spread);

  internal ShadowLook Look => new(UiColor.FromRgb(Color, Opacity), Blur, Offset, Spread);

  internal static float VerifyBlur(float blur)
    => blur >= 0 && float.IsFinite(blur)
      ? blur
      : throw new ArgumentOutOfRangeException(nameof(blur), blur, "The blur must be finite, and not negative.");

  internal static Vector2 VerifyOffset(Vector2 offset)
    => float.IsFinite(offset.X) && float.IsFinite(offset.Y)
      ? offset
      : throw new ArgumentOutOfRangeException(nameof(offset), offset, "The offset must be finite.");

  internal static float VerifySpread(float spread)
    => float.IsFinite(spread)
      ? spread
      : throw new ArgumentOutOfRangeException(nameof(spread), spread, "The spread must be finite.");
}
