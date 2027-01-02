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
using Prototype.Loading;
using Prototype.Particles;
using Atlas = Prototype.Particles.Atlas;

const float STEP_SECONDS = 1 / 60f; // Of a capture.
const double WARMUP_SECONDS = 2;

try {
  var options = ParticleOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Particles", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 5, options.Capture is null && options.BenchmarkSeconds is null);
  var createShapes = loading.Begin(() => Shapes.CreateAll().ToArray());
  var drawAtlas = loading.Begin(Atlas.Create);
  var readFonts = loading.Begin(ShowcaseTheme.CreateAtlas);
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  var shapes = loading.Wait(createShapes);
  var meshes = shapes.Select(renderer.AddMesh).ToArray();
  ImageId? atlas = options.IsPlain ? null : renderer.AddImage(loading.Wait(drawAtlas));
  loading.Step();
  var frame = new RenderFrame();
  var playground = new Playground(meshes, options);
  var readings = new Readings();
  var player = ShowcaseActions.CreatePlayer(input);
  var fonts = loading.Wait(readFonts);
  var canvas = new Canvas(fonts);
  var panel = new PlaygroundPanel(fonts, player, playground, readings, window.GetLabel, options.ShowsPanel);

  if (options.Capture is { } path) {
    for (var step = 1; step <= options.CaptureMilliseconds * 60L / 1000; step++) playground.Update(STEP_SECONDS);

    var target = new Vector2(options.Width, options.Height);
    PrepareScene(target);
    // The second frame has the focus that the first one gave.
    for (var step = 0; step < 2; step++) UpdatePanel(target, 1);

    DrawPanel(target);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  var height = window.PixelSize.Y;
  loading.Wait(loading.Begin(() => fonts.Update(height, 0)));
  if (!loading.Finish()) { return 0; }

  renderer.SetOverlayImage(fonts.Image);

  Console.WriteLine($"1 to {Playground.Presets.Count}: {string.Join(", ", Playground.Presets).ToLowerInvariant()}. " +
                    "F1: panel. T: stop or start the emitters. L: next light. I: image or colors. Q, E: turn. " +
                    "Wheel: zoom. Space: stop the time. Escape: close.");
  var measurements = new Measurements();
  if (options.BenchmarkSeconds is not null) { device.SetVerticalSync(false); }

  var start = Stopwatch.GetTimestamp();
  var previous = start;
  var memory = GC.GetAllocatedBytesForCurrentThread();
  FrameSample? last = null;
  while (true) {
    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    if (last is { } sample) {
      // A frame only ends here, so nothing in it is left out.
      sample = sample with { Frame = elapsed, TotalAllocated = allocated - memory };
      if (options.BenchmarkSeconds is { } duration) {
        var measured = Stopwatch.GetElapsedTime(start, now).TotalSeconds - WARMUP_SECONDS;
        if (measured > 0) { measurements.Add(sample); }

        if (measured >= duration) {
          Console.WriteLine(measurements);
          return 0;
        }
      }

      if (panel.IsVisible) { readings.Add(sample); }
    }

    (previous, memory) = (now, allocated);
    player.State.BeginFrame();
    if (!window.PumpEvents(player.State)) { return 0; }

    var seconds = MathF.Min((float)elapsed.TotalSeconds, 0.1f);
    var size = window.PixelSize;
    player.Update(seconds);
    var before = Stopwatch.GetTimestamp();
    UpdatePanel(size, seconds);
    var time = Stopwatch.GetElapsedTime(before);
    if (panel.IsQuitting) { return 0; }

    playground.Respond(player, panel.IsPointerOver);
    if (player.WasPressed(ShowcaseActions.Image)) {
      if (atlas is { } image) {
        renderer.RemoveImage(image);
        atlas = null;
      }
      else { atlas = renderer.AddImage(Atlas.Create()); }
    }

    playground.Camera.Update(seconds);
    var scene = GC.GetAllocatedBytesForCurrentThread();
    before = Stopwatch.GetTimestamp();
    playground.Update(seconds);
    var simulation = Stopwatch.GetElapsedTime(before);
    var extraction = PrepareScene(size);
    scene = GC.GetAllocatedBytesForCurrentThread() - scene;
    before = Stopwatch.GetTimestamp();
    DrawPanel(size);
    time += Stopwatch.GetElapsedTime(before);
    var rendering = GC.GetAllocatedBytesForCurrentThread();
    loading.Cover(frame, size);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    last = new FrameSample {
      Simulation = simulation, Extraction = extraction, Interface = time,
      Allocated = scene + GC.GetAllocatedBytesForCurrentThread() - rendering, Alive = playground.Stage.AliveCount,
      Statistics = renderer.Statistics
    };
  }

  // Returns the time to copy the particles.
  TimeSpan PrepareScene(Vector2 size) {
    frame.Clear();
    playground.FillScene(frame, size.X / size.Y);
    var before = Stopwatch.GetTimestamp();
    playground.Stage.FillParticles(frame, atlas);
    return Stopwatch.GetElapsedTime(before);
  }

  void UpdatePanel(Vector2 size, float seconds) {
    if (fonts.Update(size.Y, seconds)) { renderer.SetOverlayImage(fonts.Image); }

    panel.Update(size, seconds);
  }

  void DrawPanel(Vector2 size) {
    if (!panel.IsVisible) { return; }

    canvas.Begin(size);
    panel.Draw(canvas);
    CanvasExtractor.Extract(canvas, frame);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
