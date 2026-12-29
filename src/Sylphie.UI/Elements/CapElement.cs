// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Key or button around a name or a symbol. It is at least as wide as tall, so that it can be a circle.</summary>
/// <param name="content">Name or symbol.</param>
/// <param name="isSymbol">
///   Whether the content is a symbol, which has the same space at the sides as above. The wider one is for names.
/// </param>
internal sealed class CapElement(Element content, bool isSymbol) : StackElement([content]) {
  private protected override Vector2 MeasureContent(float width) {
    var size = base.MeasureContent(width);
    var padding = CurrentStyle.Padding;
    var difference = (padding.Vertical - padding.Horizontal) * Scale;
    return size with { X = MathF.Max(isSymbol ? MathF.Max(0, size.X + difference) : size.X, size.Y + difference) };
  }
}
