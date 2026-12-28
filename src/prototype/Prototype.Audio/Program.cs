// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Prototype.Audio;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.Platform;
using Sylphie.UI;

try {
  var options = AudioOptions.Parse(args);
  var board = new SoundBoard();
  if (options is { IsRecording: true, Capture: { } file }) {
    Recording.Save(file, Recording.Play(board));
    return 0;
  }

  using var window = new SdlWindow(options.Width, options.Height, "Sylphie - Audio");
  using var device = new GpuDevice(window);
  using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));
  var atlas = ShowcaseTheme.CreateAtlas();
  var canvas = new Canvas(atlas);
  var frame = new RenderFrame();
  var player = ShowcaseActions.CreatePlayer(new InputState());
  var stage = new AudioStage(atlas, player, board);

  if (options.Capture is { } path) {
    // The second frame has the focus that the first one gave.
    for (var step = 0; step < 2; step++) PrepareFrame(new Vector2(options.Width, options.Height), 1);

    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  using var output = new AudioOutput(window, board.Mixer.Read);
  var previous = Stopwatch.GetTimestamp();
  while (true) {
    player.State.BeginFrame();
    if (!window.PumpEvents(player.State)) { return 0; }

    if (output.Failure is { } failure) { throw new InvalidOperationException("The mixer stopped.", failure); }

    var now = Stopwatch.GetTimestamp();
    var seconds = MathF.Min((float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds, 0.1f);
    previous = now;
    PrepareFrame(window.PixelSize, seconds);
    if (stage.IsQuitting) { return 0; }

    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void PrepareFrame(Vector2 size, float seconds) {
    if (atlas.Update(size.Y, seconds)) { renderer.SetOverlayImage(atlas.Image); }

    player.Update(seconds);
    stage.Update(size, seconds);
    frame.Clear();
    canvas.Begin(size);
    stage.Draw(canvas);
    CanvasExtractor.Extract(canvas, frame);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
