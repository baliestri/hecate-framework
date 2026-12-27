// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Look of the showcase. Every style and every motion is here.</summary>
public static class ShowcaseTheme {
  private readonly static string _font = Path.Combine(AppContext.BaseDirectory, "Assets", "VarelaRound-Regular.ttf");
  private readonly static FontFace _body = new(_font, 24);
  private readonly static FontFace _title = new(_font, 34);
  private readonly static FontFace _small = new(_font, 20);

  /// <summary>Distance from what is inside to the edges of the window, or of a game.</summary>
  public static Style Margin { get; } = new() { Padding = 24 };

  /// <summary>Area behind text.</summary>
  public static Style Panel { get; } =
    new() { Background = Fill.Color(0x262B3A, 16), Padding = 24, TextColor = 0xF2F4F8 };

  /// <summary>Area inside a panel.</summary>
  public static Style Well { get; } = new() { Background = Fill.Color(0x1B1F2B, 12), Padding = 12 };

  /// <summary>Panel in front of the others.</summary>
  public static Style Dialog { get; } = Panel with { Background = Fill.Color(0x323A50, 16), Padding = 28 };

  /// <summary>Darkens what is behind a dialog.</summary>
  public static Style Veil { get; } = new() { Background = Fill.Color(0x0E1018, 0, 0.6f) };

  /// <summary>Name of a page.</summary>
  public static Style Title { get; } = new() { Font = _title };

  /// <summary>Name of a part of a page.</summary>
  public static Style Caption { get; } = new() { Font = _small, TextColor = 0x9AA3B8 };

  /// <summary>Explanation that appears over the rest.</summary>
  public static Style Note { get; } = new() {
    Background = Fill.Color(0x0E1018, 8), Padding = new Padding(14, 8), Font = _small, TextColor = 0xF2F4F8
  };

  /// <summary>Notice that something is wrong.</summary>
  public static Style Warning { get; } = Panel with { Background = Fill.Color(0xA8443C, 16), Padding = 16 };

  /// <summary>Part of a bar that is full.</summary>
  public static Style FullSegment { get; } =
    new() { Background = Fill.Color(0x6FC97B, 4), Motion = Motion.Smooth(0.3f) };

  /// <summary>Part of a bar that is full while little is left.</summary>
  public static Style LowSegment { get; } = FullSegment with { Background = Fill.Color(0xF07F6A, 4) };

  /// <summary>Part of a bar that is empty.</summary>
  public static Style EmptySegment { get; } = FullSegment with { Background = Fill.Color(0x1B1F2B, 4) };

  /// <summary>Button with text, in every state.</summary>
  public static Style Button { get; } = new() {
    Background = Fill.Color(0x46506E, 10), Padding = new Padding(16, 10), Motion = Motion.Smooth(0.1f),
    Selected = new StyleVariation { Background = Fill.Color(0x5A6BA8, 10) },
    Hovered = new StyleVariation { Background = Fill.Color(0x5B688E, 10) },
    Focused = new StyleVariation { Outline = new Outline(0xF0C460, 3) },
    Pressed = new StyleVariation { Scale = 0.96f },
    Disabled = new StyleVariation { Background = Fill.Color(0x3A4259, 10), TextColor = 0x6E7892 }
  };

  /// <summary>Button with a picture, which grows when the player is at it.</summary>
  public static Style Slot { get; } = Button with {
    Padding = 12,
    Hovered = new StyleVariation { Background = Fill.Color(0x5B688E, 10), Scale = 1.06f },
    Focused = new StyleVariation { Outline = new Outline(0xF0C460, 3), Scale = 1.06f },
    Targeted = new StyleVariation { Background = Fill.Color(0x4E7D5B, 10), Outline = new Outline(0x7FE09A, 3) }
  };

  /// <summary>Field where the player writes.</summary>
  public static Style Field { get; } = Button with {
    Background = Fill.Color(0x1B1F2B, 10), Hovered = new StyleVariation { Background = Fill.Color(0x222838, 10) },
    Pressed = null
  };

  /// <summary>Key of the keyboard on the screen.</summary>
  public static Style Key { get; } = Button with { Padding = 0 };

  /// <summary>Appears and disappears in its place.</summary>
  public static Transition Fade { get; } = new() { Opacity = 0, Motion = Motion.Smooth(0.15f) };

  /// <summary>Page that comes from the right.</summary>
  public static Transition Slide { get; } =
    new() { Opacity = 0, Offset = new Vector2(48, 0), Motion = Motion.Smooth(0.2f), Leave = Motion.Smooth(0.08f) };

  /// <summary>Keyboard that comes from below.</summary>
  public static Transition Rise { get; } =
    new() { Opacity = 0, Offset = new Vector2(0, 60), Motion = Motion.Smooth(0.2f), Leave = Motion.Smooth(0.1f) };

  /// <summary>Dialog that grows a little past its size.</summary>
  public static Transition Pop { get; } =
    new() { Opacity = 0, Scale = 0.9f, Motion = Motion.Bounce(0.22f), Leave = Motion.Smooth(0.1f) };

  /// <summary>Row that goes to a new place.</summary>
  public static Motion Rearrange { get; } = Motion.Bounce(0.25f);

  /// <summary>Content that follows the wheel and the focus.</summary>
  public static Motion Scroll { get; } = Motion.Smooth(0.15f);

  /// <summary>Loads the font, in its sizes, and the pictures.</summary>
  public static Atlas CreateAtlas()
    => new([_body, _title, _small], ShapePictures.All);
}
