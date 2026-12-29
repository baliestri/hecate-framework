// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class PointerTests {
  private readonly static Vector2 _size = new(200, 100);
  private readonly InputState _input = new();

  [Fact]
  public void ButtonsAreIndependentAndLastOneFrame() {
    _input.SetButton(PointerButton.Left, true);
    Assert.True(_input.WasPressed(PointerButton.Left));
    Assert.False(_input.WasPressed(PointerButton.Right));
    _input.BeginFrame();
    Assert.False(_input.WasPressed(PointerButton.Left));
    Assert.True(_input.IsDown(PointerButton.Left));
    _input.SetButton(PointerButton.Left, false);
    Assert.True(_input.WasReleased(PointerButton.Left));
    Assert.False(_input.IsDown(PointerButton.Left));
  }

  [Fact]
  public void MovementAddsUpInAFrameAndIgnoresTheFirstPosition() {
    Move(100, 50);
    Assert.Equal(new Vector2(0.5f, 0.5f), _input.Pointer);
    Assert.Equal(Vector2.Zero, _input.PointerDelta);
    Move(150, 50);
    Move(150, 75);
    Assert.Equal(new Vector2(0.25f, 0.25f), _input.PointerDelta);
    _input.BeginFrame();
    Assert.Equal(Vector2.Zero, _input.PointerDelta);
  }

  [Fact]
  public void OnlyTheSecondPressIsADoubleClick() {
    for (var clicks = 1; clicks <= 3; clicks++) {
      _input.BeginFrame();
      _input.SetButton(PointerButton.Left, true, clicks);
      Assert.Equal(clicks == 2, _input.WasDoubleClicked(PointerButton.Left));
      _input.SetButton(PointerButton.Left, false, clicks);
    }
  }

  [Fact]
  public void AShakyClickIsNotADrag() {
    Move(100, 50);
    _input.SetButton(PointerButton.Left, true);
    Move(103, 50);
    Assert.False(_input.IsDragging(PointerButton.Left));
    Assert.Null(_input.GetDragStart(PointerButton.Left));
    _input.SetButton(PointerButton.Left, false);
    Assert.False(_input.WasDropped(PointerButton.Left));
  }

  [Fact]
  public void ADragLastsUntilTheDrop() {
    Move(100, 50);
    _input.SetButton(PointerButton.Left, true);
    Move(104, 50);
    _input.BeginFrame();
    Move(100, 50); // Coming back does not cancel it.
    Assert.True(_input.IsDragging(PointerButton.Left));
    Assert.False(_input.IsDragging(PointerButton.Right));
    Assert.Equal(new Vector2(0.5f, 0.5f), _input.GetDragStart(PointerButton.Left));
    _input.SetButton(PointerButton.Left, false);
    Assert.False(_input.IsDragging(PointerButton.Left));
    Assert.True(_input.WasDropped(PointerButton.Left));
    Assert.Equal(new Vector2(0.5f, 0.5f), _input.GetDragStart(PointerButton.Left));
    _input.BeginFrame();
    Assert.False(_input.WasDropped(PointerButton.Left));
    Assert.Null(_input.GetDragStart(PointerButton.Left));
  }

  [Fact]
  public void LosingFocusCancelsTheDrag() {
    Move(100, 50);
    _input.SetButton(PointerButton.Left, true);
    Move(150, 50);
    _input.ReleaseAll();
    Assert.False(_input.IsDragging(PointerButton.Left));
    _input.SetButton(PointerButton.Left, false);
    Assert.False(_input.WasReleased(PointerButton.Left));
    Assert.False(_input.WasDropped(PointerButton.Left));
  }

  private void Move(float x, float y)
    => _input.MovePointer(new Vector2(x, y), _size);
}
