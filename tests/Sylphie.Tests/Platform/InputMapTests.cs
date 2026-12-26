// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.Platform;

namespace Sylphie.Tests.Platform;

public sealed class InputMapTests {
  [Fact]
  public void EveryKeyHasExactlyOneSource()
    => Assert.Equal(Enum.GetValues<Key>(), KeyMap.Keys.Values.Order());

  [Fact]
  public void EveryPointerButtonHasExactlyOneSource()
    => Assert.Equal(Enum.GetValues<PointerButton>(), PointerButtonMap.Buttons.Values.Order());
}
