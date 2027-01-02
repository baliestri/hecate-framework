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
using Prototype.Liquids;
using Prototype.Loading;

const double WARMUP_SECONDS = 2;
const float STEP_SECONDS = 1 / 60f;
const float FADE_SPEED = 0.6f;
const float LAMP_EMISSION = 2;
const float LOW_ELEVATION = 0.33f; // In radians, as the next one.
const float LOW_FIELD_OF_VIEW = 0.6f;

try {
  var options = LiquidOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Liquids", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 8, options.Capture is null && options.BenchmarkSeconds is null);
  var createShapes = loading.Begin(() => (Shapes.CreateSurface(LiquidStage.TANK_SIDE), RiverShapes.CreateWater()));
  var readFont = loading.Begin(ShowcaseFont.Load);
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  var (tank, river) = loading.Wait(createShapes);
  var meshes = new StageMeshes(renderer.AddMesh(Shapes.CreateGround()), renderer.AddMesh(Shapes.CreateSurface(1)),
    renderer.AddMesh(Shapes.CreateBox()), renderer.AddMesh(Shapes.CreateSurface(LiquidStage.POND_SIDE)),
    renderer.AddMesh(tank), renderer.AddMesh(tank, renderer.AddImage(Shapes.CreateCrust(), ImageFilter.Nearest)),
    renderer.AddMesh(Shapes.CreateBox(LAMP_EMISSION)), renderer.AddMesh(RiverShapes.CreateGround()),
    renderer.AddMesh(river.Slope), renderer.AddMesh(river.Fall), renderer.AddMesh(river.Pool));
  loading.Step();
  var images = new StageImages(renderer.AddImage(Shapes.CreateBird(), ImageFilter.Nearest),
    renderer.AddImage(Shapes.CreateReeds(), ImageFilter.Nearest), renderer.AddImage(Shapes.CreatePuff()));
  loading.Step();
  var presets = Enum.GetValues<LiquidPreset>();
  var looks = Enum.GetValues<LiquidLook>();
  var flow = new RiverFlow(options.Speed, options.Shift);
  var stages = presets.Select(preset => new LiquidStage(meshes, images, preset) {
    HasLiquids = options.HasLiquids, HasOcclusion = options.HasOcclusion, Opacity = options.Opacity,
    Water = options.CreateWater(), Light = options.Light, Effects = options.Effects,
    Flow = flow
  }).ToArray();
  var mix = new WaterMix(options.CreateWater(), options.Speed);
  var look = Array.IndexOf(looks, options.Look);
  // Neither a capture nor a measure has the panel.
  var hasPanel = options.Capture is null && options.BenchmarkSeconds is null;
  var canvas = new Canvas(loading.Wait(readFont));
  var shown = Array.IndexOf(presets, options.Preset);
  var frame = new RenderFrame { Resolution = SceneResolution.FromScale(options.Resolution) };
  // Both cameras receive the same commands, so going from one to the other keeps the turn and the zoom.
  ICamera[] cameras = [
    new OrbitCamera(), new PerspectiveCamera(),
    new PerspectiveCamera { Elevation = LOW_ELEVATION, FieldOfView = LOW_FIELD_OF_VIEW }
  ];
  var view = (int)options.View;
  foreach (var camera in cameras) {
    camera.Turn(options.Turns);
    camera.Zoom(options.Zoom);
    camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
  }

  if (options.Capture is { } path) {
    // The spray depends on what came before, so the time advances as it would in the window.
    for (var step = 1; step <= options.CaptureMilliseconds * 60L / 1000; step++) stages[shown].Update(STEP_SECONDS);

    PrepareFrame(new Vector2(options.Width, options.Height), options.CaptureMilliseconds / 1000d);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  // Each way of drawing the liquids that the keys can reach, so that none of them stops the image for a moment.
  foreach (var effects in Enum.GetValues<LiquidEffects>()) {
    foreach (var stage in stages) stage.Effects = effects;

    PrepareFrame(new Vector2(options.Width, options.Height), 0);
    renderer.Prepare(frame, hasLiquids: true);
    loading.Step();
  }

  foreach (var stage in stages) stage.Effects = options.Effects;

  if (!loading.Finish()) { return 0; }

  renderer.SetOverlayImage(canvas.Font.Data.Image);
  Console.WriteLine(
    $"1 to 4: {string.Join(", ", presets).ToLowerInvariant()}. N: day and night. K: change the camera. " +
    "R: calm, windy, or turbulent water. Up, Down: choose a value of the water. Left, Right: change it. " +
    "H: hide the values. L: liquids. F: effects. C: dark corners. O, P: opacity. Q, E: turn. Wheel: zoom. " +
    "G: stop the river, and let it run again. Space: stop the time. Escape: close.");
  var statistics = new FrameStatistics();
  var isStopped = false;
  var time = 0d;
  if (options.BenchmarkSeconds is not null) { device.SetVerticalSync(false); }

  var start = Stopwatch.GetTimestamp();
  var previous = start;
  var allocated = 0L;
  while (true) {
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    previous = now;
    if (options.BenchmarkSeconds is { } duration) {
      var measured = Stopwatch.GetElapsedTime(start, now).TotalSeconds - WARMUP_SECONDS;
      if (measured > 0) { statistics.Add(elapsed, allocated); }

      if (measured >= duration) {
        Console.WriteLine(statistics);
        return 0;
      }
    }

    var seconds = MathF.Min((float)elapsed.TotalSeconds, 0.1f);
    for (var index = 0; index < presets.Length; index++)
      if (input.WasPressed(Key.Digit1 + index)) { shown = index; }

    if (input.WasPressed(Key.Space)) { isStopped = !isStopped; }

    if (input.WasPressed(Key.K)) { view = (view + 1) % cameras.Length; }

    if (input.WasPressed(Key.G)) { flow.IsStopped = !flow.IsStopped; }

    if (input.WasPressed(Key.H)) { hasPanel = !hasPanel; }

    ChangeWater();
    ChangeStages(seconds);
    var turn = GetPress(Key.Q, Key.E);
    foreach (var camera in cameras) {
      camera.Turn(turn);
      camera.Zoom(input.Wheel);
      camera.Update(seconds);
    }

    if (!isStopped) {
      time += seconds;
      foreach (var stage in stages) stage.Update(seconds);
    }

    var size = window.PixelSize;
    var memory = GC.GetAllocatedBytesForCurrentThread();
    PrepareFrame(size, time);
    loading.Cover(frame, size);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    allocated = GC.GetAllocatedBytesForCurrentThread() - memory;
  }

  void ChangeWater() {
    if (input.WasPressed(Key.R)) { mix.Show(looks[look = (look + 1) % looks.Length]); }

    if (GetPress(Key.Up, Key.Down) is var step and not 0) { mix.Choose(step); }

    if (GetPress(Key.Left, Key.Right) is var direction and not 0) { mix.Change(direction); }
  }

  int GetPress(Key negative, Key positive) {
    return (input.WasPressed(positive) ? 1 : 0) - (input.WasPressed(negative) ? 1 : 0);
  }

  void ChangeStages(float seconds) {
    flow.Speed = mix.Speed;
    var fade = ((input.IsDown(Key.P) ? 1 : 0) - (input.IsDown(Key.O) ? 1 : 0)) * FADE_SPEED * seconds;
    foreach (var stage in stages) {
      stage.Opacity = Math.Clamp(stage.Opacity + fade, 0, 1);
      stage.Water = mix.Water;
      if (input.WasPressed(Key.N)) {
        stage.Light = stage.Light is LiquidLight.Day ? LiquidLight.Night : LiquidLight.Day;
      }

      if (input.WasPressed(Key.L)) { stage.HasLiquids = !stage.HasLiquids; }

      if (input.WasPressed(Key.C)) { stage.HasOcclusion = !stage.HasOcclusion; }

      if (input.WasPressed(Key.F)) { stage.Effects = (LiquidEffects)(((int)stage.Effects + 1) % 4); }
    }
  }

  void PrepareFrame(Vector2 size, double moment) {
    var camera = cameras[view];
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(size.X / size.Y);
    stages[shown].Fill(frame, camera, moment);
    if (!hasPanel) { return; }

    canvas.Begin(size);
    WaterPanel.Draw(canvas, mix.Lines);
    CanvasExtractor.Extract(canvas, frame);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
