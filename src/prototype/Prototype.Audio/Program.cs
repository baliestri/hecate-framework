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
using Prototype.Audio;
using Prototype.Loading;

try {
  var options = AudioOptions.Parse(args);
  if (options is { IsRecording: true, Capture: { } file }) {
    Recording.Save(file, Recording.Play(new SoundBoard()));
    return 0;
  }

  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Audio", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 4, options.Capture is null);
  var readSounds = loading.Begin(() => new SoundBoard());
  var readFonts = loading.Begin(ShowcaseTheme.CreateAtlas);
  using var device = loading.CreateDevice();
  using var renderer = loading.CreateRenderer(device);
  var board = loading.Wait(readSounds);
  var atlas = loading.Wait(readFonts);
  var canvas = new Canvas(atlas);
  var frame = new RenderFrame();
  var player = ShowcaseActions.CreatePlayer(input);
  var stage = new AudioStage(atlas, player, board);
  loading.Step();

  if (options.Capture is { } path) {
    // The second frame has the focus that the first one gave.
    for (var step = 0; step < 2; step++) PrepareFrame(new Vector2(options.Width, options.Height), 1);

    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  var height = window.PixelSize.Y;
  loading.Wait(loading.Begin(() => atlas.Update(height, 0)));
  if (!loading.Finish()) { return 0; }

  renderer.SetOverlayImage(atlas.Image);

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

    loading.Cover(frame, window.PixelSize);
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
