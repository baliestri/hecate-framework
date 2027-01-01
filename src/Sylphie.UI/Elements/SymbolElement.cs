// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Symbol that is as tall as a line of text, or as the whole key when it is one.</summary>
internal sealed class SymbolElement : Element {
  private readonly float _extra;
  private readonly InputSymbol _symbol;
  private RectangleF _area;

  /// <param name="symbol">Symbol to draw.</param>
  /// <param name="look">
  ///   Look of the key or the button, which is around a symbol or, when that one is whole, in its place.
  /// </param>
  internal SymbolElement(InputSymbol symbol, Style look) {
    _symbol = symbol;
    Align(Alignment.Center);
    if (!symbol.IsWhole) { return; }

    _extra = look.Padding.Vertical;
    Style(new Style { Font = look.Font });
  }

  private protected override Vector2 MeasureContent(float width) {
    var height = MathF.Ceiling(Screen!.Atlas.GetFont(FindFont()).LineHeight * Stretch) + _extra * Scale;
    var size = Screen.Atlas.GetImage(_symbol.Image).Size;
    return new Vector2(size.X * height / size.Y, height);
  }

  private protected override void ArrangeContent(RectangleF area)
    => _area = new RectangleF(MathF.Round(area.X), MathF.Round(area.Y), MathF.Round(area.Width),
      MathF.Round(area.Height));

  private protected override void DrawContent(Canvas canvas)
    => canvas.Paint(Screen!.Atlas.GetImage(_symbol.Image, _area.Height), _area,
      _symbol.IsMask ? FindText().Color : Vector4.One);
}
