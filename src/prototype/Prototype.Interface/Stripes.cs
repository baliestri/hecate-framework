// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Light and dark stripes, over which transparency and contrast are easy to see.</summary>
public static class Stripes {
  /// <summary>Puts the stripes behind something.</summary>
  /// <param name="front">What to show over them.</param>
  /// <param name="count">How many there are.</param>
  public static Element PutBehind(Element front, int count = 10)
    => Compose.Stack(
      Compose.Row(Enumerable.Range(0, count).Select(index => Compose.Stack().Grow()
        .Style(index % 2 == 0 ? ShowcaseTheme.LightStripe : ShowcaseTheme.DarkStripe))), front);
}
