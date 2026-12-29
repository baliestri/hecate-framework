// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Prototype.Audio.Tests;

public sealed class FloorTests {
  private readonly Floor _floor = new();
  private readonly PlayerInput _player = ShowcaseActions.CreatePlayer(new InputState());

  [Theory]
  [InlineData(Key.W, 0, 1)]
  [InlineData(Key.S, 0, -1)]
  [InlineData(Key.A, -1, 0)]
  [InlineData(Key.D, 1, 0)]
  public void TheKeysMoveTheDiscOnTheScreen(Key key, float right, float up) {
    _floor.Place(Vector2.Zero);
    Hold(key, 0.5f);
    AssertNear(new Vector2(right, up) * Floor.SPEED * 0.5f, _floor.GetPlace(_floor.Disc));
  }

  [Fact]
  public void TheKeysFollowTheCamera() {
    _floor.Place(Vector2.Zero);
    Hold(Key.E, 1);
    Hold(Key.D, 0.5f);
    AssertNear(new Vector2(Floor.SPEED * 0.5f, 0), _floor.GetPlace(_floor.Disc));
  }

  [Fact]
  public void TheDiscStaysOnTheFloor() {
    Hold(Key.D, 10);
    Assert.Equal(Floor.LIMIT, _floor.Disc.Length(), 4);
    _floor.Place(new Vector2(100, 0));
    AssertNear(new Vector2(Floor.LIMIT, 0), _floor.GetPlace(_floor.Disc));
  }

  [Theory]
  [InlineData(Key.E)]
  [InlineData(Key.Q)]
  public void ATurnMovesTheDiscOnlyOnTheScreen(Key key) {
    _floor.Place(new Vector2(5, 0));
    var before = _floor.Disc;
    Hold(key, 1);
    Assert.Equal(before, _floor.Disc);
    // The camera went to one of the sides, and what was at the right is now ahead or behind.
    var place = _floor.GetPlace(_floor.Disc);
    Assert.Equal(0, place.X, 4);
    Assert.Equal(5, MathF.Abs(place.Y), 4);
  }

  [Fact]
  public void TheTwoTurnsAreOpposite() {
    _floor.Place(new Vector2(5, 0));
    Hold(Key.E, 1);
    Hold(Key.Q, 1);
    AssertNear(new Vector2(5, 0), _floor.GetPlace(_floor.Disc));
  }

  [Fact]
  public void TheListenerSeesTheScreen() {
    Hold(Key.E, 1);
    AssertNear(Vector2.UnitX, _floor.GetPlace(_floor.Listener.Right));
    Assert.Equal(Vector3.Zero, _floor.Listener.Position);
  }

  private static void AssertNear(Vector2 expected, Vector2 actual)
    => Assert.True(Vector2.Distance(expected, actual) < 0.001f, $"Expected {expected}, but it was {actual}.");

  /// <summary>Holds a key for some seconds.</summary>
  private void Hold(Key key, float seconds) {
    _player.State.BeginFrame();
    _player.State.SetKey(key, true);
    _player.Update(seconds);
    _floor.Update(_player, seconds);
    _player.State.BeginFrame();
    _player.State.SetKey(key, false);
    _player.Update(0);
    _floor.Update(_player, 0);
  }
}
