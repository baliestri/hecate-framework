// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;
using Prototype.Images;
using Prototype.Loading;

const float STEP_SECONDS = 1 / 60f; // Of a capture.
const double WARMUP_SECONDS = 2;
const float SUN_SPEED = 45; // Degrees for each second.
const float FADE_SPEED = 0.6f;

try {
  var options = ImageOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Images", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 4, options.Capture is null && options.BenchmarkSeconds is null);
  var readPictures = loading.Begin(() => Pictures.Files.Select(picture => (picture.Filter,
    Data: ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", picture.File)))).ToArray());
  var readModel = loading.Begin(() => ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "Models",
    Models.FILE)));
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  var pictures = loading.Wait(readPictures);
  var images = pictures.Select(picture => renderer.AddImage(picture.Data, picture.Filter)).ToArray();
  loading.Step();
  var meshes = SendMeshes();
  loading.Step();
  var frame = new RenderFrame();
  var sun = options.Sun;
  var (stage, cameras) = Start(options.Preset, options.Opacity);
  var shown = options.HasPerspective ? 1 : 0;
  foreach (var camera in cameras) {
    camera.Turn(options.Turns);
    camera.Zoom(options.Zoom);
  }

  if (options.Capture is { } path) {
    foreach (var camera in cameras) camera.Update(60);

    for (var step = 1; step <= options.CaptureMilliseconds * 60L / 1000; step++) stage.Update(STEP_SECONDS);

    PrepareFrame((float)options.Width / options.Height);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  if (!loading.Finish()) { return 0; }

  var presets = Enum.GetValues<ImagePreset>();
  Console.WriteLine($"1 to 9, and 0: {string.Join(", ", presets).ToLowerInvariant()}. L: day or night. " +
                    "Left, right, up, down: move the sun. O, P: opacity. Q, E: turn. Wheel: zoom. " +
                    "K: change the camera. Space: stop the time. Escape: close.");
  var measurements = new Measurements();
  var isStopped = false;
  if (options.BenchmarkSeconds is not null) { device.SetVerticalSync(false); }

  var start = Stopwatch.GetTimestamp();
  var previous = start;
  FrameSample? last = null;
  while (true) {
    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    previous = now;
    if (last is { } sample &&
        options.BenchmarkSeconds is { } duration) {
      var measured = Stopwatch.GetElapsedTime(start, now).TotalSeconds - WARMUP_SECONDS;
      if (measured > 0) { measurements.Add(sample with { Frame = elapsed }); }

      if (measured >= duration) {
        Console.WriteLine(measurements);
        return 0;
      }
    }

    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var seconds = MathF.Min((float)elapsed.TotalSeconds, 0.1f);
    for (var index = 0; index < presets.Length; index++)
      // The key after the one of the 9 is the 0.
      if (input.WasPressed(Key.Digit0 + (index + 1) % 10)) { (stage, cameras) = Start(presets[index], stage.Opacity); }

    if (input.WasPressed(Key.L)) { sun = sun with { IsNight = !sun.IsNight }; }

    if (input.WasPressed(Key.Space)) { isStopped = !isStopped; }

    if (input.WasPressed(Key.K)) { shown = (shown + 1) % cameras.Length; }

    var move = SUN_SPEED * seconds;
    sun = sun.Move(GetAxis(Key.Left, Key.Right) * move, GetAxis(Key.Down, Key.Up) * move);
    stage.Opacity = Math.Clamp(stage.Opacity + GetAxis(Key.O, Key.P) * FADE_SPEED * seconds, 0, 1);
    var turn = (input.WasPressed(Key.E) ? 1 : 0) - (input.WasPressed(Key.Q) ? 1 : 0);
    foreach (var camera in cameras) {
      camera.Turn(turn);
      camera.Zoom(input.Wheel);
      camera.Update(seconds);
    }

    var size = window.PixelSize;
    var memory = GC.GetAllocatedBytesForCurrentThread();
    var before = Stopwatch.GetTimestamp();
    if (!isStopped) { stage.Update(seconds); }

    PrepareFrame(size.X / size.Y);
    var preparation = Stopwatch.GetElapsedTime(before);
    loading.Cover(frame, size);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    last = new FrameSample {
      Preparation = preparation, Allocated = GC.GetAllocatedBytesForCurrentThread() - memory,
      Images = frame.Billboards.Length, Statistics = renderer.Statistics
    };
  }

  IReadOnlyList<MeshId> SendMeshes() {
    var model = loading.Wait(readModel);
    using var upload = renderer.BeginUpload(Models.Sort(model), [.. model.Images.Select(renderer.AddImage)]);
    while (upload.Advance()) {
      // They are small enough for the window to wait.
    }

    return [
      .. Shapes.CreateAll().Select(renderer.AddMesh),
      renderer.AddMesh(Shapes.CreateFloor(), images[(int)Picture.Tiles]), .. upload.Complete()
    ];
  }

  // Both cameras receive the same commands, so going from one to the other keeps the turn and the zoom.
  (ImageStage Stage, ICamera[] Cameras) Start(ImagePreset preset, float opacity) {
    var target = ImageStage.GetTarget(preset);
    ICamera[] views = [new OrbitCamera { Target = target }, new PerspectiveCamera { Target = target }];
    foreach (var view in views) view.Zoom(ImageStage.GetDefaultZoom(preset));

    return (new ImageStage(meshes, images, preset, options.Cost) { Opacity = opacity }, views);
  }

  void PrepareFrame(float aspect) {
    var camera = cameras[shown];
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    stage.Fill(frame, camera, sun);
  }

  float GetAxis(Key negative, Key positive) {
    return (input.IsDown(positive) ? 1 : 0) - (input.IsDown(negative) ? 1 : 0);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
