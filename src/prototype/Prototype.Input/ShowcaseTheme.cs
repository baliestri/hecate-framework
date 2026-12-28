// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>Look of the showcase.</summary>
public static class ShowcaseTheme {
  /// <summary>Space above and below a name inside its key.</summary>
  private const float CAP = 3;

  private readonly static string _font = Path.Combine(AppContext.BaseDirectory, "Assets", "VarelaRound-Regular.ttf");
  private readonly static FontFace _body = new(_font, 24);
  private readonly static FontFace _title = new(_font, 32);

  /// <summary>Distance from the panels to the edges of the window.</summary>
  public static Style Margin { get; } = new() { Padding = 24 };

  /// <summary>Area behind text.</summary>
  public static Style Panel { get; } =
    new() { Background = Fill.Color(0x262B3A, 16), Padding = 20, TextColor = 0xF2F4F8 };

  /// <summary>Name of a panel.</summary>
  public static Style Title { get; } = new() { Font = _title };

  /// <summary>Name of a value.</summary>
  public static Style Caption { get; } = new() { TextColor = 0x9AA3B8 };

  /// <summary>Panel in front of the others.</summary>
  public static Style Dialog { get; } = Panel with { Background = Fill.Color(0x323A50, 16), Padding = 28 };

  /// <summary>Darkens what is behind a dialog.</summary>
  public static Style Veil { get; } = new() { Background = Fill.Color(0x0E1018, 0, 0.6f) };

  /// <summary>Row that only shows something, aligned with the ones that are buttons.</summary>
  public static Style FixedRow { get; } = Caption with { Padding = new Padding(16, 6) };

  /// <summary>Button, and row that is one.</summary>
  public static Style Button { get; } = new() {
    Background = Fill.Color(0x46506E, 10), Padding = new Padding(16, 6), Motion = Motion.Smooth(0.1f),
    Hovered = new StyleVariation { Background = Fill.Color(0x5B688E, 10) },
    Focused = new StyleVariation { Background = Fill.Color(0xF0C460, 10), TextColor = 0x20242F },
    Pressed = new StyleVariation { Background = Fill.Color(0xD29A3C, 10), TextColor = 0x20242F },
    Disabled = new StyleVariation { Background = Fill.Color(0x3A4259, 10), TextColor = 0x6E7892 }
  };

  /// <summary>Text over a scene.</summary>
  public static Style Chip { get; } =
    new() { Background = Fill.Color(0x10131C, 12, 0.8f), Padding = new Padding(16, 10), TextColor = 0xF2F4F8 };

  /// <summary>Heights of a key, from the smallest, and the text for each one.</summary>
  public static IReadOnlyList<(int Height, Style Text)> Sizes { get; } = [
    .. new[] { 16, 24, 32, 48 }.Select(height
      => (height, new Style { Font = new FontFace(_font, height - 2 * CAP) }))
  ];

  /// <summary>Bar of the character.</summary>
  /// <param name="color">Color of the full part.</param>
  public static ProgressStyle CreateBar(uint color)
    => new() {
      Track = new Style { Background = Fill.Color(0x3A4259, 5) },
      Fill = new Style { Background = Fill.Color(color, 5) },
      Thickness = 10
    };

  /// <summary>Shows the commands of the player, where each kind of button has its shape.</summary>
  /// <param name="getLabel">Names a key or a button.</param>
  /// <param name="look">Look of the shapes.</param>
  public static InputPrompts CreatePrompts(Func<ButtonBinding, GamepadFamily, string> getLabel,
    PromptLook look = PromptLook.Default) {
    var cap = new Style { Padding = new Padding(10, CAP) };
    var key = cap with { Padding = new Padding(7, CAP) };
    return look == PromptLook.Default
      ? new InputPrompts(getLabel) {
        Key = key with { Background = PromptFrames.Key },
        Button = cap,
        GetButtonStyle = button => cap with {
          Background = PromptFrames.GetButton(button), Padding = IsLetter(button) ? CAP : cap.Padding
        },
        Spacing = 6
      }
      : new InputPrompts(getLabel) {
        Key = key with { Background = Fill.Color(0x6B4FD8, 6), TextColor = 0xFFFFFF },
        Button = cap with { Background = Fill.Color(0x1F8A70, 15), TextColor = 0xFFFFFF },
        Spacing = 6
      };
  }

  /// <summary>Loads the font, in its sizes, and the shapes and symbols of the commands.</summary>
  public static Atlas CreateAtlas()
    => new([_body, _title, .. Sizes.Select(size => size.Text.Font!)],
      [.. PromptSymbols.Default.Images, .. PromptFrames.Images]);

  /// <summary>Whether a button has so little written on it that it stays a circle.</summary>
  private static bool IsLetter(GamepadButton button)
    => button is GamepadButton.South or GamepadButton.East or GamepadButton.West or GamepadButton.North;
}
