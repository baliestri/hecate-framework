// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Tests.UI;

public sealed class FontTests {
  [Theory]
  [InlineData("", new string[0])]
  [InlineData("abc", new[] { "abc" })]
  [InlineData("ab cd ef", new[] { "ab cd", "ef" })]
  [InlineData("ab    cd", new[] { "ab", "cd" })]
  [InlineData("abcdefg a", new[] { "abcde", "fg a" })]
  [InlineData("  a  ", new[] { "a" })]
  public void WrapsAtSpacesOrInsideLongWords(string text, string[] lines)
    => Assert.Equal(lines, TestFont.Create().Wrap(text, 55));

  [Fact]
  public void EveryLineHasTextEvenWhenNothingFits()
    => Assert.Equal(["a", "b"], TestFont.Create().Wrap("ab", 1));

  [Fact]
  public void UnknownCharactersAreMeasuredAsOneGlyph()
    => Assert.Equal(20, TestFont.Create().Measure("a😀"));
}
