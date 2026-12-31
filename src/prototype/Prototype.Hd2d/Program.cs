// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Prototype.Hd2d;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;
using Sylphie.UI;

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
    new Walker(options.Place, float.DegreesToRadians(options.Facing)));
  ICamera camera = options.HasPerspective ? new PerspectiveCamera() : new OrbitCamera();
  camera.Target = stage.Target;
  camera.Turn(options.Turns);
  camera.Zoom(options.Zoom);
  var frame = new RenderFrame();
  var choices = new Choices(options);
  var readings = new Readings();
  var player = ShowcaseActions.CreatePlayer(new InputState());
  var fonts = ShowcaseTheme.CreateAtlas();
  var canvas = new Canvas(fonts);
  var panel = new VillagePanel(fonts, player, choices, readings, window.GetLabel, options.Panel);
  if (options.Capture is { } path) {
    camera.Update(60);
    choices.Apply(stage);
    var target = new Vector2(options.Width, options.Height);
    for (var step = 1; step <= options.CaptureMilliseconds * 60L / 1000; step++)
      stage.Update(options.Walk, camera, target.X / target.Y, STEP_SECONDS);

    // The second frame has the focus that the first one gave.
    for (var step = 0; step < 2; step++) UpdatePanel(target, 1);

    PrepareFrame(target);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  // With everything, so that no effect stops the village for a moment when it is turned on.
  choices.Apply(stage);
  frame.Projection = camera.GetProjection(window.PixelSize.X / window.PixelSize.Y);
  stage.FillToPrepare(frame, camera);
  renderer.Prepare(frame);
  Console.WriteLine("W, A, S, D: walk. Q, E: turn. Wheel: zoom. F1: panel. L: day or night. R: rain. " +
                    "Space: stop the time. Escape: close.");
  var previous = Stopwatch.GetTimestamp();
  var memory = GC.GetAllocatedBytesForCurrentThread();
  FrameSample? last = null;
  while (true) {
    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    // A frame only ends here, so nothing in it is left out.
    if (last is { } sample &&
        panel.IsVisible) { readings.Add(sample with { Frame = elapsed, Allocated = allocated - memory }); }

    (previous, memory) = (now, allocated);
    var seconds = MathF.Min((float)elapsed.TotalSeconds, LONGEST_SECONDS);
    player.State.BeginFrame();
    if (!window.PumpEvents(player.State)) { return 0; }

    var size = window.PixelSize;
    player.Update(seconds);
    UpdatePanel(size, seconds);
    if (panel.IsQuitting) { return 0; }

    choices.Respond(player, camera, panel.IsPointerOver);
    choices.Apply(stage);
    camera.Update(seconds);
    if (!choices.IsStopped.Value) {
      stage.Update(player.Read(ShowcaseActions.Walk), camera, size.X / size.Y, seconds);
    }

    PrepareFrame(size);
    var preparation = Stopwatch.GetElapsedTime(now);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    last = new FrameSample {
      Preparation = preparation + renderer.Statistics.Recording, Alive = stage.Effects.AliveCount,
      Statistics = renderer.Statistics
    };
  }

  void PrepareFrame(Vector2 size) {
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(size.X / size.Y);
    stage.Fill(frame, camera);
    if (!panel.IsVisible) { return; }

    canvas.Begin(size);
    panel.Draw(canvas);
    CanvasExtractor.Extract(canvas, frame);
  }

  void UpdatePanel(Vector2 size, float seconds) {
    if (fonts.Update(size.Y, seconds)) { renderer.SetOverlayImage(fonts.Image); }

    panel.Update(size, seconds);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
