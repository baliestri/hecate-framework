// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.InteropServices;
using Hecate.Input;
using SDL;

namespace Hecate.Platform;

/// <summary>
///   Owns SDL video and one window. Everything SDL must be used and disposed on the thread that created it, so there is
///   no finalizer, and only one window can exist at a time.
/// </summary>
public sealed unsafe class SdlWindow : IDisposable {
  private static int _active;
  private readonly GamepadSet _gamepads = new();
  private readonly int _thread = Environment.CurrentManagedThreadId;
  private SDL_Window* _handle;
  private bool _hasAudio;
  private bool _hasDevice;
  private bool _hasPicture;
  private bool _isClaimed;
  private bool _isDisposed;
  private bool _isInitialized;

  /// <summary>Opens a window that the player can resize.</summary>
  /// <param name="width">Width of the area to draw on.</param>
  /// <param name="height">Height of the area to draw on.</param>
  /// <param name="title">Text of its bar.</param>
  /// <param name="isHidden">
  ///   Whether it only appears with <see cref="Show" />, when there is already something to see in it.
  /// </param>
  /// <exception cref="PlatformNotSupportedException">The system is not Windows x64.</exception>
  /// <exception cref="SdlException">SDL could not open the window.</exception>
  public SdlWindow(int width, int height, string title, bool isHidden = false) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    ArgumentException.ThrowIfNullOrWhiteSpace(title);
    if (!OperatingSystem.IsWindows() ||
        RuntimeInformation.ProcessArchitecture != Architecture.X64) {
      throw new PlatformNotSupportedException("The client requires Windows x64.");
    }

    if (Interlocked.CompareExchange(ref _active, 1, 0) != 0) {
      throw new InvalidOperationException("Only one window is supported.");
    }

    try {
      if (!SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO)) { throw SdlException.FromLastError("SDL_Init"); }

      _isInitialized = true;
      var flags = SDL_WindowFlags.SDL_WINDOW_RESIZABLE;
      if (isHidden) { flags |= SDL_WindowFlags.SDL_WINDOW_HIDDEN; }

      _handle = SDL3.SDL_CreateWindow(title, width, height, flags);
      if (_handle is null) { throw SdlException.FromLastError("SDL_CreateWindow"); }

      // Everything else works without controllers.
      if (!SDL3.SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_GAMEPAD)) {
        Console.Error.WriteLine($"Controllers are not available: {SDL3.SDL_GetError()}");
      }
    }
    catch {
      Dispose();
      throw;
    }
  }

  /// <summary>Whether the window is minimized.</summary>
  public bool IsMinimized => SDL3.SDL_GetWindowFlags(Handle).HasFlag(SDL_WindowFlags.SDL_WINDOW_MINIMIZED);

  /// <summary>Size in pixels, or (1, 1) while the window has no area.</summary>
  public Vector2 PixelSize {
    get
    {
      int width, height;
      if (!SDL3.SDL_GetWindowSizeInPixels(Handle, &width, &height)) {
        throw SdlException.FromLastError("SDL_GetWindowSizeInPixels");
      }

      return width > 0 && height > 0 ? new Vector2(width, height) : Vector2.One;
    }
  }

  internal SDL_Window* Handle {
    get
    {
      Verify();
      return _handle;
    }
  }

  /// <inheritdoc />
  public void Dispose() {
    VerifyThread();
    if (_isDisposed) { return; }

    if (_hasDevice) { throw new InvalidOperationException("Dispose the GPU device before its window."); }

    if (_hasAudio) { throw new InvalidOperationException("Dispose the audio output before its window."); }

    _gamepads.Dispose();
    if (_handle is not null) {
      SDL3.SDL_DestroyWindow(_handle);
      _handle = null;
    }

    if (_isInitialized) {
      SDL3.SDL_Quit();
      _isInitialized = false;
    }

    _isDisposed = true;
    Interlocked.Exchange(ref _active, 0);
  }

  /// <summary>Shows a window that was hidden. Otherwise, nothing happens.</summary>
  public void Show() {
    if (!SDL3.SDL_ShowWindow(Handle)) { throw SdlException.FromLastError("SDL_ShowWindow"); }
  }

  /// <summary>
  ///   Shows a picture at the top left of the window without a graphics card, such as while its device is created. The
  ///   picture stays until the first frame of a renderer.
  /// </summary>
  /// <param name="pixels">
  ///   Rows from top to bottom, with the red, the green, the blue, and the alpha of each pixel, which is ignored.
  /// </param>
  /// <param name="width">Width of the picture, in pixels.</param>
  /// <param name="height">Height of the picture, in pixels.</param>
  /// <exception cref="InvalidOperationException">A GPU device already draws on the window.</exception>
  public void ShowPicture(ReadOnlySpan<byte> pixels, int width, int height) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    ArgumentOutOfRangeException.ThrowIfNotEqual(pixels.Length, width * height * 4, nameof(pixels));
    Verify();
    if (_isClaimed) { throw new InvalidOperationException("A GPU device already draws on the window."); }

    var target = SDL3.SDL_GetWindowSurface(_handle);
    if (target is null) { throw SdlException.FromLastError("SDL_GetWindowSurface"); }

    _hasPicture = true;
    fixed (byte* first = pixels) {
      var source = SDL3.SDL_CreateSurfaceFrom(width, height, SDL_PixelFormat.SDL_PIXELFORMAT_XBGR8888, (nint)first,
        width * 4);
      if (source is null) { throw SdlException.FromLastError("SDL_CreateSurfaceFrom"); }

      try {
        if (!SDL3.SDL_BlitSurface(source, null, target, null)) { throw SdlException.FromLastError("SDL_BlitSurface"); }
      }
      finally { SDL3.SDL_DestroySurface(source); }
    }

    if (!SDL3.SDL_UpdateWindowSurface(_handle)) { throw SdlException.FromLastError("SDL_UpdateWindowSurface"); }
  }

  /// <summary>Starts or stops turning key presses into text, which also shows or hides on-screen keyboards.</summary>
  public void SetTextInput(bool isEnabled) {
    if (!(isEnabled ? SDL3.SDL_StartTextInput(Handle) : SDL3.SDL_StopTextInput(Handle))) {
      throw SdlException.FromLastError(isEnabled ? "SDL_StartTextInput" : "SDL_StopTextInput");
    }
  }

  /// <summary>Vibrates the controller in use, if there is one and it can. A new call replaces the previous one.</summary>
  /// <param name="strong">Strength of the motor that shakes slowly, from 0 to 1.</param>
  /// <param name="weak">Strength of the motor that shakes fast, from 0 to 1.</param>
  /// <param name="seconds">How long it takes.</param>
  public void Rumble(float strong, float weak, float seconds) {
    ArgumentOutOfRangeException.ThrowIfNegative(seconds);
    Verify();
    _gamepads.Rumble(ToForce(strong), ToForce(weak), (uint)(seconds * 1000));
  }

  /// <summary>Returns the name of a binding in the layout of the keyboard and in the brand of the controller.</summary>
  /// <remarks>Names are in English. A game replaces the ones that it wants to translate.</remarks>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "For a game that names a button by itself. The showcases follow the choice of the player.")]
  public string GetLabel(ButtonBinding binding) {
    Verify();
    return GetLabel(binding, _gamepads.Family);
  }

  /// <summary>Returns the name of a binding in the layout of the keyboard and in a brand of controllers.</summary>
  /// <remarks>Names are in English. A game replaces the ones that it wants to translate.</remarks>
  /// <param name="binding">Key or button, with its modifiers.</param>
  /// <param name="family">Brand, such as <see cref="PlayerInput.EffectiveGamepadFamily" />.</param>
  public string GetLabel(ButtonBinding binding, GamepadFamily family) {
    Verify();
    var button = binding.Key is { } key ? KeyMap.GetLabel(key)
      : binding.GamepadButton is { } gamepad ? GamepadLabels.Get(gamepad, family)
      : KeyNames.Get(binding.PointerButton!.Value);
    return string.Concat(Name(Modifiers.Control, "Ctrl+"), Name(Modifiers.Shift, "Shift+"),
      Name(Modifiers.Alt, "Alt+"), button);

    string Name(Modifiers modifier, string name) {
      return binding.Modifiers.HasFlag(modifier) ? name : "";
    }
  }

  /// <summary>Writes pending events to <paramref name="input" />. Returns false when the user closes the window.</summary>
  public bool PumpEvents(InputState input) {
    ArgumentNullException.ThrowIfNull(input);
    Verify();
    var isRunning = true;
    SDL_Event current;
    while (SDL3.SDL_PollEvent(&current))
      switch ((SDL_EventType)current.type) {
        case SDL_EventType.SDL_EVENT_QUIT:
          isRunning = false;
          break;
        case SDL_EventType.SDL_EVENT_KEY_DOWN or SDL_EventType.SDL_EVENT_KEY_UP:
          if (KeyMap.Keys.TryGetValue(current.key.scancode, out var key)) { input.SetKey(key, current.key.down); }

          break;
        case SDL_EventType.SDL_EVENT_KEYMAP_CHANGED:
          input.ChangeLayout();
          break;
        case SDL_EventType.SDL_EVENT_TEXT_INPUT:
          input.AddText(current.text.GetText() ?? "");
          break;
        case SDL_EventType.SDL_EVENT_MOUSE_MOTION:
          MovePointer(input, current.motion.x, current.motion.y);
          break;
        case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN or SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP:
          MovePointer(input, current.button.x, current.button.y);
          if (PointerButtonMap.Buttons.TryGetValue(current.button.Button, out var button)) {
            input.SetButton(button, current.button.down, current.button.clicks);
          }

          break;
        case SDL_EventType.SDL_EVENT_MOUSE_WHEEL:
          input.AddWheel(current.wheel.y);
          break;
        case SDL_EventType.SDL_EVENT_GAMEPAD_ADDED:
          _gamepads.Add(current.gdevice.which, input);
          break;
        case SDL_EventType.SDL_EVENT_GAMEPAD_REMOVED:
          _gamepads.Remove(current.gdevice.which, input);
          break;
        case SDL_EventType.SDL_EVENT_GAMEPAD_BUTTON_DOWN or SDL_EventType.SDL_EVENT_GAMEPAD_BUTTON_UP:
          _gamepads.SetButton(current.gbutton.which, current.gbutton.Button, current.gbutton.down, input);
          break;
        case SDL_EventType.SDL_EVENT_GAMEPAD_AXIS_MOTION:
          _gamepads.SetAxis(current.gaxis.which, current.gaxis.Axis, current.gaxis.value, input);
          break;
        case SDL_EventType.SDL_EVENT_WINDOW_FOCUS_LOST:
          input.ReleaseAll();
          break;
      }

    return isRunning;
  }

  private static ushort ToForce(float strength)
    => (ushort)(Math.Clamp(strength, 0, 1) * ushort.MaxValue);

  private void MovePointer(InputState input, float x, float y) {
    int width, height;
    if (!SDL3.SDL_GetWindowSize(Handle, &width, &height)) { throw SdlException.FromLastError("SDL_GetWindowSize"); }

    if (width > 0 &&
        height > 0) { input.MovePointer(new Vector2(x, y), new Vector2(width, height)); }
  }

  internal void Verify() {
    VerifyThread();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
  }

  internal void VerifyThread() {
    if (_thread != Environment.CurrentManagedThreadId) {
      throw new InvalidOperationException("SDL objects must be used and disposed on the thread that created them.");
    }
  }

  internal void AttachDevice() {
    Verify();
    if (_hasDevice) { throw new InvalidOperationException("The window already has a GPU device."); }

    _hasDevice = true;
  }

  /// <summary>Gives the window to its device, after which it takes no more pictures.</summary>
  internal void Claim() {
    Verify();
    // What is on the screen stays there, but SDL does not let both of them have the window.
    if (_hasPicture) { SDL3.SDL_DestroyWindowSurface(_handle); }

    (_hasPicture, _isClaimed) = (false, true);
  }

  internal void DetachDevice()
    => (_hasDevice, _isClaimed) = (false, false);

  internal void AttachAudio() {
    Verify();
    if (_hasAudio) { throw new InvalidOperationException("The window already has an audio output."); }

    _hasAudio = true;
  }

  internal void DetachAudio()
    => _hasAudio = false;
}
