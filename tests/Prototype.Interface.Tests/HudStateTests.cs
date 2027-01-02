// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface.Tests;

public sealed class HudStateTests {
  private readonly HudState _state = new();

  [Fact]
  public void HealthStaysInsideItsLimits() {
    Assert.Equal(HudState.MAXIMUM, _state.Health);
    _state.Hit();
    Assert.InRange(_state.Health, 1, HudState.MAXIMUM - 1);
    _state.Heal();
    Assert.Equal(HudState.MAXIMUM, _state.Health);
    for (var hit = 0; hit < 20; hit++) _state.Hit();

    Assert.Equal(0, _state.Health);
  }

  [Fact]
  public void SaysHowMuchChanged() {
    var before = _state.Health;
    _state.Hit();
    var lost = before - _state.Health;
    _state.Heal();
    _state.Score();
    Assert.True(_state.Points > 0);
    Assert.Equal([$"Lost {lost}", $"Recovered {lost}", $"Scored {_state.Points}"],
      _state.Notices.Select(notice => notice.Text), StringComparer.Ordinal);
  }

  [Fact]
  public void SaysNothingWhenNothingChanged() {
    _state.Heal();
    Assert.Empty(_state.Notices);
    while (_state.Health > 0) _state.Hit();

    var last = _state.Notices[^1];
    _state.Hit();
    Assert.Equal(last, _state.Notices[^1]);
  }

  [Fact]
  public void HealthComesBackOnlyFromTimeToTime() {
    Assert.False(_state.CanHeal);
    _state.Hit();
    _state.Hit();
    Assert.True(_state.CanHeal);
    _state.Heal();
    var health = _state.Health;
    Assert.InRange(health, 1, HudState.MAXIMUM - 1);
    Assert.Equal((false, 1), (_state.CanHeal, _state.Cooldown));
    _state.Heal();
    _state.Update(HudState.COOLDOWN / 4);
    Assert.Equal((health, 0.75f), (_state.Health, _state.Cooldown));
    _state.Update(HudState.COOLDOWN);
    Assert.Equal((true, 0), (_state.CanHeal, _state.Cooldown));
  }

  [Fact]
  public void ThereIsNothingToTakeFromAnEmptyHealth() {
    Assert.True(_state.CanHit);
    while (_state.Health > 0) _state.Hit();

    Assert.False(_state.CanHit);
  }

  [Fact]
  public void NoticesEndInTheirOrder() {
    _state.Hit();
    _state.Update(HudState.DURATION / 2);
    _state.Score();
    _state.Update(HudState.DURATION * 0.6f);
    Assert.StartsWith("Scored", Assert.Single(_state.Notices).Text, StringComparison.Ordinal);
    _state.Update(HudState.DURATION * 0.6f);
    Assert.Empty(_state.Notices);
  }

  [Fact]
  public void KeepsOnlyTheNewestNotices() {
    for (var score = 0; score < HudState.VISIBLE + 2; score++) _state.Score();

    Assert.Equal(HudState.VISIBLE, _state.Notices.Count);
    Assert.Equal(HudState.VISIBLE + 2, _state.Notices[^1].Number);
  }

  [Fact]
  public void TheTargetMovesInsideTheField() {
    var places = new HashSet<(float, float)>();
    for (var step = 0; step < 400; step++) {
      _state.Update(0.05f);
      Assert.InRange(_state.Target.X, 0.1f, 0.9f);
      Assert.InRange(_state.Target.Y, 0.2f, 0.8f);
      places.Add((_state.Target.X, _state.Target.Y));
    }

    Assert.True(places.Count > 100);
  }
}
