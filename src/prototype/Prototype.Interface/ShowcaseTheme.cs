// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Look of the showcase. Every style and every motion is here.</summary>
public static class ShowcaseTheme {
  private readonly static Style _cap = new() { Padding = new Padding(8, 3) };
  private readonly static string _font = Path.Combine(AppContext.BaseDirectory, "Assets", "VarelaRound-Regular.ttf");
  private readonly static FontFace _body = new(_font, 24);
  private readonly static FontFace _title = new(_font, 34);
  private readonly static FontFace _small = new(_font, 20);

  /// <summary>Line along which something goes.</summary>
  private readonly static Style _groove = new() { Background = Fill.Color(0x10131C, 8) };

  /// <summary>Distance from what is inside to the edges of the window, or of a game.</summary>
  public static Style Margin { get; } = new() { Padding = 24 };

  /// <summary>Area behind text.</summary>
  public static Style Panel { get; } =
    new() { Background = Fill.Color(0x262B3A, 16), Padding = 24, TextColor = 0xF2F4F8 };

  /// <summary>Area inside a panel.</summary>
  public static Style Well { get; } = new() { Background = Fill.Color(0x1B1F2B, 12), Padding = 12 };

  /// <summary>Area of a panel with controls that belong together.</summary>
  public static Style Group { get; } = Well with { Padding = 20 };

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

  /// <summary>Value that slides. Its thumb is yellow while the player holds it.</summary>
  public static SliderStyle Slider { get; } = new() {
    Track = _groove,
    Fill = new Style {
      Background = Fill.Color(0x7F96E8, 5), Disabled = new StyleVariation { Background = Fill.Color(0x4A5268, 5) }
    },
    Thumb = new Style {
      Background = Fill.Color(0xF2F4F8, 13), Motion = Motion.Smooth(0.1f),
      Hovered = new StyleVariation { Scale = 1.12f },
      Focused = new StyleVariation { Outline = new Outline(0xF0C460, 4), Scale = 1.12f },
      Pressed = new StyleVariation { Background = Fill.Color(0xF0C460, 13), Scale = 1.2f },
      Disabled = new StyleVariation { Background = Fill.Color(0x6E7892, 13) }
    },
    Thickness = 10, ThumbSize = new Vector2(26, 26)
  };

  /// <summary>Choice between on and off.</summary>
  public static ToggleStyle Toggle { get; } = new() {
    Track = new Style {
      Background = Fill.Color(0x46506E, 17), Motion = Motion.Smooth(0.15f),
      Selected = new StyleVariation { Background = Fill.Color(0x7F96E8, 17) },
      Focused = new StyleVariation { Outline = new Outline(0xF0C460, 3) },
      Pressed = new StyleVariation { Scale = 0.96f }
    },
    Thumb = new Style { Background = Fill.Color(0xF2F4F8, 12) }, Size = new Vector2(62, 34),
    ThumbSize = new Vector2(24, 24), Slide = Motion.Smooth(0.15f)
  };

  /// <summary>Number between two buttons.</summary>
  public static StepperStyle Stepper { get; } = new() {
    Decrement = Button with { Padding = 0, Focused = null },
    Value = new Style {
      Background = Fill.Color(0x10131C, 10), Focused = Button.Focused,
      Pressed = new StyleVariation { Background = Fill.Color(0x5A4A22, 10) },
      Disabled = new StyleVariation { TextColor = 0x6E7892 }
    },
    Increment = Button with { Padding = 0, Focused = null }, ButtonSize = new Vector2(44, 44), ValueWidth = 72,
    Spacing = 6
  };

  /// <summary>Bar that shows a value.</summary>
  public static ProgressStyle Progress { get; } = new() {
    Track = _groove, Fill = new Style { Background = Fill.Color(0x6FC97B, 8) }, Thickness = 16
  };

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

  /// <summary>Shows the commands of the player, where each kind of button has its shape.</summary>
  /// <param name="getLabel">Names a key or a button.</param>
  public static InputPrompts CreatePrompts(Func<ButtonBinding, GamepadFamily, string> getLabel)
    => new(getLabel) {
      Key = _cap with { Background = PromptFrames.Key },
      Button = _cap,
      GetButtonStyle = button => _cap with {
        Background = PromptFrames.GetButton(button),
        Padding = button is GamepadButton.South or GamepadButton.East or GamepadButton.West or GamepadButton.North
          ? 3
          : _cap.Padding
      },
      Spacing = 6
    };

  /// <summary>Loads the font, in its sizes, the pictures, and the symbols of the commands.</summary>
  public static Atlas CreateAtlas()
    => new([_body, _title, _small],
      [.. ShapePictures.All, .. PromptSymbols.Default.Images, .. PromptFrames.Images]);
}
