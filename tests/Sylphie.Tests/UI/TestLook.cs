// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>Look of the controls that have a value, in which each part has its color.</summary>
internal static class TestLook {
  internal const uint TRACK = 0x111111;
  internal const uint FILL = 0x222222;
  internal const uint THUMB = 0x333333;
  internal const uint NUMBER = 0x444444;
  internal const uint BACK = 0x555555;
  internal const uint FORWARD = 0x666666;
  internal const uint SELECTED = 0x00FF00;
  internal const uint HOVERED = 0x0000FF;
  internal const uint FOCUSED = 0xFFFF00;
  internal const uint PRESSED = 0xFF00FF;
  internal const uint DISABLED = 0x808080;

  internal static ProgressStyle Progress { get; } = new() { Track = Plain(TRACK), Fill = Plain(FILL), Thickness = 10 };

  internal static ToggleStyle Toggle { get; } = new() {
    Track = Plain(TRACK) with { Selected = Color(SELECTED) }, Thumb = Plain(THUMB), Size = new Vector2(60, 40),
    ThumbSize = new Vector2(20, 20)
  };

  /// <summary>The center of the thumb goes from 20 pixels to 20 pixels before the end.</summary>
  internal static SliderStyle Slider { get; } = new() {
    Track = Plain(TRACK), Fill = Plain(FILL),
    Thumb = Plain(THUMB) with {
      Hovered = Color(HOVERED), Focused = Color(FOCUSED), Pressed = Color(PRESSED), Disabled = Color(DISABLED)
    },
    Thickness = 10, ThumbSize = new Vector2(40, 40)
  };

  /// <summary>Two buttons of 40 pixels, with 100 pixels between them.</summary>
  internal static StepperStyle Stepper { get; } = new() {
    Decrement = Plain(BACK) with { Pressed = Color(PRESSED), Disabled = Color(DISABLED) },
    Value = Plain(NUMBER) with { Focused = Color(FOCUSED), Pressed = Color(PRESSED) },
    Increment = Plain(FORWARD) with { Pressed = Color(PRESSED), Disabled = Color(DISABLED) },
    ButtonSize = new Vector2(40, 40), ValueWidth = 100, Spacing = 0
  };

  internal static Style Plain(uint color)
    => new() { Background = Fill.Color(color) };

  internal static StyleVariation Color(uint color)
    => new() { Background = Fill.Color(color) };

  /// <summary>Returns the only rectangle with a color, or null.</summary>
  internal static UiQuad? Find(IEnumerable<UiQuad> quads, uint color) {
    var found = quads.Where(quad => quad.Color == UiColor.FromRgb(color)).ToArray();
    return found.Length > 0 ? Assert.Single(found) : null;
  }

  /// <summary>Returns what appears of the only rectangle with a color, or null when nothing does.</summary>
  internal static RectangleF? See(IEnumerable<UiQuad> quads, uint color)
    => Find(quads, color) is { } quad ? RectangleF.Intersect(quad.Area, quad.Clip) : null;

  /// <summary>Returns the least garbage of a round, because the runtime itself allocates once in a while.</summary>
  internal static long MeasureGarbage(Action<int> frame) {
    var least = long.MaxValue;
    for (var round = 0; round < 10; round++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var index = 0; index < 50; index++) frame(index);

      least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    return least;
  }
}
