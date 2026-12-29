// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>Look of a <see cref="Compose.Slider" />. Sizes are in pixels of a screen that is 1080 pixels tall.</summary>
/// <remarks>The parts follow the states of the control, which is <see cref="Style.Pressed" /> while it is edited.</remarks>
public sealed record SliderStyle {
  /// <summary>Line along which the thumb goes.</summary>
  public required Style Track { get; init; }

  /// <summary>Part of the line before the thumb. It is as large as the track, and the rest of it does not appear.</summary>
  public required Style Fill { get; init; }

  /// <summary>Part that the player drags.</summary>
  public required Style Thumb { get; init; }

  /// <summary>Height of the track.</summary>
  public float Thickness { get; init; } = 8;

  /// <summary>Size of the thumb.</summary>
  public Vector2 ThumbSize { get; init; } = new(24, 24);
}
