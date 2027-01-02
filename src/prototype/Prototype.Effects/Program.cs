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
using Prototype.Effects;
using Prototype.Loading;

const float MOVE_SPEED = 10; // Meters per second.
const float AIR_SPEED = 2; // Also meters per second.
const double WARMUP_SECONDS = 2;

try {
  var options = EffectOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Effects", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 5, options.Capture is null && options.BenchmarkSeconds is null);
  var createShapes = loading.Begin(() => Shapes.CreateAll().ToArray());
  var readFont = loading.Begin(ShowcaseFont.Load);
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  var shapes = loading.Wait(createShapes);
  var stage = new EffectStage([.. shapes.Select(renderer.AddMesh)], renderer.AddImage(Pictures.CreateScene()));
  loading.Step();
  var tables = LoadTables();
  loading.Step();
  var canvas = new Canvas(loading.Wait(readFont));
  var frame = new RenderFrame();
  var shown = options.Preset;
  var resolution = options.Resolution;
  var cameras = CreateCameras(options.Zoom);
  var seen = options.HasPerspective ? 1 : 0;
  foreach (var camera in cameras) {
    camera.Turn(options.Turns);
    camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
  }

  var mix = new EffectMix(shown, cameras[seen].Distance, options.AmbientOcclusion, options.Bloom, options.Fog,
    options.DepthOfField, options.ColorGrading, options.Air) { Shape = options.Shape };
  var table = new TableCycle(tables, options.Table);

  if (options.Capture is { } path) {
    renderer.SetOverlayImage(canvas.Font.Data.Image);
    PrepareFrame(new Vector2(options.Width, options.Height));
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  Console.WriteLine("1 to 6: scenes of occlusion, bloom, fog, focus, colors, and air. " +
                    "O, B, F, D, G, L: turn each effect on and off. " +
                    "Z, X: make the effect of the scene weaker and stronger. R: change the resolution. " +
                    "T: go to the next color table. H: change the shape of the blur. C, V: lower and raise the air. " +
                    "S, P: turn the sun and the lanterns of its scene on and off. " +
                    "Arrows: move. Q, E: turn. Wheel: zoom. K: change the camera. Escape: close.");
  // So that no key that turns an effect on makes a frame late, while nothing moves yet. Going to another scene releases
  // what that scene does not use, and its keys then take the time to create it again.
  PrepareFrame(window.PixelSize);
  mix.FillToPrepare(frame);
  renderer.Prepare(frame);
  loading.Step();
  if (!loading.Finish()) { return 0; }

  renderer.SetOverlayImage(canvas.Font.Data.Image);
  var statistics = new FrameStatistics();
  var isNewScene = false;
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
        var size = window.PixelSize;
        var (width, height) = resolution.GetSize((int)size.X, (int)size.Y);
        Console.WriteLine($"scene={width}x{height} {statistics}");
        return 0;
      }
    }

    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    foreach (var effect in Enum.GetValues<ImageEffect>())
      if (input.WasPressed(Key.Digit1 + (int)effect)) {
        shown = effect;
        cameras = CreateCameras(0);
        mix = new EffectMix(shown, cameras[seen].Distance);
        table = new TableCycle(tables);
        isNewScene = true;
      }

    if (input.WasPressed(Key.O)) { mix.Toggle(ImageEffect.Occlusion); }

    if (input.WasPressed(Key.B)) { mix.Toggle(ImageEffect.Bloom); }

    if (input.WasPressed(Key.F)) { mix.Toggle(ImageEffect.Fog); }

    if (input.WasPressed(Key.D)) { mix.Toggle(ImageEffect.DepthOfField); }

    if (input.WasPressed(Key.H)) { mix.Shape = ShapePanel.GetNext(mix.Shape); }

    if (input.WasPressed(Key.G)) { mix.Toggle(ImageEffect.ColorGrading); }

    if (input.WasPressed(Key.T)) { table.Advance(); }

    if (input.WasPressed(Key.L)) { mix.Toggle(ImageEffect.Air); }

    if (input.WasPressed(Key.S)) { stage.HasSun = !stage.HasSun; }

    if (input.WasPressed(Key.P)) { stage.HasLanterns = !stage.HasLanterns; }

    if (input.WasPressed(Key.R)) { resolution = ResolutionPanel.GetNext(resolution); }

    if (input.WasPressed(Key.K)) { seen = (seen + 1) % cameras.Length; }

    mix.Strengthen(shown, GetAxis(Key.Z, Key.X) * seconds);
    table.Update(seconds);
    mix.RaiseAir(GetAxis(Key.C, Key.V) * AIR_SPEED * seconds);
    var turn = (input.WasPressed(Key.E) ? 1 : 0) - (input.WasPressed(Key.Q) ? 1 : 0);
    foreach (var camera in cameras) {
      camera.Turn(turn);
      var away = Vector3.Cross(Vector3.UnitY, camera.Right);
      camera.Target += (camera.Right * GetAxis(Key.Left, Key.Right) + away * GetAxis(Key.Down, Key.Up)) *
                       (MOVE_SPEED * seconds);
      camera.Zoom(input.Wheel);
      camera.Update(seconds);
    }

    PrepareFrame(window.PixelSize);
    loading.Cover(frame, window.PixelSize);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
    else if (isNewScene) {
      // What the effects of the scene before needed, which can take a while to be used again.
      renderer.ReleaseUnusedTextures();
      isNewScene = false;
    }

    statistics.Last = renderer.Statistics;
  }

  // The tables of the showcase, and then the files of the command line.
  (string Name, ColorTableId Table)[] LoadTables() {
    string?[] asked = [options.Table?.First, options.Table?.Second];
    return [
      .. Looks.Names.Select(name => (name, renderer.AddColorTable(Looks.Create(name)))),
      .. asked.OfType<string>().Except(Looks.Names, StringComparer.Ordinal).Select(file
        => (file, renderer.AddColorTable(ColorTableLoader.Load(file))))
    ];
  }

  // Both cameras receive the same commands, so going from one to the other keeps the turn, the zoom, and the place.
  ICamera[] CreateCameras(float zoom) {
    var target = new Vector3(0, 1, 0);
    ICamera[] created = [new OrbitCamera { Target = target }, new PerspectiveCamera { Target = target }];
    foreach (var camera in created) {
      camera.Zoom(EffectStage.GetDefaultZoom(shown) + zoom);
      camera.Update(2);
    }

    return created;
  }

  void PrepareFrame(Vector2 size) {
    var camera = cameras[seen];
    mix.Follow(camera.Distance);
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(size.X / size.Y);
    stage.Fill(frame, shown);
    mix.Fill(frame);
    frame.ColorLookup = table.GetLookup();
    frame.Resolution = resolution;
    canvas.Begin(size);
    Markers.Draw(canvas, mix);
    TextPanel.Draw(canvas, [
      .. ResolutionPanel.Describe(resolution, (int)size.X, (int)size.Y),
      .. mix.IsOn(ImageEffect.DepthOfField) ? ShapePanel.Describe(mix.Shape) : [], .. table.Describe()
    ]);
    CanvasExtractor.Extract(canvas, frame);
  }

  float GetAxis(Key negative, Key positive) {
    return (input.IsDown(positive) ? 1 : 0) - (input.IsDown(negative) ? 1 : 0);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
