// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Places its children over each other, all in the same space.</summary>
internal sealed class StackElement(IEnumerable<Element?> children) : ContainerElement(children) {
  private protected override Vector2 MeasureContent(float width) {
    var size = Vector2.Zero;
    foreach (var item in Children) size = Vector2.Max(size, item.Measure(width));

    return size;
  }

  private protected override void ArrangeContent(RectangleF area) {
    foreach (var item in Children) item.Arrange(area);
  }
}
