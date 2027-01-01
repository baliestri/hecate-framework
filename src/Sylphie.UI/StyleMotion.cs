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
  private float _scale;
  private ShadowLook? _shadow;
  private Vector4? _textColor;

  /// <summary>How much of the change happened. It may pass a little of 1.</summary>
  private float Progress => _motion?.GetProgress(_elapsed) ?? 1;

  /// <summary>Starts from what is on the screen now.</summary>
  /// <param name="motion">How to go to the next style.</param>
  /// <param name="previous">Style that the element was going to.</param>
  /// <param name="outerColor">Color of the text around the element.</param>
  internal void Start(Motion motion, Style previous, Vector4 outerColor)
    => (_fill, _outline, _shadow, _textColor, _scale, _motion, _elapsed) = (GetFill(previous), GetOutline(previous),
      GetShadow(previous),
      _motion is null ? ToColor(previous) : GetTextColor(previous, outerColor), GetScale(previous), motion, 0);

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

  internal float GetScale(Style style)
    => _motion is null ? style.Scale : float.Lerp(_scale, style.Scale, Progress);

  /// <summary>Returns the color of the text, which is the one around the element where the style has none.</summary>
  internal Vector4 GetTextColor(Style style, Vector4 outerColor) {
    var color = ToColor(style) ?? outerColor;
    return _motion is null ? color : Vector4.Lerp(_textColor ?? outerColor, color, MathF.Min(Progress, 1));
  }

  private static Vector4? ToColor(Style style)
    => style.TextColor is { } color ? UiColor.FromRgb(color) : null;
}
