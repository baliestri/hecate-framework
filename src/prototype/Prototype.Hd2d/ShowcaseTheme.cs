// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;
using FontAtlas = Sylphie.UI.Atlas;

namespace Prototype.Hd2d;

/// <summary>Look of the panel.</summary>
public static class ShowcaseTheme {
  private readonly static string _font = Path.Combine(AppContext.BaseDirectory, "Assets", "VarelaRound-Regular.ttf");
  private readonly static FontFace _body = new(_font, 21);
  private readonly static FontFace _title = new(_font, 28);

  /// <summary>Space between the panel and the edges of the window.</summary>
  public static Style Margin { get; } = new() { Padding = 24 };

  /// <summary>Area behind the controls.</summary>
  public static Style Panel { get; } = new() {
    Background = Fill.Color(0x1B202C, 14), Padding = 20, TextColor = 0xF2F4F8, Font = _body
  };

  /// <summary>Name of the panel.</summary>
  public static Style Title { get; } = new() { Font = _title };

  /// <summary>Text that explains.</summary>
  public static Style Caption { get; } = new() { TextColor = 0x9AA3B8 };

  /// <summary>Button, which stays marked while it is the current choice.</summary>
  public static Style Button { get; } = new() {
    Background = Fill.Color(0x38415A, 8), Padding = new Padding(12, 8), Motion = Motion.Smooth(0.1f),
    Selected = new StyleVariation { Background = Fill.Color(0x4F74D9, 8) },
    Hovered = new StyleVariation { Background = Fill.Color(0x5B688E, 8) },
    Focused = new StyleVariation { Outline = new Outline(0xF0C460, 3) },
    Pressed = new StyleVariation { Background = Fill.Color(0xD29A3C, 8), TextColor = 0x20242F }
  };

  /// <summary>Area with the pages.</summary>
  public static Style Pages { get; } = new() { Background = Fill.Color(0x0C0F16, 10), Padding = 4 };

  /// <summary>Button of a page, which looks like a part of the panel, and not like an answer.</summary>
  public static Style Page { get; } = new() {
    Background = Fill.Color(0x0C0F16, 7), Padding = new Padding(12, 7), TextColor = 0x9AA3B8,
    Motion = Motion.Smooth(0.1f),
    Selected = new StyleVariation { Background = Fill.Color(0x2A3145, 7), TextColor = 0xF2F4F8 },
    Hovered = new StyleVariation { Background = Fill.Color(0x38415A, 7) },
    Focused = new StyleVariation { Outline = new Outline(0xF0C460, 3) },
    Pressed = new StyleVariation { Background = Fill.Color(0xD29A3C, 7), TextColor = 0x20242F }
  };

  /// <summary>Value that slides.</summary>
  public static SliderStyle Slider { get; } = new() {
    Track = new Style { Background = Fill.Color(0x0C0F16, 4) },
    Fill = new Style { Background = Fill.Color(0x4F74D9, 4) },
    Thumb = new Style {
      Background = Fill.Color(0xF2F4F8, 11), Motion = Motion.Smooth(0.1f),
      Hovered = new StyleVariation { Scale = 1.12f },
      Focused = new StyleVariation { Background = Fill.Color(0xF0C460, 11), Scale = 1.12f },
      Pressed = new StyleVariation { Background = Fill.Color(0xD29A3C, 11), Scale = 1.2f }
    },
    Thickness = 8, ThumbSize = new Vector2(22, 22)
  };

  /// <summary>Loads the font, and the symbols of the buttons of controllers.</summary>
  public static FontAtlas CreateAtlas()
    => new([_body, _title], [.. PromptSymbols.Default.Images]);

  /// <summary>Returns how to show what to press.</summary>
  /// <param name="getLabel">Names the keys and the buttons.</param>
  public static InputPrompts CreatePrompts(Func<ButtonBinding, GamepadFamily, string> getLabel) {
    var cap = new Style { Background = Fill.Color(0x38415A, 6), Padding = new Padding(8, 3), TextColor = 0xF2F4F8 };
    return new InputPrompts(getLabel) { Key = cap, Button = cap };
  }
}
