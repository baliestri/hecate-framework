// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Image that keeps its proportion.</summary>
internal sealed class ImageElement : Element {
  private RectangleF _area;
  private ImageFile? _image;

  internal ImageElement(Binding<ImageFile> image)
    => AddSlot(image, value =>
    {
      _image = value;
      InvalidateMeasure();
    });

  private protected override Vector2 MeasureContent(float width) {
    var size = Screen!.Atlas.GetImage(_image!).Size * Scale;
    if (FixedWidth is null &&
        FixedHeight is { } height) { size *= MathF.Max(0, height - CurrentStyle.Padding.Vertical) * Scale / size.Y; }

    return FixedWidth is not null || size.X > width ? size * (width / size.X) : size;
  }

  private protected override void ArrangeContent(RectangleF area) {
    var size = Screen!.Atlas.GetImage(_image!).Size;
    size *= MathF.Min(area.Width / size.X, area.Height / size.Y);
    _area = new RectangleF(MathF.Round(area.X + (area.Width - size.X) / 2),
      MathF.Round(area.Y + (area.Height - size.Y) / 2), MathF.Round(size.X), MathF.Round(size.Y));
  }

  private protected override void DrawContent(Canvas canvas)
    => canvas.Paint(Screen!.Atlas.GetImage(_image!), _area, Vector4.One);
}
