// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.Platform;

namespace Sylphie.Tests.Platform;

public sealed class KeyNamesTests {
  [Fact]
  public void EveryKeyThatTypesNothingHasAShortNameOfItsOwn() {
    var names = Enum.GetValues<Key>().Where(key => !KeyLabels.ScanCodes.ContainsKey(key)).Select(KeyNames.Get)
      .ToArray();
    Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
    Assert.All(names, name => Assert.InRange(name.Length, 1, 9));
    // An internal name puts words together without a space, such as PageDown.
    Assert.DoesNotContain(names,
      name => name.Length > 5 && name.Skip(1).Any(char.IsUpper) && !name.Contains(' ', StringComparison.Ordinal));
  }

  [Theory]
  [InlineData(Key.Enter, "Enter")]
  [InlineData(Key.Escape, "Esc")]
  [InlineData(Key.PageDown, "PgDn")]
  [InlineData(Key.LeftShift, "Shift")]
  [InlineData(Key.RightShift, "R Shift")]
  [InlineData(Key.NumLock, "NumLk")]
  [InlineData(Key.Numpad7, "Num 7")]
  [InlineData(Key.NumpadAdd, "Num +")]
  [InlineData(Key.F12, "F12")]
  public void NamesAreTheUsualOnes(Key key, string expected)
    => Assert.Equal(expected, KeyNames.Get(key));

  [Fact]
  public void TheSideButtonsOfTheMouseHaveNumbers() {
    Assert.Equal("Left click", KeyNames.Get(PointerButton.Left));
    Assert.Equal("Mouse 4", KeyNames.Get(PointerButton.Back));
    Assert.Equal("Mouse 5", KeyNames.Get(PointerButton.Forward));
  }
}
