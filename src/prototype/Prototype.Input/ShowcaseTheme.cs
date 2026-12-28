// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>Look of the showcase.</summary>
public static class ShowcaseTheme {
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

  /// <summary>Shows the commands of the player: light keys, and dark and round buttons.</summary>
  /// <param name="getLabel">Names a key or a button.</param>
  public static InputPrompts CreatePrompts(Func<ButtonBinding, GamepadFamily, string> getLabel)
    => new(getLabel) {
      Key = new Style { Background = Fill.Color(0xDDE1EC, 6), Padding = new Padding(8, 2), TextColor = 0x20242F },
      Button = new Style { Background = Fill.Color(0x10131C, 14), Padding = new Padding(8, 2), TextColor = 0xF2F4F8 },
      Spacing = 6
    };

  /// <summary>Loads the font and the symbols of the commands.</summary>
  public static Atlas CreateAtlas()
    => new([_body, _title], PromptSymbols.Default.Images);
}
