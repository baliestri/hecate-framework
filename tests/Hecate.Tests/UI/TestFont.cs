// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.UI;

namespace Hecate.Tests.UI;

/// <summary>Font whose characters are all 10 pixels wide.</summary>
internal static class TestFont {
  internal static Font Create()
    => new(new FontData(new ImageData(64, 64, new byte[64 * 64 * 4]), 16, 12, 16, "abcdefgç ?".ToDictionary(
      character => (int)character,
      character => new Glyph(new RectangleF(8, 8, character == ' ' ? 0 : 8, 12), new Vector2(1, -12), 10))));
}
