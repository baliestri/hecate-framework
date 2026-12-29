// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>Look of a <see cref="Compose.Toggle" />. Sizes are in pixels of a screen that is 1080 pixels tall.</summary>
/// <remarks>The parts follow the states of the control, which is <see cref="Style.Selected" /> while it is on.</remarks>
public sealed record ToggleStyle {
  /// <summary>Area along which the thumb goes.</summary>
  public required Style Track { get; init; }

  /// <summary>Part that is at the left while the control is off, and at the right while it is on.</summary>
  public required Style Thumb { get; init; }

  /// <summary>Size of the track.</summary>
  public Vector2 Size { get; init; } = new(56, 32);

  /// <summary>Size of the thumb. What is left of the height of the track also separates it from the sides.</summary>
  public Vector2 ThumbSize { get; init; } = new(24, 24);

  /// <summary>How the thumb goes from one side to the other, or null to do it at once.</summary>
  public Motion? Slide { get; init; }
}
