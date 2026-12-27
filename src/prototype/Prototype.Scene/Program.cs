// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Prototype.Scene;
using Roxy.Entities;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;

const double WARMUP_SECONDS = 2;

try {
  var options = SceneOptions.Parse(args);
  var data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "shapes.glb"));
  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - Scene");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  using var world = new RuntimeBuilder().AddModule<EngineModule>().AddModule<SceneModule>().Build().CreateWorld();
  var stage = new SceneStage(world, new ShapeModel(data, [.. data.Meshes.Select(renderer.AddMesh)]));
  var extractor = new RenderExtractor(world);
  var frame = new RenderFrame();
  var camera = new OrbitCamera();
  camera.Turn(options.Turns);
  camera.Update(options.Turns * OrbitCamera.TURN_SECONDS);

  if (options.Capture is { } path) {
    const float STEP = 1f / 60;
    var aspect = options.Width / (float)options.Height;
    for (var step = 0; step <= options.CaptureMilliseconds * 60 / 1000; step++)
      PrepareFrame(options.Pointer, aspect, STEP);

    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  Console.WriteLine("Click: paint a block. Q, E: turn. Wheel: zoom. Escape: close.");
  var input = new InputState();
  var statistics = new FrameStatistics();
  if (options.BenchmarkSeconds is not null) { device.SetVerticalSync(false); }

  var start = Stopwatch.GetTimestamp();
  var previous = start;
  while (true) {
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var total = Stopwatch.GetElapsedTime(start, now).TotalSeconds;
    if (options.BenchmarkSeconds is { } duration) {
      var measured = total - WARMUP_SECONDS;
      if (measured > 0) { statistics.Add(Stopwatch.GetElapsedTime(previous, now)); }

      if (measured >= duration) {
        Console.WriteLine(statistics);
        return 0;
      }
    }

    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    if (input.WasPressed(Key.Q)) { camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { camera.Turn(1); }

    camera.Zoom(input.Wheel);
    camera.Update(seconds);
    var size = window.PixelSize;
    PrepareFrame(options.BenchmarkSeconds is null ? input.Pointer : Circle(total), size.X / size.Y, seconds);
    if (input.WasPressed(PointerButton.Left)) { stage.Click(); }

    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void PrepareFrame(Vector2? pointer, float aspect, float seconds) {
    stage.Update(camera, pointer, aspect, seconds);
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    extractor.Extract(frame);
  }

  // The same path in every measurement, whatever the real pointer does.
  static Vector2 Circle(double time) {
    var (sine, cosine) = MathF.SinCos((float)time);
    return new Vector2(0.5f + 0.15f * cosine, 0.5f + 0.15f * sine);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
