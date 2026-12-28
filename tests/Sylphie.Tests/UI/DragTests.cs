// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>Two boxes of 100 × 100 pixels, at 100 and 300 from the left, that trade what is in them.</summary>
public sealed class DragTests {
  /// <summary>Color of what is being dragged.</summary>
  private const uint IMAGE = 0x00FF00;

  /// <summary>Color of a box that accepts what is over it.</summary>
  private const uint TARGET = 0x0000FF;

  private readonly List<string> _events = [];
  private readonly Signal<bool> _isEnabled = new(true);
  private readonly Signal<bool> _isOpen = new(true);
  private readonly TestStack _stack = new();
  private string? _value = "a";

  [Fact]
  public void AValueGoesFromOneBoxToTheOther() {
    Open();
    Press(150, 150);
    Assert.Null(_stack.Screens.Dragged);
    _stack.MovePointer(152, 150);
    Assert.Null(_stack.Screens.Dragged);
    Assert.Equal(new RectangleF(150, 140, 40, 20), Find(IMAGE, _stack.MovePointer(170, 150)));
    Assert.Equal("a", _stack.Screens.Dragged);
    Assert.Null(Find(TARGET, _stack.Draw(0)));
    Assert.Equal(new RectangleF(300, 100, 100, 100), Find(TARGET, _stack.MovePointer(350, 150)));
    var quads = Release();
    Assert.Null(Find(IMAGE, quads));
    Assert.Null(Find(TARGET, quads));
    Assert.Null(_stack.Screens.Dragged);
    Assert.Null(_stack.Screens.DroppedOutside);
    Assert.Equal(["a in 1"], _events);
  }

  [Fact]
  public void AClickAndAnEmptyBoxAreNotADrag() {
    Open();
    _stack.Click(150, 150);
    Assert.Equal(["click 0"], _events);
    _value = null;
    Press(150, 150);
    _stack.MovePointer(170, 150);
    Assert.Null(_stack.Screens.Dragged);
    Release();
    Assert.Equal(["click 0", "click 0"], _events);
  }

  [Fact]
  public void TheBoxOfTheValueDoesNotAcceptItNorAClick() {
    Open();
    Drag(170, 150);
    Release();
    Assert.Empty(_events);
  }

  [Fact]
  public void AFastDragStillArrives() {
    Open();
    Press(150, 150);
    _stack.Frame(() =>
    {
      _stack.Input.MovePointer(new Vector2(350, 150), new Vector2(1920, 1080));
      _stack.Input.SetButton(PointerButton.Left, false);
    });
    Assert.Equal(["a in 1"], _events);
  }

  [Fact]
  public void WhatIsDroppedOutsideIsForTheGame() {
    Open();
    Drag(900, 900);
    Assert.False(_stack.Screens.IsPointerOver);
    Release();
    Assert.Equal("a", _stack.Screens.DroppedOutside);
    _stack.Frame();
    Assert.Null(_stack.Screens.DroppedOutside);
    Assert.Empty(_events);
  }

  [Fact]
  public void AnotherTypeIsNotAccepted() {
    _stack.Open(() => Compose.Row(100, CreateBox(0),
        Compose.Stack().Width(100).Height(100).Style(CreateStyle()).Drop<Uri>(_ => true, _ => _events.Add("uri")))
      .Align(Alignment.TopLeft).Style(new Style { Padding = new Padding(100, 100, 0, 0) }));
    Drag(350, 150);
    Assert.Null(Find(TARGET, _stack.Draw(0)));
    Release();
    Assert.Empty(_events);
    Assert.Null(_stack.Screens.DroppedOutside);
  }

  [Fact]
  public void EscapeCancelsAndTheButtonHasToGoUp() {
    Open();
    Drag(350, 150);
    _stack.Press(Key.Escape);
    Assert.Null(_stack.Screens.Dragged);
    _stack.MovePointer(360, 150);
    Release();
    Assert.Empty(_events);
  }

  [Fact]
  public void LosingTheWindowOrTheMouseCancels() {
    Open();
    Drag(350, 150);
    _stack.Frame(() => _stack.Input.ReleaseAll());
    Assert.Null(_stack.Screens.Dragged);
    _stack.Input.SetGamepad(true);
    Drag(350, 150);
    _stack.Frame(() => _stack.Input.SetButton(GamepadButton.South, true));
    Assert.Null(_stack.Screens.Dragged);
    Release();
    Assert.Null(_stack.Screens.DroppedOutside);
    Assert.Empty(_events);
  }

  [Fact]
  public void TheEndOfTheBoxOrAModalScreenCancels() {
    Open();
    Drag(350, 150);
    _isEnabled.Value = false;
    _stack.Frame();
    Assert.Null(_stack.Screens.Dragged);
    Release();
    _isEnabled.Value = true;
    _stack.Frame();
    Drag(350, 150);
    _isOpen.Value = false;
    _stack.Frame();
    Assert.Null(_stack.Screens.Dragged);
    Release();
    _isOpen.Value = true;
    _stack.Frame();
    Drag(350, 150);
    Assert.NotNull(_stack.Screens.Dragged);
    _stack.Open(() => Compose.Stack(), true);
    Assert.Null(_stack.Screens.Dragged);
    Release();
    Assert.Empty(_events);
  }

  [Fact]
  public void ItHidesTheTooltip() {
    _stack.Open(() => CreateBox(0).Align(Alignment.TopLeft).Tooltip(() => TestScreen.Box(10, 10)));
    _stack.MovePointer(50, 50);
    _stack.Frame(seconds: 0.5f);
    Assert.NotNull(Find(0xFF0000, _stack.Draw(0)));
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true));
    _stack.MovePointer(70, 50);
    Assert.Null(Find(0xFF0000, _stack.Draw(1)));
  }

  [Fact]
  public void HoldingAValueStillCreatesNoGarbage() {
    Open();
    Drag(350, 150);
    // Other threads of the suite may disturb a round, but not all of them.
    var least = Enumerable.Range(0, 10).Min(_ =>
    {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) _stack.Draw(0.01f);

      return GC.GetAllocatedBytesForCurrentThread() - before;
    });
    Assert.Equal(0, least);
  }

  private void Open()
    => _stack.Open(() => Compose.Row(100, Compose.When(() => _isOpen.Value, () => CreateBox(0)), CreateBox(1))
      .Align(Alignment.TopLeft).Style(new Style { Padding = new Padding(100, 100, 0, 0) }));

  private Element CreateBox(int index)
    => Compose.Button(Compose.Stack(), () => _events.Add($"click {index}")).Width(100).Height(100)
      .Style(CreateStyle()).Enabled(Bind.OneWay(() => _isEnabled.Value || index != 0))
      .Drag(() => index == 0 ? _value : null, _ => Compose.Stack().Width(40).Height(20)
        .Style(new Style { Background = Fill.Color(IMAGE) }))
      .Drop<string>(_ => index != 0, value => _events.Add($"{value} in {index}"));

  private static Style CreateStyle()
    => new() { Targeted = new StyleVariation { Background = Fill.Color(TARGET) } };

  private void Press(float x, float y) {
    _stack.MovePointer(x, y);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true));
  }

  /// <summary>Takes the value of the first box to a point, without letting go.</summary>
  private void Drag(float x, float y) {
    Press(150, 150);
    _stack.MovePointer(x, y);
  }

  private IReadOnlyList<UiQuad> Release()
    => _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, false));

  private static RectangleF? Find(uint color, IReadOnlyList<UiQuad> quads) {
    foreach (var quad in quads)
      if (quad.Color == UiColor.FromRgb(color)) { return quad.Area; }

    return null;
  }
}
