// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using Sylphie.Audio;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Audio;

/// <summary>What the window shows: a button for each sound, and the volumes.</summary>
public sealed class AudioStage {
  private const float NAME_WIDTH = 180;
  private const float VALUE_WIDTH = 80;
  private readonly SoundBoard _board;
  private readonly PlayerInput _player;
  private readonly ScreenStack _screens;

  /// <summary>Opens the panel.</summary>
  /// <param name="atlas">Font of the showcase.</param>
  /// <param name="player">Input of the player.</param>
  /// <param name="board">Sounds that the buttons play.</param>
  public AudioStage(Atlas atlas, PlayerInput player, SoundBoard board) {
    (_player, _board, _screens) = (player, board, new ScreenStack(atlas));
    // There is no game behind this screen, so it always has the focus.
    _screens.Open(new Screen(ComposeScreen) { IsModal = true, OnBack = () => IsQuitting = true });
  }

  /// <summary>Whether things move little by little.</summary>
  public bool IsAnimated { init => _screens.IsAnimated = value; }

  /// <summary>Whether the player asked to close the program.</summary>
  public bool IsQuitting { get; private set; }

  /// <summary>Advances a frame. Call after the update of the player.</summary>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(Vector2 size, float seconds)
    => _screens.Update(_player, size, seconds);

  /// <summary>Draws the last frame.</summary>
  public void Draw(Canvas canvas)
    => _screens.Draw(canvas);

  // The mixer has no signals, so what comes from it is read in every frame.
  private Element ComposeScreen() {
    var (mixer, effects, clicks) = (_board.Mixer, _board.Effects, _board.Interface);
    return Compose.Column(16, Compose.Text("Sounds").Style(ShowcaseTheme.Title),
      Compose.Row(12, Enum.GetValues<Sample>().Select(ComposeSample)),
      Compose.Row(12, ComposeButton($"{SoundBoard.MANY} at once", _board.PlayMany),
        ComposeButton("Stop", _board.Stop),
        Compose.Text(Bind.EachFrame(() => string.Create(CultureInfo.InvariantCulture,
          $"Playing: {_board.Playing} of {AudioMixer.MAXIMUM_VOICES}"))).Style(ShowcaseTheme.Cell)),
      Compose.Text("Volumes").Style(ShowcaseTheme.Title),
      ComposeVolume("Everything", () => mixer.Volume, volume => mixer.Volume = volume),
      ComposeVolume("Effects", () => effects.Volume, volume => effects.Volume = volume),
      ComposeVolume("Interface", () => clicks.Volume, volume => clicks.Volume = volume),
      Compose.Text("The sounds are effects. The clicks of the buttons belong to the interface.")
        .Style(ShowcaseTheme.Caption)).Style(ShowcaseTheme.Panel).Align(Alignment.Center);
  }

  private Element ComposeSample(Sample sample) {
    var button = ComposeButton(sample.ToString(), () => _board.Play(sample));
    return sample == Sample.Pluck ? button.InitialFocus() : button;
  }

  private Element ComposeVolume(string name, Func<float> read, Action<float> write) {
    return Compose.Row(12, Compose.Text(name).Style(ShowcaseTheme.Cell).Width(NAME_WIDTH),
      ComposeButton("-", () => Change(-1)),
      Compose.Text(Bind.EachFrame(() => read().ToString("P0", CultureInfo.InvariantCulture)))
        .Style(ShowcaseTheme.Cell).Width(VALUE_WIDTH),
      ComposeButton("+", () => Change(1)));

    // Whole tenths, so that many steps do not add up small errors.
    void Change(int tenths) {
      write(Math.Clamp(MathF.Round(read() * 10) + tenths, 0, 10) / 10);
    }
  }

  private Element ComposeButton(string text, Action run)
    => Compose.Button(text, () =>
    {
      run();
      _board.Click();
    }).Style(ShowcaseTheme.Button);
}
