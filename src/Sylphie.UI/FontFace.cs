// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Font at one size, given to an <see cref="Atlas" /> and used by styles.</summary>
/// <param name="Path">TrueType file. A relative path starts at the folder of the program.</param>
/// <param name="Size">Size of a line, in pixels of a screen that is 1080 pixels tall.</param>
public sealed record FontFace(string Path, float Size) {
  /// <summary>
  ///   How far from the characters an outline and a soft shadow can go, in pixels of a screen that is 1080 pixels tall.
  ///   It takes time and space in the atlas, so only the fonts that need it should have it.
  /// </summary>
  public float Reach {
    get;
    init
      => field = value >= 0 && float.IsFinite(value)
        ? value
        : throw new ArgumentOutOfRangeException(nameof(value), value, "The reach must be finite, and not negative.");
  }
}
