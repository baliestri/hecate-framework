// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>Look of a <see cref="Compose.Stepper" />. Sizes are in pixels of a screen that is 1080 pixels tall.</summary>
/// <remarks>
///   Each button has its own <see cref="Style.Hovered" /> and <see cref="Style.Pressed" />, and is
///   <see cref="Style.Disabled" /> at its limit. The value is <see cref="Style.Pressed" /> while it is edited.
/// </remarks>
public sealed record StepperStyle {
  /// <summary>Button that takes a step back.</summary>
  public required Style Decrement { get; init; }

  /// <summary>Area of the number.</summary>
  public required Style Value { get; init; }

  /// <summary>Button that takes a step forward.</summary>
  public required Style Increment { get; init; }

  /// <summary>Text of the button that takes a step back. Leave it empty when the style has an image.</summary>
  public string DecrementText { get; init; } = "-";

  /// <summary>Text of the button that takes a step forward. Leave it empty when the style has an image.</summary>
  public string IncrementText { get; init; } = "+";

  /// <summary>Size of each button.</summary>
  public Vector2 ButtonSize { get; init; } = new(40, 40);

  /// <summary>Smallest width of the area of the number, so that the buttons stay in place while it changes.</summary>
  public float ValueWidth { get; init; } = 64;

  /// <summary>Space between the number and the buttons.</summary>
  public float Spacing { get; init; } = 4;
}
