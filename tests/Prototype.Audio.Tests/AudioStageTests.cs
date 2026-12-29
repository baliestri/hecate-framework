// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Audio;
using Sylphie.Input;

namespace Prototype.Audio.Tests;

public sealed class AudioStageTests {
  private readonly TestPlayer _player = new();

  [Fact]
  public void EscapeQuits() {
    Assert.False(_player.Stage.IsQuitting);
    _player.Press(Key.Escape);
    Assert.True(_player.Stage.IsQuitting);
  }

  [Fact]
  public void TheFirstButtonPlaysTheFirstSound() {
    _player.Press(Key.Enter);
    Assert.Equal(1, _player.Board.Playing);
  }

  [Fact]
  public void TheButtonsBelowPlayManyAndStop() {
    _player.Press(Key.Down, Key.Enter);
    _player.Read();
    // The click of the button is louder, so it has one of the places.
    Assert.Equal(AudioMixer.MAXIMUM_VOICES - 1, _player.Board.Playing);
    _player.Press(Key.Right, Key.Enter);
    _player.Read();
    Assert.Equal(0, _player.Board.Playing);
  }

  [Fact]
  public void TheButtonsOfTheDiscTurnItOnAndOff() {
    _player.Press(Key.Down, Key.Down, Key.Enter);
    Assert.True(_player.Board.IsHumming);
    _player.Press(Key.Right, Key.Enter);
    Assert.True(_player.Board.IsPlaced);
    _player.Press(Key.Enter, Key.Left, Key.Enter);
    Assert.False(_player.Board.IsHumming);
    Assert.False(_player.Board.IsPlaced);
  }

  [Fact]
  public void TheButtonsOfTheMusicChangeItAndStopIt() {
    _player.Press(Key.Down, Key.Down, Key.Down, Key.Enter);
    Assert.Equal(Tune.Calm, _player.Board.Tune);
    _player.Press(Key.Right, Key.Enter);
    Assert.Equal(Tune.Lively, _player.Board.Tune);
    _player.Press(Key.Right, Key.Enter);
    Assert.Null(_player.Board.Tune);
  }

  [Fact]
  public void ShowsTheMusicThatPlays() {
    var before = _player.Draw();
    _player.Board.PlayMusic(Tune.Lively);
    _player.Run();
    Assert.NotEqual(before, _player.Draw());
  }

  [Fact]
  public void TheSoundsFollowTheFloor() {
    var before = _player.Board.Mixer.Listener.Right;
    _player.Press(Key.D, Key.E);
    for (var frame = 0; frame < 10; frame++) _player.Run();

    Assert.NotEqual(Vector3.Zero, _player.Stage.Floor.Disc);
    Assert.Equal(_player.Stage.Floor.Disc, _player.Board.Disc);
    Assert.Equal(0, Vector3.Dot(before, _player.Board.Mixer.Listener.Right), 4);
  }

  [Fact]
  public void ThePointerCarriesTheDisc() {
    var (center, meter) = AudioStage.FindFloor(TestPlayer.Size);
    _player.Point(center + new Vector2(2, -3) * meter, true);
    AssertDisc(new Vector2(2, 3));
    // Outside the floor, it goes to the edge.
    _player.Point(center + new Vector2(50, 0) * meter, true);
    AssertDisc(new Vector2(Floor.LIMIT, 0));
    _player.Point(center, false);
    _player.Point(center + new Vector2(1, 1) * meter, false);
    AssertDisc(new Vector2(Floor.LIMIT, 0));
  }

  [Fact]
  public void APressOnThePanelLeavesTheDiscAlone() {
    var before = _player.Stage.Floor.Disc;
    _player.Point(new Vector2(200, 540), true);
    _player.Point(AudioStage.FindFloor(TestPlayer.Size).Center, true);
    Assert.Equal(before, _player.Stage.Floor.Disc);
  }

  [Theory]
  [InlineData(1920, 1080)]
  [InlineData(1440, 1080)]
  [InlineData(3440, 1440)]
  public void TheFloorFitsBesideThePanel(float width, float height) {
    var (center, meter) = AudioStage.FindFloor(new Vector2(width, height));
    var edge = Floor.LIMIT * meter;
    Assert.InRange(center.X - edge, AudioStage.PANEL_WIDTH * height / 1080, width);
    Assert.InRange(center.X + edge, 0, width);
    Assert.InRange(center.Y - edge, 0, height);
    Assert.InRange(center.Y + edge, 0, height);
  }

  [Fact]
  public void TheVolumesChangeInSteps() {
    _player.Press(Key.Down, Key.Down, Key.Down, Key.Down, Key.Left, Key.Left);
    Assert.Equal((0.9f, 1, 1, 1), GetVolumes());
    _player.Press(Key.Down, Key.Left, Key.Left, Key.Left, Key.Right);
    Assert.Equal((0.9f, 0.9f, 1, 1), GetVolumes());
    _player.Press(Key.Down, Key.Left, Key.Down, Key.Left, Key.Left, Key.Left);
    Assert.Equal((0.9f, 0.9f, 0.95f, 0.85f), GetVolumes());
  }

  [Fact]
  public void TheVolumesStayBetweenZeroAndOne() {
    _player.Press([Key.Down, Key.Down, Key.Down, Key.Down, .. Enumerable.Repeat(Key.Left, 22)]);
    Assert.Equal(0, _player.Board.Mixer.Volume);
    _player.Press([.. Enumerable.Repeat(Key.Right, 22)]);
    Assert.Equal(1, _player.Board.Mixer.Volume);
  }

  [Fact]
  public void TheEndOfAChangeMakesASound() {
    _player.Press(Key.Down, Key.Down, Key.Down, Key.Down);
    _player.Read();
    Assert.True(IsSilent());
    // Nothing changes at the limit.
    _player.Press(Key.Right);
    Assert.True(IsSilent());
    _player.Press(Key.Left);
    Assert.False(IsSilent());
  }

  [Fact]
  public void ShowsTheVolumes() {
    var before = _player.Draw();
    Assert.NotEmpty(before);
    _player.Board.Mixer.Volume = 0.5f;
    _player.Run();
    Assert.NotEqual(before, _player.Draw());
  }

  private bool IsSilent()
    => _player.Read().All(sample => sample == 0);

  private void AssertDisc(Vector2 expected) {
    var floor = _player.Stage.Floor;
    Assert.True(Vector2.Distance(expected, floor.GetPlace(floor.Disc)) < 0.01f);
  }

  private (float Mixer, float Music, float Effects, float Interface) GetVolumes()
    => (_player.Board.Mixer.Volume, _player.Board.Mixer.Music.Volume, _player.Board.Effects.Volume,
      _player.Board.Interface.Volume);
}
