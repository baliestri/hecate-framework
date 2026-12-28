// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class RevealTests {
  private readonly TestStack _stack = new();
  private readonly Signal<string> _text = new("abcdef");

  [Fact]
  public void TheCharactersAppearOneAfterAnother() {
    Open();
    Assert.Empty(_stack.Frame());
    Assert.Equal(2, _stack.Frame(seconds: 0.5f).Count);
    Assert.Equal(5, _stack.Frame(seconds: 0.75f).Count);
    Assert.Equal(6, _stack.Frame(seconds: 0.25f).Count);
  }

  [Fact]
  public void TheTextHasItsWholeSizeAndPlaceFromTheStart() {
    _text.Value = "ab\ncd";
    _stack.Open(() => Compose.Column(Compose.Text(Bind.OneWay(() => _text.Value)).Reveal(4), TestScreen.Box(10, 10)));
    var box = Assert.Single(_stack.Frame()).Area;
    RectangleF[] half = [.. _stack.Frame(seconds: 0.75f).Select(quad => quad.Area)];
    RectangleF[] whole = [.. _stack.Frame(seconds: 1).Select(quad => quad.Area)];
    Assert.Equal((4, 5), (half.Length, whole.Length));
    Assert.Equal(whole[..3], half[..3]);
    Assert.Equal([box, box], [half[^1], whole[^1]]);
  }

  [Fact]
  public void AnEmojiIsOneCharacter() {
    _text.Value = "\U0001F600\U0001F600a";
    Open();
    Assert.Single(_stack.Frame(seconds: 0.25f));
    Assert.Equal(2, _stack.Frame(seconds: 0.25f).Count);
  }

  [Fact]
  public void ANewTextStartsAgain() {
    Open();
    Assert.Equal(6, _stack.Frame(seconds: 9).Count);
    _text.Value = "xyz";
    Assert.Empty(_stack.Frame());
    Assert.Single(_stack.Frame(seconds: 0.25f));
    Assert.Equal(3, _stack.Frame(seconds: 9).Count);
  }

  [Fact]
  public void WithoutAnimationTheWholeTextAppears() {
    Open();
    _stack.Screens.IsAnimated = false;
    Assert.Equal(6, _stack.Frame().Count);
    _text.Value = "xyz";
    Assert.Equal(3, _stack.Frame().Count);
  }

  [Fact]
  public void OnlyATextHasCharacters()
    => Assert.Throws<InvalidOperationException>(() => TestScreen.Box(10, 10).Reveal(4));

  [Fact]
  public void AppearingCreatesNoGarbage() {
    _stack.Open(() => Compose.Text("abcdef").Reveal(0.1f));
    // Other threads of the suite may disturb a round, but not all of them.
    var least = Enumerable.Range(0, 10).Min(_ =>
    {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) _stack.Draw(0.05f);

      return GC.GetAllocatedBytesForCurrentThread() - before;
    });
    Assert.Equal(0, least);
  }

  /// <summary>Shows the text at four characters per second.</summary>
  private void Open()
    => _stack.Open(() => Compose.Text(Bind.OneWay(() => _text.Value)).Reveal(4));
}
