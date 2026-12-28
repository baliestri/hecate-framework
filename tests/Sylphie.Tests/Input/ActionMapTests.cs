// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class ActionMapTests {
  [Fact]
  public void NamesAreUniqueAndHaveNoSlash() {
    var map = new ActionMap("Room");
    Assert.Equal("Room/Wave", map.Button("Wave", Key.Digit1).ToString());
    Assert.Throws<ArgumentException>(() => map.Axis("Wave", AxisBinding.Wheel));
    Assert.Throws<ArgumentException>(() => map.Button("Wave/Hand", Key.Digit2));
    Assert.Throws<ArgumentException>(() => new ActionMap(" "));
    Assert.Single(map.Actions);
  }

  [Fact]
  public void APlayerCannotHaveTwoMapsWithTheSameName()
    => Assert.Throws<ArgumentException>(()
      => new PlayerInput(new InputState(), new ActionMap("A"), new ActionMap("A")));
}
