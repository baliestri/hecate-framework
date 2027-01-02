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
using Prototype.Input;
using Prototype.Loading;

try {
  var options = InputOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Input", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 3, options.Capture is null);
  var readFonts = loading.Begin(ShowcaseTheme.CreateAtlas);
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  var atlas = loading.Wait(readFonts);
  var canvas = new Canvas(atlas);
  var frame = new RenderFrame();
  var player = ShowcaseActions.CreatePlayer(input);
  player.PreferredGamepadFamily = options.Family;
  var file = new BindingsFile(BindingsFile.DefaultPath);
  var stage = new InputStage(atlas, player, window.GetLabel, () => file.Save(player.Bindings), options.Look) {
    IsAnimated = options.Capture is null, GalleryPage = options.Page
  };
  loading.Step();

  if (options.Capture is { } path) {
    const int FRAMES = 30;
    for (var step = 0; step < FRAMES; step++) {
      player.State.BeginFrame();
      if (step == 0) { Simulation.Press(player.State, options.Device); }

      if (step == FRAMES - 2) { Simulation.Open(player.State, options.Device, options.View); }

      PrepareFrame(new Vector2(options.Width, options.Height), 1f / 60);
    }

    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  var height = window.PixelSize.Y;
  loading.Wait(loading.Begin(() => atlas.Update(height, 0)));
  if (!loading.Finish()) { return 0; }

  renderer.SetOverlayImage(atlas.Image);

  stage.Notify(file.Load(player.Bindings));
  var previous = Stopwatch.GetTimestamp();
  while (true) {
    player.State.BeginFrame();
    if (!window.PumpEvents(player.State)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    PrepareFrame(window.PixelSize, seconds);
    if (stage.IsQuitting) { return 0; }

    if (stage.Piece.HasLanded) { window.Rumble(0.4f, 0.2f, 0.12f); }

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
