// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SDL;

namespace Sylphie.Platform;

/// <summary>
///   Sends sound to the device that the player chose in the system. Dispose it before its window. Without a sound card,
///   everything works in silence.
/// </summary>
public sealed unsafe class AudioOutput : IDisposable {
  /// <summary>Samples per second in each channel.</summary>
  public const int SAMPLE_RATE = 48000;

  private const int CHANNELS = 2;
  private const string SILENT_DRIVER = "dummy";
  private readonly float[] _block = new float[SAMPLE_RATE / 100 * CHANNELS];
  private readonly AudioFeed _feed;
  private readonly SdlWindow _window;
  private bool _isDisposed;
  private GCHandle _self;
  private SDL_AudioStream* _stream;

  /// <summary>Starts asking for samples, until the output is disposed.</summary>
  /// <param name="window">Window of the game, which accepts one output.</param>
  /// <param name="read">
  ///   Replaces the content of a block with the next samples of the left and of the right, which take turns. It runs in
  ///   another thread and must return quickly.
  /// </param>
  /// <exception cref="SdlException">SDL could not start, not even in silence.</exception>
  public AudioOutput(SdlWindow window, Action<Span<float>> read) {
    ArgumentNullException.ThrowIfNull(window);
    ArgumentNullException.ThrowIfNull(read);
    (_window, _feed) = (window, new AudioFeed(read));
    _window.AttachAudio();
    _self = GCHandle.Alloc(this);
    try {
      if (TryOpen()) { return; }

      Console.Error.WriteLine($"Sound is not available: {SDL3.SDL_GetError()}");
      Close();
      // This driver asks for samples at the right pace and throws them away, so sounds still end on time.
      _ = SDL3.SDL_SetHintWithPriority(SDL3.SDL_HINT_AUDIO_DRIVER, SILENT_DRIVER, SDL_HintPriority.SDL_HINT_OVERRIDE);
      var isOpen = TryOpen();
      _ = SDL3.SDL_ResetHint(SDL3.SDL_HINT_AUDIO_DRIVER);
      if (!isOpen) { throw SdlException.FromLastError("SDL_OpenAudioDeviceStream"); }
    }
    catch {
      Dispose();
      throw;
    }
  }

  /// <summary>
  ///   Error of the function that gives the samples, or null while it works. After an error, there is only silence.
  /// </summary>
  public Exception? Failure => _feed.Failure;

  /// <inheritdoc />
  public void Dispose() {
    _window.VerifyThread();
    if (_isDisposed) { return; }

    Close();
    _self.Free();
    _window.DetachAudio();
    _isDisposed = true;
  }

  private void Close() {
    if (_stream is not null) {
      // The stream is locked while it asks for samples, so nothing is still running after this.
      _ = SDL3.SDL_SetAudioStreamGetCallback(_stream, null, 0);
      SDL3.SDL_DestroyAudioStream(_stream);
      _stream = null;
    }

    SDL3.SDL_QuitSubSystem(SDL_InitFlags.SDL_INIT_AUDIO);
  }

  private bool TryOpen() {
    if (!SDL3.SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_AUDIO)) { return false; }

    var format = new SDL_AudioSpec { format = SDL3.SDL_AUDIO_F32, channels = CHANNELS, freq = SAMPLE_RATE };
    _stream = SDL3.SDL_OpenAudioDeviceStream(SDL3.SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK, &format, &Fill,
      GCHandle.ToIntPtr(_self));
    return _stream is not null && SDL3.SDL_ResumeAudioStreamDevice(_stream);
  }

  [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
  private static void Fill(nint self, SDL_AudioStream* stream, int needed, int total)
    => ((AudioOutput)GCHandle.FromIntPtr(self).Target!).Fill(stream, needed);

  private void Fill(SDL_AudioStream* stream, int needed) {
    while (needed > 0) {
      if (!_feed.Fill(_block)) { return; }

      var size = _block.Length * sizeof(float);
      fixed (float* samples = _block) { _ = SDL3.SDL_PutAudioStreamData(stream, (nint)samples, size); }

      needed -= size;
    }
  }
}
