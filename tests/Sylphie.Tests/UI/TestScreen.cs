// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>Screen of 1920 × 1080 pixels, where a pixel of the interface is one of the window.</summary>
internal sealed class TestScreen {
  internal readonly static FontFace Face = new("VarelaRound-Regular.ttf", 20);
  internal readonly static FontFace LargeFace = new("VarelaRound-Regular.ttf", 40);
  private readonly Canvas _canvas;
  private Vector2 _size = new(1920, 1080);

  internal TestScreen(Func<Element> compose, params IEnumerable<ImageFile> images) {
    Atlas = new Atlas([Face, LargeFace], images);
    Atlas.Update(_size.Y, 0);
    _canvas = new Canvas(Atlas);
    Screen = new Screen(compose);
    Screen.Open(Atlas);
  }

  internal Atlas Atlas { get; }

  internal Screen Screen { get; }

  internal static Element Box(float width, float height)
    => Fill().Width(width).Height(height);

  /// <summary>Element that is as large as the space.</summary>
  internal static Element Fill()
    => Compose.Stack().Style(new Style { Background = Sylphie.UI.Fill.Color(0xFF0000) });

  internal void Resize(float width, float height) {
    _size = new Vector2(width, height);
    Atlas.Update(height, 1);
    Atlas.Update(height, 1);
  }

  internal IReadOnlyList<UiQuad> Draw() {
    Screen.Update(_size);
    _canvas.Begin(_size);
    Screen.Draw(_canvas);
    return _canvas.Quads;
  }

  /// <summary>Areas of what was drawn, as X, Y, width, and height.</summary>
  internal RectangleF[] GetAreas()
    => [.. Draw().Select(quad => quad.Area)];
}
