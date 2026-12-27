// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Prototype.Lighting;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;

try {
  var options = LightingOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - Lighting");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  var scene = new LightingScene([.. LightingScene.CreateMeshes().Select(renderer.AddMesh)]);
  var frame = new RenderFrame();
  var camera = new OrbitCamera { Target = new Vector3(0, 1, 0) };
  camera.Turn(options.Turns);
  camera.Update(options.Turns * OrbitCamera.TURN_SECONDS);

  if (options.Capture is { } path) {
    PrepareFrame(options.Preset, options.Width / (float)options.Height, options.CaptureMilliseconds / 1000f);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  Console.WriteLine("1, 2, 3: day, dusk, night. Q, E: turn. Wheel: zoom. Space: stop the time. Escape: close.");
  var input = new InputState();
  var preset = options.Preset;
  var isStopped = false;
  var time = 0f;
  var previous = Stopwatch.GetTimestamp();
  while (true) {
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    if (input.WasPressed(Key.Digit1)) { preset = LightPreset.Day; }

    if (input.WasPressed(Key.Digit2)) { preset = LightPreset.Dusk; }

    if (input.WasPressed(Key.Digit3)) { preset = LightPreset.Night; }

    if (input.WasPressed(Key.Space)) { isStopped = !isStopped; }

    if (input.WasPressed(Key.Q)) { camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { camera.Turn(1); }

    camera.Zoom(input.Wheel);
    camera.Update(seconds);
    if (!isStopped) { time += seconds; }

    var size = window.PixelSize;
    PrepareFrame(preset, size.X / size.Y, time);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void PrepareFrame(LightPreset shown, float aspect, float moment) {
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    scene.Fill(frame, shown, moment);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
