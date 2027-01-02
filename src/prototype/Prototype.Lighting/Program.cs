// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;
using Prototype.Lighting;
using Prototype.Loading;

const float MOVE_SPEED = 10; // Meters per second.
const double WARMUP_SECONDS = 2;

try {
  var options = LightingOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Lighting", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 2, options.Capture is null && options.BenchmarkSeconds is null);
  var createShapes = loading.Begin(() => LightingScene.CreateMeshes().ToArray());
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  var shapes = loading.Wait(createShapes);
  var meshes = shapes.Select(renderer.AddMesh).ToArray();
  loading.Step();
  var scene = new LightingScene(meshes) { LampCount = options.Lamps, Opacity = options.Opacity };
  var frame = new RenderFrame();
  var camera = new OrbitCamera { Target = new Vector3(options.Target.X, 1, options.Target.Y) };
  camera.Zoom(options.Zoom);
  camera.Turn(options.Turns);
  camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.

  if (options.Capture is { } path) {
    PrepareFrame(options.Preset, options.Width / (float)options.Height, options.CaptureMilliseconds / 1000f);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  if (!loading.Finish()) { return 0; }

  Console.WriteLine(
    "1, 2, 3, 4, 5, 6: day, dusk, night, wide, lamps, fade. Arrows: move. Q, E: turn. Wheel: zoom. " +
    "Space: stop the time. Escape: close.");
  var preset = options.Preset;
  var isStopped = false;
  var time = 0f;
  var statistics = new FrameStatistics();
  if (options.BenchmarkSeconds is not null) { device.SetVerticalSync(false); }

  var start = Stopwatch.GetTimestamp();
  var previous = start;
  while (true) {
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    if (options.BenchmarkSeconds is { } duration) {
      var measured = Stopwatch.GetElapsedTime(start, now).TotalSeconds - WARMUP_SECONDS;
      if (measured > 0) { statistics.Add(Stopwatch.GetElapsedTime(previous, now)); }

      if (measured >= duration) {
        Console.WriteLine(statistics);
        return 0;
      }
    }

    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    if (input.WasPressed(Key.Digit1)) { preset = LightPreset.Day; }

    if (input.WasPressed(Key.Digit2)) { preset = LightPreset.Dusk; }

    if (input.WasPressed(Key.Digit3)) { preset = LightPreset.Night; }

    if (input.WasPressed(Key.Digit4)) { preset = LightPreset.Wide; }

    if (input.WasPressed(Key.Digit5)) { preset = LightPreset.Lamps; }

    if (input.WasPressed(Key.Digit6)) { preset = LightPreset.Fade; }

    if (input.WasPressed(Key.Space)) { isStopped = !isStopped; }

    if (input.WasPressed(Key.Q)) { camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { camera.Turn(1); }

    var move = new Vector2(GetAxis(Key.Left, Key.Right), GetAxis(Key.Down, Key.Up));
    camera.Target = LightingScene.Move(camera.Target, camera.Right, move * MOVE_SPEED * seconds);
    camera.Zoom(input.Wheel);
    camera.Update(seconds);
    if (!isStopped) { time += seconds; }

    var size = window.PixelSize;
    PrepareFrame(preset, size.X / size.Y, time);
    loading.Cover(frame, size);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  float GetAxis(Key negative, Key positive) {
    return (input.IsDown(positive) ? 1 : 0) - (input.IsDown(negative) ? 1 : 0);
  }

  void PrepareFrame(LightPreset shown, float aspect, float moment) {
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    frame.Air = options.Air;
    scene.Fill(frame, shown, moment);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
