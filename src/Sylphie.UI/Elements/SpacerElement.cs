// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Empty space.</summary>
internal sealed class SpacerElement : Element {
  private protected override Vector2 MeasureContent(float width)
    => Vector2.Zero;
}
