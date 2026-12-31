// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Prototype.Hd2d;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;

const float STEP_SECONDS = 1 / 60f; // Of a capture.
const float LONGEST_SECONDS = 0.1f;

try {
  var options = VillageOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - The Lantern Village");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  var images = Pictures.Files.Select(file
      => renderer.AddImage(ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, file)), ImageFilter.Nearest))
    .ToArray();
  var data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, Models.FILE));
  using var upload = renderer.BeginUpload(Models.Sort(data), [.. data.Images.Select(renderer.AddImage)]);
  while (upload.Advance()) {
    // They are small enough for the window to wait.
  }

  var stage = new VillageStage(upload.Complete(), Models.GetPanes(data), images,
      new Walker(options.Place, float.DegreesToRadians(options.Facing)))
    { IsNight = options.IsNight };
  ICamera camera = options.HasPerspective ? new PerspectiveCamera() : new OrbitCamera();
  camera.Target = stage.Target;
  camera.Turn(options.Turns);
  camera.Zoom(options.Zoom);
  var frame = new RenderFrame();
  if (options.Capture is { } path) {
    camera.Update(60);
    var aspect = (float)options.Width / options.Height;
    for (var step = 1; step <= options.CaptureMilliseconds * 60L / 1000; step++)
      stage.Update(options.Walk, camera, aspect, STEP_SECONDS);

    PrepareFrame(aspect);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  Console.WriteLine("W, A, S, D: walk. Q, E: turn. Wheel: zoom. L: day or night. Space: stop the time. Escape: close.");
  var player = ShowcaseActions.CreatePlayer(new InputState());
  var isStopped = false;
  var previous = Stopwatch.GetTimestamp();
  while (true) {
    var now = Stopwatch.GetTimestamp();
    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, LONGEST_SECONDS);
    previous = now;
    player.State.BeginFrame();
    if (!window.PumpEvents(player.State)) { return 0; }

    player.Update(seconds);
    if (player.WasPressed(ShowcaseActions.Quit)) { return 0; }

    if (player.WasPressed(ShowcaseActions.Light)) { stage.IsNight = !stage.IsNight; }

    if (player.WasPressed(ShowcaseActions.Pause)) { isStopped = !isStopped; }

    camera.Turn((player.WasPressed(ShowcaseActions.TurnRight) ? 1 : 0) -
                (player.WasPressed(ShowcaseActions.TurnLeft) ? 1 : 0));
    camera.Zoom(player.Read(ShowcaseActions.Zoom));
    camera.Update(seconds);
    var size = window.PixelSize;
    if (!isStopped) { stage.Update(player.Read(ShowcaseActions.Walk), camera, size.X / size.Y, seconds); }

    PrepareFrame(size.X / size.Y);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void PrepareFrame(float aspect) {
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    stage.Fill(frame, camera);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
