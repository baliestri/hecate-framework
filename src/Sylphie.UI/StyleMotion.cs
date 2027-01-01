// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>Follows the look of an element while it changes from one style to another.</summary>
internal sealed class StyleMotion {
  private float _elapsed;
  private FillLook? _fill;
  private Motion? _motion;
  private OutlineLook? _outline;
  private float _saturation;
  private float _scale;
  private ShadowLook? _shadow;
  private Style? _start;
  private TextLook _text;

  /// <summary>How much of the change happened. It may pass a little of 1.</summary>
  private float Progress => _motion?.GetProgress(_elapsed) ?? 1;

  /// <summary>Starts from what is on the screen now.</summary>
  /// <param name="motion">How to go to the next style.</param>
  /// <param name="previous">Style that the element was going to.</param>
  /// <param name="outer">Look of the text around the element.</param>
  internal void Start(Motion motion, Style previous, TextLook outer) {
    _text = GetText(previous, outer);
    // What the style does not have goes on with the text around the element, which may also be changing.
    _start = _motion is null ? previous : null;
    (_fill, _outline, _shadow, _scale) =
      (GetFill(previous), GetOutline(previous), GetShadow(previous), GetScale(previous));
    _saturation = GetSaturation(previous);
    (_motion, _elapsed) = (motion, 0);
  }

  /// <summary>Goes to the end.</summary>
  internal void Stop()
    => _motion = null;

  /// <summary>Returns whether there is still something to change.</summary>
  internal bool Advance(float seconds) {
    _elapsed += seconds;
    if (_motion is null ||
        _elapsed >= _motion.Seconds) { Stop(); }

    return _motion is not null;
  }

  internal FillLook? GetFill(Style style)
    => _motion is null
      ? style.Background?.Look
      : FillLook.Mix(_fill, style.Background?.Look, MathF.Min(Progress, 1));

  internal OutlineLook? GetOutline(Style style)
    => _motion is null
      ? style.Outline?.Look
      : OutlineLook.Mix(_outline, style.Outline?.Look, MathF.Min(Progress, 1));

  internal ShadowLook? GetShadow(Style style)
    => _motion is null
      ? style.Shadow?.Look
      : ShadowLook.Mix(_shadow, style.Shadow?.Look, MathF.Min(Progress, 1));

  internal float GetSaturation(Style style)
    => _motion is null ? style.Saturation : float.Lerp(_saturation, style.Saturation, MathF.Min(Progress, 1));

  internal float GetScale(Style style)
    => _motion is null ? style.Scale : float.Lerp(_scale, style.Scale, Progress);

  /// <summary>Returns the look of the text, which is the one around the element where the style has none.</summary>
  internal TextLook GetText(Style style, TextLook outer) {
    var text = outer.Inside(style);
    if (_motion is null) { return text; }

    var start = _start is null ? _text : outer.Inside(_start);
    var amount = MathF.Min(Progress, 1);
    return new TextLook(Vector4.Lerp(start.Color, text.Color, amount),
      OutlineLook.Mix(start.Outline, text.Outline, amount), ShadowLook.Mix(start.Shadow, text.Shadow, amount));
  }
}
