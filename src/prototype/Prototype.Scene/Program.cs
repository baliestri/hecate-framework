// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Prototype.Scene;
using Roxy.Entities;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;

try {
  var options = SceneOptions.Parse(args);
  var data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "shapes.glb"));
  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - Scene");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  using var world = new RuntimeBuilder().AddModule<EngineModule>().Build().CreateWorld();
  var model = new ShapeModel(data, [.. data.Meshes.Select(renderer.AddMesh)]);
  model.Place(world);
  _ = new BlockField(world, model.GetMesh(ShapeModel.BLOCK));
  var extractor = new RenderExtractor(world);
  var frame = new RenderFrame();
  var camera = new OrbitCamera();
  camera.Turn(options.Turns);
  camera.Update(options.Turns * OrbitCamera.TURN_SECONDS);

  if (options.Capture is { } path) {
    PrepareFrame(options.Width / (float)options.Height);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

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
    extractor.Extract(frame);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
