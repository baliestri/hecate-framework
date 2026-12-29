// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Prototype.Particles;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;

const float STEP_SECONDS = 1 / 60f; // Of a capture.
const double WARMUP_SECONDS = 2;

try {
  var options = ParticleOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - Particles");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  var meshes = Shapes.CreateAll().Select(renderer.AddMesh).ToArray();
  ImageId? atlas = options.IsPlain ? null : renderer.AddImage(Atlas.Create());
  var frame = new RenderFrame();
  var camera = new OrbitCamera { Target = new Vector3(0, 1.4f, 0) };
  camera.Zoom(options.Zoom + ParticleStage.GetDefaultZoom(options.Preset));
  camera.Turn(options.Turns);
  camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
  var stage = new ParticleStage(meshes, options.Preset, options.Count);
  stage.Viewer = camera.Direction;
  var light = options.Light ?? ParticleStage.GetDefaultLight(options.Preset);

  if (options.Capture is { } path) {
    for (var step = 1; step <= options.CaptureMilliseconds * 60L / 1000; step++) stage.Update(STEP_SECONDS);

    PrepareScene(options.Width / (float)options.Height);
    stage.FillParticles(frame, atlas);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  var presets = Enum.GetValues<ParticlePreset>();
  Console.WriteLine(
    $"1 to {presets.Length}: {string.Join(", ", presets).ToLowerInvariant()}. L: next light. I: image or colors. " +
    "Enter: stop or start the emitters. Q, E: turn. Wheel: zoom. Space: stop the time. Escape: close.");
  var input = new InputState();
  var isPaused = false;
  var measurements = new Measurements();
  if (options.BenchmarkSeconds is not null) { device.SetVerticalSync(false); }

  var start = Stopwatch.GetTimestamp();
  var previous = start;
  while (true) {
    var memory = GC.GetAllocatedBytesForCurrentThread();
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    previous = now;
    for (var index = 0; index < presets.Length; index++)
      if (input.WasPressed(Key.Digit1 + index)) {
        camera.Zoom(ParticleStage.GetDefaultZoom(presets[index]) - ParticleStage.GetDefaultZoom(stage.Preset));
        stage = new ParticleStage(meshes, presets[index], options.Count);
        light = options.Light ?? ParticleStage.GetDefaultLight(presets[index]);
      }

    if (input.WasPressed(Key.L)) { light = (SceneLight)(((int)light + 1) % Enum.GetValues<SceneLight>().Length); }

    if (input.WasPressed(Key.I)) {
      if (atlas is { } image) {
        renderer.RemoveImage(image);
        atlas = null;
      }
      else { atlas = renderer.AddImage(Atlas.Create()); }
    }

    if (input.WasPressed(Key.Enter)) { stage.Toggle(); }

    if (input.WasPressed(Key.Space)) { isPaused = !isPaused; }

    if (input.WasPressed(Key.Q)) { camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { camera.Turn(1); }

    var seconds = MathF.Min((float)elapsed.TotalSeconds, 0.1f);
    camera.Zoom(input.Wheel);
    camera.Update(seconds);

    var before = Stopwatch.GetTimestamp();
    stage.Viewer = camera.Direction;
    if (!isPaused) { stage.Update(seconds); }

    var simulation = Stopwatch.GetElapsedTime(before);
    var size = window.PixelSize;
    PrepareScene(size.X / size.Y);
    before = Stopwatch.GetTimestamp();
    stage.FillParticles(frame, atlas);
    var extraction = Stopwatch.GetElapsedTime(before);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    if (options.BenchmarkSeconds is not { } duration) { continue; }

    var measured = Stopwatch.GetElapsedTime(start).TotalSeconds - WARMUP_SECONDS;
    if (measured <= 0) { continue; }

    measurements.Add(simulation, extraction, elapsed, GC.GetAllocatedBytesForCurrentThread() - memory,
      stage.AliveCount, renderer.Statistics);
    if (measured < duration) { continue; }

    Console.WriteLine(measurements);
    return 0;
  }

  void PrepareScene(float aspect) {
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    stage.FillScene(frame, light);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
