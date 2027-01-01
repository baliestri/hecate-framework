// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Prototype.Watermill;
using Sylphie.Assets;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;

// The keys that turn each effect on and off, in this order.
(Key Key, string Effect)[] keys = [
  (Key.Digit1, "occlusion"), (Key.Digit2, "bloom"), (Key.Digit3, "fog"), (Key.Digit4, "air"), (Key.Digit5, "focus"),
  (Key.Digit6, "colors")
];
try {
  var options = Options.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - Watermill");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  var rig = new CameraRig(options);
  var stage = new Stage(renderer, options);
  var frame = new RenderFrame();
  if (options.Capture is { } path) {
    Prepare(options.Width / (float)options.Height, options.Time);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  Console.WriteLine(
    "Left, Right: move the camera. Wheel: zoom. 1 to 6: occlusion, bloom, fog, air, focus, colors. C: camera. " +
    "T: trees. M: dust. R: water. Escape: close.");
  var input = new InputState();
  var start = Stopwatch.GetTimestamp();
  var previous = start;
  while (true) {
    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    foreach (var (key, effect) in keys)
      if (input.WasPressed(key)) {
        options = options with {
          Effects = options.Effects.Contains(effect) ? options.Effects.Remove(effect) : options.Effects.Add(effect)
        };
      }

    if (input.WasPressed(Key.C)) { options = options with { HasPerspective = !options.HasPerspective }; }

    if (input.WasPressed(Key.T)) { options = options with { HasCanopy = !options.HasCanopy }; }

    if (input.WasPressed(Key.M)) { options = options with { HasMotes = !options.HasMotes }; }

    if (input.WasPressed(Key.R)) { options = options with { HasWater = !options.HasWater }; }

    var now = Stopwatch.GetTimestamp();
    rig.Move((input.IsDown(Key.Right) ? 1 : 0) - (input.IsDown(Key.Left) ? 1 : 0), input.Wheel,
      MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f));
    previous = now;
    Prepare(window.PixelSize.X / window.PixelSize.Y, (float)Stopwatch.GetElapsedTime(start).TotalSeconds);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void Prepare(float aspect, float time) {
    var camera = rig.Get(options.HasPerspective);
    frame.Clear();
    options.Apply(frame, camera, aspect);
    stage.Fill(frame, options, camera, time);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException or IOException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
