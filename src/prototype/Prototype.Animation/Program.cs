// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Prototype.Animation;
using Sylphie.Assets;
using Sylphie.Core;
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
  var puppet = new SampledPuppet(model);
  var color = LinearColor.FromRgb(0x4F8FBF);
  var frame = new RenderFrame();
  var camera = new OrbitCamera { Target = new Vector3(0, 1.6f, 0) };
  camera.Turn(options.Turns);
  camera.Zoom(OrbitCamera.MAXIMUM_HEIGHT);
  camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.

  if (options.Capture is { } path) {
    PrepareFrame(options.Clip, options.CaptureMilliseconds / 1000f, options.Width / (float)options.Height);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  Console.WriteLine("1, 2, 3, 4: idle, walk, jump, wave. Q, E: turn. Wheel: zoom. Escape: close.");
  var input = new InputState();
  var clip = options.Clip;
  var time = 0f;
  var previous = Stopwatch.GetTimestamp();
  while (true) {
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    time += seconds;
    foreach (var choice in Enum.GetValues<PuppetClip>()) {
      if (!input.WasPressed(Key.Digit1 + (int)choice)) { continue; }

      clip = choice;
      time = 0;
    }

    if (input.WasPressed(Key.Q)) { camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { camera.Turn(1); }

    camera.Zoom(input.Wheel);
    camera.Update(seconds);
    var size = window.PixelSize;
    PrepareFrame(clip, time, size.X / size.Y);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void PrepareFrame(PuppetClip shown, float moment, float aspect) {
    puppet.Show(shown, moment);
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    model.Draw(frame, puppet.Matrices, Matrix4x4.Identity, color);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
