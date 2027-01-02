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

try {
  var options = InterfaceOptions.Parse(args);
  // The files are read while the window and the device are created.
  var files = new InterfaceFiles();
  var loading = files.LoadAsync();
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Interface");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  loading.GetAwaiter().GetResult();
  var atlas = files.CreateAtlas();
  var canvas = new Canvas(atlas);
  var frame = new RenderFrame();
  var player = ShowcaseActions.CreatePlayer(new InputState());
  var stage = new InterfaceStage(atlas, player, window.GetLabel, options.Page);

  if (options.Capture is { } path) {
    for (var step = 0; step < Simulation.FRAMES; step++) {
      player.State.BeginFrame();
      Simulation.Play(player.State, options.Page, options.Device, step);
      PrepareFrame(new Vector2(options.Width, options.Height), 1f / 60);
    }

    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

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
