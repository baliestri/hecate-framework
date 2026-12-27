// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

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

  /// <summary>Loads the font.</summary>
  public static Atlas CreateAtlas()
    => new([_body, _title], []);
}
