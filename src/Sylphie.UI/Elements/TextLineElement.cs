// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Shows a line that is being written somewhere else.</summary>
internal class TextLineElement(LineEditor editor) : Element {
  private RectangleF _area;

  private protected virtual bool ShowsCaret => true;

  private protected override Vector2 MeasureContent(float width)
    => new(0, MathF.Ceiling(Screen!.Atlas.GetFont(FindFont()).LineHeight * Stretch));

  private protected override void ArrangeContent(RectangleF area)
    => _area = area;

  private protected override void DrawContent(Canvas canvas)
    => editor.Draw(canvas, Screen!.Atlas.GetFont(FindFont()), _area, FindText(), Scale, Stretch, ShowsCaret);
}
