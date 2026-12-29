// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Prototype.Animation;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;

try {
  var options = AnimationOptions.Parse(args);
  var data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "puppet.glb"));
  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - Animation");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  var model = new PuppetModel(data, [.. data.Meshes.Select(renderer.AddMesh)]);
  var stage = new PuppetStage(model, options.From ?? options.Clip);
  var frame = new RenderFrame();
  var camera = new OrbitCamera { Target = new Vector3(0, 1.6f, 0) };
  camera.Turn(options.Turns);
  camera.Zoom(OrbitCamera.MAXIMUM_HEIGHT);
  camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.

  if (options.Capture is { } path) {
    if (options.From is { } from) {
      // A quarter of the way, because every clip begins almost at rest and there would be little to see.
      stage.Advance(model.GetClip(from).Seconds / 4);
      stage.Play(options.Clip);
    }

    stage.Advance(options.CaptureMilliseconds / 1000f);
    PrepareFrame(options.Width / (float)options.Height);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  Console.WriteLine("Blue: with an animator. Red: sampled.");
  Console.WriteLine("1, 2, 3, 4: idle, walk, jump, wave. Space: pause. Period: step. Minus, Equals: speed.");
  Console.WriteLine("Q, E: turn. Wheel: zoom. Escape: close.");
  var input = new InputState();
  var previous = Stopwatch.GetTimestamp();
  while (true) {
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    foreach (var choice in Enum.GetValues<PuppetClip>())
      if (input.WasPressed(Key.Digit1 + (int)choice)) { stage.Play(choice); }

    if (input.WasPressed(Key.Space)) { stage.TogglePause(); }

    if (input.WasPressed(Key.Period)) { stage.Step(); }

    if (input.WasPressed(Key.Minus)) { stage.ChangeSpeed(-1); }

    if (input.WasPressed(Key.Equals)) { stage.ChangeSpeed(1); }

    stage.Advance(seconds);

    if (input.WasPressed(Key.Q)) { camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { camera.Turn(1); }

    camera.Zoom(input.Wheel);
    camera.Update(seconds);
    var size = window.PixelSize;
    PrepareFrame(size.X / size.Y);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void PrepareFrame(float aspect) {
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    stage.Draw(frame);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
