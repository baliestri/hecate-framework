// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Prototype.Liquids;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;

const double WARMUP_SECONDS = 2;
const float FADE_SPEED = 0.6f;

try {
  var options = LiquidOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - Liquids");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  MeshId[] meshes = [
    renderer.AddMesh(Shapes.CreateGround()), renderer.AddMesh(Shapes.CreateSurface()),
    renderer.AddMesh(Shapes.CreateBox())
  ];
  ImageId[] images = [
    renderer.AddImage(Shapes.CreateBird(), ImageFilter.Nearest),
    renderer.AddImage(Shapes.CreateReeds(), ImageFilter.Nearest),
    renderer.AddImage(Shapes.CreatePuff())
  ];
  var presets = Enum.GetValues<LiquidPreset>();
  var stages = presets.Select(preset => new LiquidStage(meshes, images, preset) {
    HasLiquids = options.HasLiquids, HasOcclusion = options.HasOcclusion, Opacity = options.Opacity,
    Clarity = options.Clarity, Effects = options.Effects
  }).ToArray();
  var shown = Array.IndexOf(presets, options.Preset);
  var frame = new RenderFrame { Resolution = SceneResolution.FromScale(options.Resolution) };
  // Both cameras receive the same commands, so going from one to the other keeps the turn and the zoom.
  ICamera[] cameras = [new OrbitCamera(), new PerspectiveCamera()];
  var view = options.HasPerspective ? 1 : 0;
  foreach (var camera in cameras) {
    camera.Turn(options.Turns);
    camera.Zoom(options.Zoom);
    camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
  }

  if (options.Capture is { } path) {
    PrepareFrame(options.Width / (float)options.Height, options.CaptureMilliseconds / 1000f);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  // Each way of drawing the liquids that the keys can reach, so that none of them stops the image for a moment.
  foreach (var effects in Enum.GetValues<LiquidEffects>()) {
    foreach (var stage in stages) stage.Effects = effects;

    PrepareFrame(options.Width / (float)options.Height, 0);
    renderer.Prepare(frame, hasLiquids: true);
  }

  foreach (var stage in stages) stage.Effects = options.Effects;

  Console.WriteLine(
    $"1, 2: {string.Join(", ", presets).ToLowerInvariant()}. L: liquids. F: effects. C: dark corners. " +
    "O, P: opacity. Q, E: turn. Wheel: zoom. K: change the camera. Space: stop the time. Escape: close.");
  var input = new InputState();
  var statistics = new FrameStatistics();
  var isStopped = false;
  var time = 0f;
  if (options.BenchmarkSeconds is not null) { device.SetVerticalSync(false); }

  var start = Stopwatch.GetTimestamp();
  var previous = start;
  var allocated = 0L;
  while (true) {
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    previous = now;
    if (options.BenchmarkSeconds is { } duration) {
      var measured = Stopwatch.GetElapsedTime(start, now).TotalSeconds - WARMUP_SECONDS;
      if (measured > 0) { statistics.Add(elapsed, allocated); }

      if (measured >= duration) {
        Console.WriteLine(statistics);
        return 0;
      }
    }

    var seconds = MathF.Min((float)elapsed.TotalSeconds, 0.1f);
    for (var index = 0; index < presets.Length; index++)
      if (input.WasPressed(Key.Digit1 + index)) { shown = index; }

    if (input.WasPressed(Key.Space)) { isStopped = !isStopped; }

    if (input.WasPressed(Key.K)) { view = (view + 1) % cameras.Length; }

    ChangeStages(seconds);
    var turn = (input.WasPressed(Key.E) ? 1 : 0) - (input.WasPressed(Key.Q) ? 1 : 0);
    foreach (var camera in cameras) {
      camera.Turn(turn);
      camera.Zoom(input.Wheel);
      camera.Update(seconds);
    }

    if (!isStopped) { time += seconds; }

    var size = window.PixelSize;
    var memory = GC.GetAllocatedBytesForCurrentThread();
    PrepareFrame(size.X / size.Y, time);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    allocated = GC.GetAllocatedBytesForCurrentThread() - memory;
  }

  void ChangeStages(float seconds) {
    var fade = ((input.IsDown(Key.P) ? 1 : 0) - (input.IsDown(Key.O) ? 1 : 0)) * FADE_SPEED * seconds;
    foreach (var stage in stages) {
      stage.Opacity = Math.Clamp(stage.Opacity + fade, 0, 1);
      if (input.WasPressed(Key.L)) { stage.HasLiquids = !stage.HasLiquids; }

      if (input.WasPressed(Key.C)) { stage.HasOcclusion = !stage.HasOcclusion; }

      if (input.WasPressed(Key.F)) { stage.Effects = (LiquidEffects)(((int)stage.Effects + 1) % 4); }
    }
  }

  void PrepareFrame(float aspect, float moment) {
    var camera = cameras[view];
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    stages[shown].Fill(frame, camera, moment);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
