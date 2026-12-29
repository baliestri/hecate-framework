// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.UI;

namespace Prototype.Audio;

/// <summary>Look of the showcase.</summary>
public static class ShowcaseTheme {
  private readonly static string _font = Path.Combine(AppContext.BaseDirectory, "Assets", "VarelaRound-Regular.ttf");
  private readonly static FontFace _body = new(_font, 24);
  private readonly static FontFace _title = new(_font, 32);

  /// <summary>Space between the panel and the edges of the window.</summary>
  public static Style Margin { get; } = new() { Padding = 24 };

  /// <summary>Area behind the controls.</summary>
  public static Style Panel { get; } =
    new() { Background = Fill.Color(0x262B3A, 16), Padding = 28, TextColor = 0xF2F4F8 };

  /// <summary>Name of a part of the panel.</summary>
  public static Style Title { get; } = new() { Font = _title };

  /// <summary>Text that explains.</summary>
  public static Style Caption { get; } = new() { TextColor = 0x9AA3B8 };

  /// <summary>Space around the text of a row, equal to the one of the buttons.</summary>
  public static Style Cell { get; } = new() { Padding = new Padding(0, 10) };

  /// <summary>Button.</summary>
  public static Style Button { get; } = new() {
    Background = Fill.Color(0x46506E, 10), Padding = new Padding(18, 10), Motion = Motion.Smooth(0.1f),
    Hovered = new StyleVariation { Background = Fill.Color(0x5B688E, 10) },
    Focused = new StyleVariation { Background = Fill.Color(0xF0C460, 10), TextColor = 0x20242F },
    Pressed = new StyleVariation { Background = Fill.Color(0xD29A3C, 10), TextColor = 0x20242F }
  };

  /// <summary>Volume that slides.</summary>
  public static SliderStyle Slider { get; } = new() {
    Track = new Style { Background = Fill.Color(0x10131C, 5) },
    Fill = new Style { Background = Fill.Color(0x7F96E8, 5) },
    Thumb = new Style {
      Background = Fill.Color(0xF2F4F8, 13), Motion = Motion.Smooth(0.1f),
      Hovered = new StyleVariation { Scale = 1.12f },
      Focused = new StyleVariation { Background = Fill.Color(0xF0C460, 13), Scale = 1.12f },
      Pressed = new StyleVariation { Background = Fill.Color(0xD29A3C, 13), Scale = 1.2f }
    },
    Thickness = 10, ThumbSize = new Vector2(26, 26)
  };

  /// <summary>Loads the font.</summary>
  public static Atlas CreateAtlas()
    => new([_body, _title], []);
}
