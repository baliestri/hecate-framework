// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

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
  public void TheVolumesChangeInSteps() {
    Key[] toTheFirstVolume = [Key.Down, Key.Down];
    _player.Press([.. toTheFirstVolume, Key.Enter, Key.Enter]);
    Assert.Equal((0.8f, 1, 1), GetVolumes());
    _player.Press(Key.Down, Key.Enter, Key.Down, Key.Enter, Key.Enter, Key.Enter);
    Assert.Equal((0.8f, 0.9f, 0.7f), GetVolumes());
    _player.Press(Key.Right, Key.Enter);
    Assert.Equal((0.8f, 0.9f, 0.8f), GetVolumes());
  }

  [Fact]
  public void TheVolumesStayBetweenZeroAndOne() {
    _player.Press([Key.Down, Key.Down, .. Enumerable.Repeat(Key.Enter, 12)]);
    Assert.Equal(0, _player.Board.Mixer.Volume);
    _player.Press([Key.Right, .. Enumerable.Repeat(Key.Enter, 12)]);
    Assert.Equal(1, _player.Board.Mixer.Volume);
  }

  [Fact]
  public void ShowsTheVolumes() {
    var before = _player.Draw();
    Assert.NotEmpty(before);
    _player.Board.Mixer.Volume = 0.5f;
    _player.Run();
    Assert.NotEqual(before, _player.Draw());
  }

  private (float Mixer, float Effects, float Interface) GetVolumes()
    => (_player.Board.Mixer.Volume, _player.Board.Effects.Volume, _player.Board.Interface.Volume);
}
