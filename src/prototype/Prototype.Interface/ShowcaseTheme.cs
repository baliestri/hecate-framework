// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Interface;

/// <summary>Look of the showcase. Every style and every motion is here.</summary>
public static class ShowcaseTheme {
  private const string FONT = "Assets/VarelaRound-Regular.ttf";
  private const float HEALTH_SLANT = 0.35f;
  private readonly static Style _cap = new() { Padding = new Padding(8, 3) };
  private readonly static FontFace _body = new(FONT, 24);
  private readonly static FontFace _title = new(FONT, 34) { Reach = 6 };
  private readonly static FontFace _small = new(FONT, 20);
  private readonly static FontFace _hud = new(FONT, 22) { Reach = 6 };
  private readonly static Outline _healthEdge = new(0xDCE3F7, 3);
  private readonly static Shadow _hudShadow = new(0x05070F, 14, new Vector2(0, 6), Opacity: 0.5f);
  private readonly static Shadow _raised = new(0x000000, 26, new Vector2(0, 12), Opacity: 0.55f);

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

  /// <summary>Text in front of something with many colors, before it has anything to separate it from them.</summary>
  public static Style OverStripes { get; } = Title with { TextColor = 0xFFFFFF };

  /// <summary>Text with a line around each character.</summary>
  public static Style Outlined { get; } = OverStripes with { TextOutline = new Outline(0x10131C, 3) };

  /// <summary>Text over a copy of itself.</summary>
  public static Style Lifted { get; } =
    OverStripes with { TextShadow = new Shadow(0x10131C, 0, new Vector2(3, 3), Opacity: 0.7f) };

  /// <summary>Text that darkens what is behind it.</summary>
  public static Style Shaded { get; } =
    OverStripes with { TextShadow = new Shadow(0x10131C, 5, new Vector2(0, 2), 1, 0.9f) };

  /// <summary>Text with a line around each character, which shines.</summary>
  public static Style Glowing { get; } = OverStripes with {
    TextColor = 0xFFF1CC, TextOutline = new Outline(0x9C5F2C, 2), TextShadow = new Shadow(0xF0C460, 4, Spread: 2)
  };

  /// <summary>Name of a part of a page.</summary>
  public static Style Caption { get; } = new() { Font = _small, TextColor = 0x9AA3B8 };

  /// <summary>Explanation that appears over the rest.</summary>
  public static Style Note { get; } = new() {
    Background = Fill.Color(0x0E1018, 8), Padding = new Padding(14, 8), Font = _small, TextColor = 0xF2F4F8
  };

  /// <summary>Text directly over a game, which has any color.</summary>
  public static Style HudText { get; } = new() {
    Font = _hud, TextColor = 0xFFFFFF, TextOutline = new Outline(0x10172B, 2),
    TextShadow = new Shadow(0x10172B, 3, new Vector2(0, 2), 1, 0.6f)
  };

  /// <summary>What matters most of the text over a game.</summary>
  public static Style HudTitle { get; } = HudText with { Font = _title, TextOutline = new Outline(0x10172B, 3) };

  /// <summary>Warning over a game, which shines.</summary>
  public static Style HudWarning { get; } = HudTitle with {
    TextColor = 0xFFE3DC, TextOutline = new Outline(0x7A1F22, 2), TextShadow = new Shadow(0xFF5A4A, 4, Spread: 2)
  };

  /// <summary>What happened, over a darkness that ends after the text.</summary>
  public static Style HudNotice { get; } = new() {
    Background = Fill.Gradient(0x10172B, 0x10172B, FillDirection.Right, 8, 0.85f, 0), Padding = new Padding(16, 8),
    Font = _small, TextColor = 0xF2F4F8
  };

  /// <summary>Slanted bar with the health.</summary>
  public static ProgressStyle Health { get; } = CreateHealth(0x9CE58C, 0x2F8F56, _hudShadow);

  /// <summary>Bar with the health while little is left, which shines.</summary>
  public static ProgressStyle LowHealth { get; } =
    CreateHealth(0xFF9A7A, 0xC4342F, new Shadow(0xFF5A4A, 22, Spread: 2, Opacity: 0.9f));

  /// <summary>Button of a game. It is gray while the player cannot use it.</summary>
  public static Style Action { get; } = new() {
    Background = Fill.Gradient(0x33406B, 0x141A30, radius: 18), Padding = 4, Outline = new Outline(0x7C8BC0, 2),
    Shadow = _hudShadow, Motion = Motion.Smooth(0.12f),
    Hovered = new StyleVariation { Background = Fill.Gradient(0x4A5A92, 0x1D2646, radius: 18), Scale = 1.05f },
    Focused = new StyleVariation { Outline = new Outline(0xF0C460, 4), Scale = 1.05f },
    Pressed = new StyleVariation { Scale = 0.95f },
    Disabled = new StyleVariation { Saturation = 0 }
  };

  /// <summary>Darkness over an action, for the time that is left.</summary>
  public static ProgressStyle Cooldown { get; } =
    new() { Track = new Style(), Fill = new Style { Background = Fill.Color(0x0B0F1E, 0, 0.72f) } };

  /// <summary>Round map.</summary>
  public static Style Map { get; } = new() {
    Background = Fill.Gradient(0x33406B, 0x141A30, radius: 100), Shadow = _hudShadow
  };

  /// <summary>Line around the map.</summary>
  public static Style MapRim { get; } =
    new() { Background = Fill.Color(0, 100, 0), Outline = new Outline(0x7C8BC0, 4) };

  /// <summary>Place of the player in the map.</summary>
  public static Style MapCenter { get; } =
    new() { Background = Fill.Color(0xFFFFFF, 7), Outline = new Outline(0x10172B, 2) };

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

  /// <summary>Light part of something with stripes, over which transparency is easy to see.</summary>
  public static Style LightStripe { get; } = new() { Background = Fill.Color(0xC9D2E8) };

  /// <summary>Dark part of something with stripes.</summary>
  public static Style DarkStripe { get; } = new() { Background = Fill.Color(0x46506E) };

  /// <summary>Panel through which what is behind appears, but not its own shadow.</summary>
  public static Style Glass { get; } = new() {
    Background = Fill.Gradient(0x262B3A, 0x262B3A, radius: 14, fromOpacity: 0.35f, toOpacity: 0.8f),
    Shadow = new Shadow(0x000000, 18, new Vector2(0, 8), Opacity: 0.6f)
  };

  /// <summary>Card that rises when the player is at it, and shines when it is the chosen one.</summary>
  public static Style Card { get; } = new() {
    Background = Fill.Gradient(0x5A6790, 0x3C4562, radius: new Corners(18, 6, 18, 6)), Padding = new Padding(26, 18),
    Shadow = new Shadow(0x000000, 10, new Vector2(0, 4), Opacity: 0.4f), Motion = Motion.Smooth(0.2f),
    Selected = new StyleVariation {
      Background = Fill.Gradient(0xE0A94A, 0x9C5F2C, radius: new Corners(18, 6, 18, 6)),
      Shadow = new Shadow(0xF0C460, 24, Spread: 1, Opacity: 0.7f)
    },
    Hovered = new StyleVariation { Shadow = _raised, Scale = 1.05f },
    Focused = new StyleVariation { Outline = new Outline(0xFFF1CC, 3), Shadow = _raised, Scale = 1.05f },
    Pressed = new StyleVariation { Shadow = new Shadow(0x000000, 4, new Vector2(0, 1), Opacity: 0.5f), Scale = 0.98f },
    Disabled = new StyleVariation {
      Background = Fill.Color(0x343B50, new Corners(18, 6, 18, 6)), Shadow = new Shadow(0x000000, 0, Opacity: 0),
      TextColor = 0x6E7892
    }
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

  /// <summary>Every font, for the atlas.</summary>
  public static IReadOnlyList<FontFace> Fonts { get; } = [_body, _title, _small, _hud];

  /// <summary>The pictures and the symbols of the commands, for the atlas.</summary>
  public static IReadOnlyList<ImageFile> Images { get; } =
    [.. ShapePictures.All, .. PromptSymbols.Default.Images, .. PromptFrames.Images];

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

  private static ProgressStyle CreateHealth(uint top, uint bottom, Shadow shadow)
    => new() {
      Track = new Style {
        Background = Fill.Gradient(0x10172B, 0x27304F), Outline = _healthEdge, Shadow = shadow,
        Slant = HEALTH_SLANT, Motion = Motion.Smooth(0.3f)
      },
      Fill = new Style {
        Background = Fill.Gradient(top, bottom), Outline = _healthEdge, Slant = HEALTH_SLANT,
        Motion = Motion.Smooth(0.3f)
      },
      Thickness = 34
    };
}
