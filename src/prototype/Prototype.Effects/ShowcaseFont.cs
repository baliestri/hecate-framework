// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.UI;

namespace Prototype.Effects;

/// <summary>Font of what the showcase writes over the scene. Its image also has the white of the markers.</summary>
public static class ShowcaseFont {
  private const float SIZE = 20; // Of a line, in pixels.

  /// <summary>Draws the characters of the font.</summary>
  /// <exception cref="AssetException">The font is missing or is damaged.</exception>
  public static Font Load()
    => new(FontLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "VarelaRound-Regular.ttf"), SIZE));
}
