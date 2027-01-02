// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;
using Prototype.Loading;
using Prototype.Scene;

const double WARMUP_SECONDS = 2;

try {
  var options = SceneOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Scene", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 0,
    options is { Capture: null, BenchmarkSeconds: null, Reloads: null });
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  using var scene = new SceneLoader(renderer, TimeSpan.FromMilliseconds(options.DelayMilliseconds));
  if (!loading.Finish()) { return 0; }

  // From here on, the scene shows how much of it is loaded by itself.
  renderer.SetOverlayImage(LoadingBar.Image);
  scene.Load(options.Landmark);
  var frame = new RenderFrame();
  // Both receive the same commands, so going from one to the other keeps the turn and the zoom.
  ICamera[] cameras = [new OrbitCamera(), new PerspectiveCamera()];
  var shown = options.HasPerspective ? 1 : 0;
  foreach (var camera in cameras) {
    camera.Turn(options.Turns);
    camera.Update(options.Turns * OrbitCamera.TURN_SECONDS);
  }

  if (options.Capture is { } path) {
    const float STEP = 1f / 60;
    scene.Finish();
    var aspect = options.Width / (float)options.Height;
    for (var step = 0; step <= options.CaptureMilliseconds * 60 / 1000; step++)
      PrepareFrame(options.Pointer, aspect, STEP);

    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  Console.WriteLine("Click: paint a block. R: go to the other scene. Q, E: turn. Wheel: zoom. " +
                    "K: change the camera. Escape: close.");
  var statistics = new FrameStatistics();
  var reloads = options.Reloads is { } count ? new ReloadStatistics(count) : null;
  if (options.BenchmarkSeconds is not null ||
      reloads is not null) { device.SetVerticalSync(false); }

  if (options.BenchmarkSeconds is not null) { scene.Finish(); }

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
    if (input.WasPressed(Key.K)) { shown = (shown + 1) % cameras.Length; }

    if (input.WasPressed(Key.R)) { scene.Load(Other(scene.Landmark)); }

    // Nobody would read the message and choose another scene while measuring.
    try { scene.Update(); }
    catch (AssetException error) when (reloads is null) { Console.Error.WriteLine(error.Message); }

    var turn = (input.WasPressed(Key.E) ? 1 : 0) - (input.WasPressed(Key.Q) ? 1 : 0);
    foreach (var camera in cameras) {
      camera.Turn(turn);
      camera.Zoom(input.Wheel);
      camera.Update(seconds);
    }

    var size = window.PixelSize;
    PrepareFrame(options.BenchmarkSeconds is null ? input.Pointer : Circle(total), size.X / size.Y, seconds);
    if (input.WasPressed(PointerButton.Left)) { scene.Stage?.Click(); }

    if (scene.Progress is { } progress) { LoadingBar.Draw(frame, size, progress); }

    loading.Cover(frame, size);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    if (reloads is not null &&
        scene.Stage is not null) {
      if (!reloads.Count(Console.Out)) { return 0; }

      scene.Load(Other(scene.Landmark));
    }
  }

  void PrepareFrame(Vector2? pointer, float aspect, float seconds) {
    var camera = cameras[shown];
    scene.Stage?.Update(camera, pointer, aspect, seconds);
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    scene.Extractor?.Extract(frame);
  }

  static Landmark Other(Landmark landmark) {
    return landmark == Landmark.Tower ? Landmark.Arch : Landmark.Tower;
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
