// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Globalization;
using System.Numerics;
using Sylphie.Audio;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Audio;

/// <summary>What the window shows: a button for each sound and music, the volumes, and the floor.</summary>
public sealed class AudioStage {
  /// <summary>Width of the space for the panel, in pixels of a window that is 1080 pixels tall.</summary>
  public const float PANEL_WIDTH = 780;

  private const float SPACE = 24;
  private const float NAME_WIDTH = 180;
  private const float VALUE_WIDTH = 80;
  private readonly SoundBoard _board;
  private readonly PlayerInput _player;
  private readonly ScreenStack _screens;
  private bool _isCarrying;
  private Vector2 _size;

  /// <summary>Opens the panel.</summary>
  /// <param name="atlas">Font of the showcase.</param>
  /// <param name="player">Input of the player.</param>
  /// <param name="board">Sounds that the buttons play.</param>
  public AudioStage(Atlas atlas, PlayerInput player, SoundBoard board) {
    (_player, _board, _screens) = (player, board, new ScreenStack(atlas));
    // There is no game behind this screen, so it always has the focus.
    _screens.Open(new Screen(ComposeScreen) { IsModal = true, OnBack = () => IsQuitting = true });
  }

  /// <summary>The floor beside the panel.</summary>
  public Floor Floor { get; } = new();

  /// <summary>Whether things move little by little.</summary>
  public bool IsAnimated { init => _screens.IsAnimated = value; }

  /// <summary>Whether the player asked to close the program.</summary>
  public bool IsQuitting { get; private set; }

  /// <summary>Advances a frame. Call after the update of the player.</summary>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(Vector2 size, float seconds) {
    _size = size;
    _screens.Update(_player, size, seconds);
    Floor.Update(_player, seconds);
    CarryDisc();
    // The listener does not change, so another one follows each turn of the camera.
    _board.Mixer.Listener = Floor.Listener;
    _board.Disc = Floor.Disc;
  }

  /// <summary>Draws the last frame.</summary>
  public void Draw(Canvas canvas) {
    ArgumentNullException.ThrowIfNull(canvas);
    DrawFloor(canvas);
    _screens.Draw(canvas);
  }

  /// <summary>Returns the center of the floor and the size of a meter, in pixels.</summary>
  /// <param name="size">Size of the window, in pixels.</param>
  public static (Vector2 Center, float Meter) FindFloor(Vector2 size) {
    var scale = size.Y / 1080;
    var left = PANEL_WIDTH * scale;
    var space = MathF.Max(MathF.Min(size.X - left, size.Y) / 2 - SPACE * scale, 1);
    return (new Vector2((left + size.X) / 2, size.Y / 2), space / Floor.LIMIT);
  }

  private void CarryDisc() {
    var state = _player.State;
    var (center, meter) = FindFloor(_size);
    var place = (state.Pointer * _size - center) / meter * new Vector2(1, -1);
    if (state.WasPressed(PointerButton.Left)) { _isCarrying = place.Length() <= Floor.LIMIT; }

    _isCarrying &= state.IsDown(PointerButton.Left);
    if (_isCarrying) { Floor.Place(place); }
  }

  private void DrawFloor(Canvas canvas) {
    var (center, meter) = FindFloor(_size);
    FillCircle(canvas, center, Floor.LIMIT * meter, 0x262B3A);
    FillCircle(canvas, center, SoundBoard.REACH * meter, 0x323A50);
    // The dots stay in the scene, so they show when the camera turns.
    for (var x = -Floor.LIMIT; x <= Floor.LIMIT; x += 2)
      for (var z = -Floor.LIMIT; z <= Floor.LIMIT; z += 2)
        if (new Vector2(x, z).Length() < Floor.LIMIT) {
          FillCircle(canvas, Find(new Vector3(x, 0, z)), 0.06f * meter, 0x5B688E);
        }

    FillCircle(canvas, center, 0.4f * meter, 0xF2F4F8);
    // One ear on each side.
    FillCircle(canvas, center - new Vector2(0.45f * meter, 0), 0.15f * meter, 0xF2F4F8);
    FillCircle(canvas, center + new Vector2(0.45f * meter, 0), 0.15f * meter, 0xF2F4F8);
    FillCircle(canvas, Find(Floor.Disc), 0.5f * meter, _board.IsHumming ? 0xF0C460u : 0x5FB3E8u);

    Vector2 Find(Vector3 point) {
      return center + Floor.GetPlace(point) * new Vector2(1, -1) * meter;
    }
  }

  private static void FillCircle(Canvas canvas, Vector2 center, float radius, uint color)
    => canvas.Fill(new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2),
      UiColor.FromRgb(color), radius);

  // The mixer has no signals, so what comes from it is read in every frame.
  private Element ComposeScreen() {
    var (mixer, effects, clicks) = (_board.Mixer, _board.Effects, _board.Interface);
    return Compose.Stack(Compose.Column(16, Compose.Text("Sounds").Style(ShowcaseTheme.Title),
        Compose.Row(12, Enum.GetValues<Sample>().Select(ComposeSample)),
        Compose.Row(12, ComposeButton($"{SoundBoard.MANY} at once", _board.PlayMany),
          ComposeButton("Stop", _board.Stop),
          Compose.Text(Bind.EachFrame(() => string.Create(CultureInfo.InvariantCulture,
            $"Playing: {_board.Playing} of {AudioMixer.MAXIMUM_VOICES}"))).Style(ShowcaseTheme.Cell)),
        Compose.Row(12,
          ComposeButton(Bind.EachFrame(() => _board.IsHumming ? "Hum: on" : "Hum: off"), _board.ToggleHum),
          ComposeButton(Bind.EachFrame(() => _board.IsPlaced ? "Sounds: from the disc" : "Sounds: everywhere"),
            () => _board.IsPlaced = !_board.IsPlaced)),
        Compose.Text("Music").Style(ShowcaseTheme.Title),
        Compose.Row(12, [
          .. Enum.GetValues<Tune>().Select(tune => ComposeButton(tune.ToString(), () => _board.PlayMusic(tune))),
          ComposeButton("Silence", _board.StopMusic),
          Compose.Text(Bind.EachFrame(() => $"Playing: {_board.Tune?.ToString() ?? "nothing"}"))
            .Style(ShowcaseTheme.Cell)
        ]),
        Compose.Text("Volumes").Style(ShowcaseTheme.Title),
        ComposeVolume("Everything", () => mixer.Volume, volume => mixer.Volume = volume),
        ComposeVolume("Music", () => mixer.Music.Volume, volume => mixer.Music.Volume = volume),
        ComposeVolume("Effects", () => effects.Volume, volume => effects.Volume = volume),
        ComposeVolume("Interface", () => clicks.Volume, volume => clicks.Volume = volume),
        Compose.Text("The clicks of the buttons belong to the interface, and the other sounds are effects.")
          .Style(ShowcaseTheme.Caption),
        Compose.Text("Move the disc with W, A, S, D, the right stick, or the pointer.").Style(ShowcaseTheme.Caption),
        Compose.Text("Turn the camera with Q and E, or LB and RB. The disc is not heard outside the lighter area.")
          .Style(ShowcaseTheme.Caption)).Width(PANEL_WIDTH - SPACE * 2).Style(ShowcaseTheme.Panel)
      .Align(Alignment.Left)).Style(ShowcaseTheme.Margin);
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

  private Element ComposeButton(Binding<string> text, Action run)
    => Compose.Button(text, () =>
    {
      run();
      _board.Click();
    }).Style(ShowcaseTheme.Button);
}
