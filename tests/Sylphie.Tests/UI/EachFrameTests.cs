// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>A two-way binding to state that has no signals.</summary>
public sealed class EachFrameTests {
  private readonly TestStack _stack = new();
  private readonly List<string> _writes = [];
  private string _name = "a";

  public EachFrameTests()
    => _stack.Open(() => Compose.TextField(Bind.EachFrame(() => _name, value =>
    {
      _writes.Add(value);
      _name = value.ToUpperInvariant();
    }), 10), true);

  [Fact]
  public void ShowsWhatChangesOutsideWithoutWriting() {
    var before = _stack.Draw(0).Count;
    _name = "abc";
    Assert.Equal(before + 2, _stack.Draw(0).Count);
    Assert.Empty(_writes);
  }

  [Fact]
  public void WritesWhatThePlayerChangesAndShowsWhatTheGameKept() {
    _stack.Frame(() => _stack.Input.AddText("b"));
    Assert.Equal(["ab"], _writes);
    _stack.Frame();
    _stack.Frame();
    _stack.Frame(() => _stack.Input.AddText("c"));
    Assert.Equal(["ab", "ABc"], _writes);
  }

  [Fact]
  public void NeedsBothFunctions() {
    Assert.Throws<ArgumentNullException>(() => Bind.EachFrame(null!, (int _) => { }));
    Assert.Throws<ArgumentNullException>(() => Bind.EachFrame(() => 1, null!));
  }
}
