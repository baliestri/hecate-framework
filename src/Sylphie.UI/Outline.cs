// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Line around an element, inside its edges. It follows the corners of the background and takes no space.</summary>
/// <param name="Color">Color written as 0xRRGGBB.</param>
/// <param name="Thickness">Thickness, in pixels of a screen that is 1080 pixels tall.</param>
/// <param name="Opacity">From 0, invisible, to 1.</param>
public sealed record Outline(uint Color, float Thickness, float Opacity = 1) {
  internal OutlineLook Look => new(UiColor.FromRgb(Color, Opacity), Thickness);
}
