// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;
using Hecate.UI;
using Prototype.Hd2d;
using Prototype.Loading;

const float STEP_SECONDS = 1 / 60f; // Of a capture.
const float LONGEST_SECONDS = 0.1f;
const double WARMUP_SECONDS = 2; // Of a benchmark.

try {
  var options = VillageOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - The Lantern Village", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 7, options.Capture is null && options.BenchmarkSeconds is null);
  var readPictures = loading.Begin(() => Pictures.Files
    .Select(file => ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, file))).ToArray());
  var readModel = loading.Begin(() => ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, Models.FILE)));
  var readFonts = loading.Begin(ShowcaseTheme.CreateAtlas);
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  var pictures = loading.Wait(readPictures);
  using var pictureUpload = renderer.BeginImageUpload(pictures, ImageFilter.Nearest);
  loading.Send(pictureUpload.Advance);
  var images = pictureUpload.Complete();
  loading.Step();
  var data = loading.Wait(readModel);
  using var modelImages = renderer.BeginImageUpload(data.Images);
  loading.Send(modelImages.Advance);
  using var upload = renderer.BeginUpload(Models.Sort(data), modelImages.Complete());
  loading.Send(upload.Advance);
  var stage = new VillageStage(upload.Complete(), Models.GetPanes(data), images,
    new Walker(options.Place, float.DegreesToRadians(options.Facing))) { HasTransparency = options.HasTransparency };
  loading.Step();
  var camera = new VillageCamera { HasPerspective = options.HasPerspective, Target = stage.Target };
  camera.Turn(options.Turns);
  camera.Zoom(options.Zoom);
  var frame = new RenderFrame();
  var choices = new Choices(options);
  var readings = new Readings();
  var player = ShowcaseActions.CreatePlayer(input);
  var fonts = loading.Wait(readFonts);
  var canvas = new Canvas(fonts);
  var panel = new VillagePanel(fonts, player, choices, readings, window.GetLabel,
    options.BenchmarkSeconds is null ? options.Panel : null);
  if (options.Capture is { } path) {
    var target = new Vector2(options.Width, options.Height);
    Begin(target);
    // The second frame has the focus that the first one gave.
    for (var step = 0; step < 2; step++) UpdatePanel(target, 1);

    PrepareFrame(target);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  // With everything, so that no effect stops the village for a moment when it is turned on.
  choices.Apply(stage, camera);
  frame.Projection = camera.GetProjection(window.PixelSize.X / window.PixelSize.Y);
  stage.FillToPrepare(frame, camera);
  renderer.Prepare(frame);
  loading.Step();
  var height = window.PixelSize.Y;
  loading.Wait(loading.Begin(() => fonts.Update(height, 0)));
  if (!loading.Finish()) { return 0; }

  renderer.SetOverlayImage(fonts.Image);

  var measurements = options.BenchmarkSeconds is null ? null : new Measurements();
  if (measurements is not null) {
    Begin(window.PixelSize);
    device.SetVerticalSync(false);
  }

  Console.WriteLine("W, A, S, D: walk. Q, E: turn. Wheel: zoom. F1: panel. L: day or night. R: rain. " +
                    "K: camera. Space: stop the time. Escape: close.");
  var start = Stopwatch.GetTimestamp();
  var previous = start;
  var memory = GC.GetAllocatedBytesForCurrentThread();
  FrameSample? last = null;
  while (true) {
    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    // A frame only ends here, so nothing in it is left out.
    if (last is { } sample) {
      sample = sample with { Frame = elapsed, Allocated = allocated - memory };
      if (panel.IsVisible) { readings.Add(sample); }

      var measured = Stopwatch.GetElapsedTime(start, now).TotalSeconds - WARMUP_SECONDS;
      if (measured > 0) { measurements?.Add(sample); }

      if (measured >= options.BenchmarkSeconds) {
        Console.WriteLine(measurements);
        return 0;
      }
    }

    (previous, memory) = (now, allocated);
    var seconds = MathF.Min((float)elapsed.TotalSeconds, LONGEST_SECONDS);
    player.State.BeginFrame();
    if (!window.PumpEvents(player.State)) { return 0; }

    var size = window.PixelSize;
    player.Update(seconds);
    UpdatePanel(size, seconds);
    if (panel.IsQuitting) { return 0; }

    // Nobody changes what is measured.
    var isPlayed = measurements is null;
    if (isPlayed) { choices.Respond(player, camera, panel.IsPointerOver); }

    choices.Apply(stage, camera);
    camera.Update(seconds);
    if (!choices.IsStopped.Value) {
      stage.Update(isPlayed ? player.Read(ShowcaseActions.Walk) : Vector2.Zero, camera, size.X / size.Y, seconds);
    }

    PrepareFrame(size);
    var preparation = Stopwatch.GetElapsedTime(now);
    loading.Cover(frame, size);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    last = new FrameSample {
      Preparation = preparation + renderer.Statistics.Recording, Alive = stage.Effects.AliveCount,
      Statistics = renderer.Statistics
    };
  }

  // The same steps every time, so that what a capture shows and what a benchmark starts with do not change.
  void Begin(Vector2 size) {
    camera.Update(60);
    choices.Apply(stage, camera);
    for (var step = 1; step <= options.CaptureMilliseconds * 60L / 1000; step++)
      stage.Update(options.Walk, camera, size.X / size.Y, STEP_SECONDS);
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
