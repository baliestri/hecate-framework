// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Sylphie.UI;

/// <summary>Look of an element. Sizes are in pixels of a screen that is 1080 pixels tall.</summary>
/// <remarks>When several states change the same part, the last one in the order of the properties wins.</remarks>
public sealed record Style {
  internal static Style Empty { get; } = new();

  /// <summary>What is behind the content, or null for nothing.</summary>
  public Fill? Background { get; init; }

  /// <summary>Line around the element, over the background, or null for none.</summary>
  public Outline? Outline { get; init; }

  /// <summary>Shadow or glow around the element, below the background, or null for none.</summary>
  public Shadow? Shadow { get; init; }

  /// <summary>Space between the edges and the content.</summary>
  public Padding Padding { get; init; }

  /// <summary>Font of the text, or null for the one of the element outside.</summary>
  public FontFace? Font { get; init; }

  /// <summary>Color of the text, written as 0xRRGGBB, or null for the one of the element outside.</summary>
  public uint? TextColor { get; init; }

  /// <summary>
  ///   Line around the characters, or null for the one of the element outside. A thickness of 0 removes it.
  /// </summary>
  public Outline? TextOutline { get; init; }

  /// <summary>
  ///   Shadow or glow of the characters, or null for the one of the element outside. An opacity of 0 removes it.
  /// </summary>
  public Shadow? TextShadow { get; init; }

  /// <summary>Size in relation to the normal one. It only changes what is drawn, and not the space around.</summary>
  [SuppressMessage("ReSharper", "MemberCanBePrivate.Global", Justification = "A game sets it in its styles.")]
  public float Scale { get; init; } = 1;

  /// <summary>
  ///   Angle of the sides of the background, the outline, and the shadow, in radians, between a negative and a positive
  ///   eighth of a turn. A positive one takes the top to the right. The content and a background with an image stay
  ///   straight.
  /// </summary>
  public float Slant {
    get;
    init => field = ClipShape.VerifySlant(value);
  }

  /// <summary>How much color is left in the element and in everything inside, from 0, gray, to 1.</summary>
  public float Saturation {
    get;
    init => field = VerifySaturation(value);
  } = 1;

  /// <summary>
  ///   How to go from one state to another, or null to do it at once. Fonts and padding always change at once.
  /// </summary>
  public Motion? Motion { get; init; }

  /// <summary>Changes while <see cref="Element.Selected" /> is true.</summary>
  public StyleVariation? Selected { get; init; }

  /// <summary>Changes while the pointer is over a control.</summary>
  public StyleVariation? Hovered { get; init; }

  /// <summary>Changes while the keyboard or the controller is on a control.</summary>
  public StyleVariation? Focused { get; init; }

  /// <summary>Changes while a control is held down, or while the player edits its value.</summary>
  public StyleVariation? Pressed { get; init; }

  /// <summary>Changes while <see cref="Element.Enabled" /> is false for the element or for one outside it.</summary>
  public StyleVariation? Disabled { get; init; }

  /// <summary>Changes while the player holds over the element something that it accepts.</summary>
  public StyleVariation? Targeted { get; init; }

  /// <summary>Returns how much color is left, if it makes sense.</summary>
  /// <exception cref="ArgumentOutOfRangeException">It is not between 0 and 1.</exception>
  internal static float VerifySaturation(float saturation)
    => saturation is >= 0 and <= 1
      ? saturation
      : throw new ArgumentOutOfRangeException(nameof(saturation), saturation, "A saturation goes from 0 to 1.");

  /// <summary>Returns the style with the changes of every current state, the last one over the others.</summary>
  internal Style Resolve(ElementStates states) {
    var style = this;
    Apply(ElementStates.Selected, Selected);
    Apply(ElementStates.Hovered, Hovered);
    Apply(ElementStates.Focused, Focused);
    Apply(ElementStates.Pressed, Pressed);
    Apply(ElementStates.Disabled, Disabled);
    Apply(ElementStates.Targeted, Targeted);
    return style;

    void Apply(ElementStates state, StyleVariation? variation) {
      if (variation is null ||
          !states.HasFlag(state)) { return; }

      style = style with {
        Background = variation.Background ?? style.Background,
        Outline = variation.Outline ?? style.Outline,
        Shadow = variation.Shadow ?? style.Shadow,
        Padding = variation.Padding ?? style.Padding,
        Font = variation.Font ?? style.Font,
        TextColor = variation.TextColor ?? style.TextColor,
        TextOutline = variation.TextOutline ?? style.TextOutline,
        TextShadow = variation.TextShadow ?? style.TextShadow,
        Saturation = variation.Saturation ?? style.Saturation,
        Scale = variation.Scale ?? style.Scale
      };
    }
  }
}
