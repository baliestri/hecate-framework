// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Input;

namespace Prototype.Interface.Tests;

public sealed class DragPageTests {
  private readonly TestPlayer _player = new(Page.Drag);

  private Shelves Shelves => _player.Stage.Drag.Shelves;

  [Fact]
  public void TheMouseSwapsTwoPieces() {
    var (first, last) = (Shelves[0], Shelves[5]);
    var pictures = GetPictures();
    Drag(GetCenter(pictures[0]), GetCenter(pictures[5]));
    Assert.Equal((last, first), (Shelves[0], Shelves[5]));
  }

  [Fact]
  public void APieceDroppedOutsideGoesBack() {
    var before = GetPictures();
    var start = GetCenter(before[0]);
    var (first, second) = (Shelves[0], Shelves[1]);
    Drag(start, start with { Y = 1000 }, () =>
    {
      // The place is empty while the piece is with the player.
      Assert.NotEqual(before, GetPictures());
      Assert.Equal(before.Length, GetPictures().Length);
    });
    _player.Run(state => state.MovePointer(Vector2.Zero, TestPlayer.Size));
    Assert.Equal((first, second), (Shelves[0], Shelves[1]));
    Assert.Equal(before, GetPictures());
  }

  [Fact]
  public void AClickSendsThePieceToTheOtherShelf() {
    var center = GetCenter(GetPictures()[0]);
    _player.Run(state => state.MovePointer(center, TestPlayer.Size));
    _player.Run(state => state.SetButton(PointerButton.Left, true));
    _player.Run(state => state.SetButton(PointerButton.Left, false));
    Assert.Null(Shelves[0]);
    Assert.Equal(Shape.Circle, Shelves[6]);
  }

  [Fact]
  public void TheControllerCarriesAPiece() {
    _player.Run(state => state.SetGamepad(true));
    _player.Press(GamepadButton.DpadRight, GamepadButton.DpadUp, GamepadButton.West, GamepadButton.DpadRight,
      GamepadButton.West);
    Assert.Equal((Shape.Square, Shape.Circle), (Shelves[0], Shelves[1]));
    _player.Press(GamepadButton.West, GamepadButton.DpadRight, GamepadButton.East);
    Assert.Equal((Shape.Square, Shape.Circle), (Shelves[0], Shelves[1]));
    Assert.False(_player.Stage.IsQuitting);
  }

  private void Drag(Vector2 from, Vector2 to, Action? during = null) {
    _player.Run(state => state.MovePointer(from, TestPlayer.Size));
    _player.Run(state => state.SetButton(PointerButton.Left, true));
    _player.Run(state => state.MovePointer((from + to) / 2, TestPlayer.Size));
    _player.Run(state => state.MovePointer(to, TestPlayer.Size));
    during?.Invoke();
    _player.Run(state => state.SetButton(PointerButton.Left, false));
  }

  /// <summary>Places of the pictures, which are the only large white squares.</summary>
  private RectangleF[] GetPictures()
    => [
      .. _player.Draw().Where(quad => quad.Color == Vector4.One && quad.Area is { Width: > 60, Height: > 60 })
        .Select(quad => quad.Area)
    ];

  private static Vector2 GetCenter(RectangleF area)
    => new(area.X + area.Width / 2, area.Y + area.Height / 2);
}
