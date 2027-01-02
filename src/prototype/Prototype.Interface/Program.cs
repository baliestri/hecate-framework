// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;
using Hecate.UI;
using Prototype.Interface;
using Prototype.Loading;

try {
  var options = InterfaceOptions.Parse(args);
  // The files are read while the window and the device are created.
  var files = new InterfaceFiles();
  var reading = files.LoadAsync();
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Interface", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 3, options.Capture is null);
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  loading.Wait(reading);
  var atlas = files.CreateAtlas();
  var canvas = new Canvas(atlas);
  var frame = new RenderFrame();
  var player = ShowcaseActions.CreatePlayer(input);
  var stage = new InterfaceStage(atlas, player, window.GetLabel, options.Page);
  loading.Step();

  if (options.Capture is { } path) {
    for (var step = 0; step < Simulation.FRAMES; step++) {
      player.State.BeginFrame();
      Simulation.Play(player.State, options.Page, options.Device, step);
      PrepareFrame(new Vector2(options.Width, options.Height), 1f / 60);
    }

    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  var height = window.PixelSize.Y;
  loading.Wait(loading.Begin(() => atlas.Update(height, 0)));
  if (!loading.Finish()) { return 0; }

  renderer.SetOverlayImage(atlas.Image);

  var isEditing = false;
  var previous = Stopwatch.GetTimestamp();
  while (true) {
    player.State.BeginFrame();
    if (!window.PumpEvents(player.State)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    PrepareFrame(window.PixelSize, seconds);
    if (stage.IsQuitting) { return 0; }

    // The window only sends typed text while it is asked to.
    if (stage.IsEditing != isEditing) { window.SetTextInput(isEditing = stage.IsEditing); }

    loading.Cover(frame, window.PixelSize);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void PrepareFrame(Vector2 size, float seconds) {
    if (atlas.Update(size.Y, seconds)) { renderer.SetOverlayImage(atlas.Image); }

    player.Update(seconds);
    stage.Update(size, seconds);
    frame.Clear();
    canvas.Begin(size);
    stage.Draw(canvas);
    CanvasExtractor.Extract(canvas, frame);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
