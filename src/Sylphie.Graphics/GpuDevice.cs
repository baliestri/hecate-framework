// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using SDL;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>Direct3D 12 device bound to one window. Dispose the renderer first, then the device, then the window.</summary>
public sealed unsafe partial class GpuDevice : IDisposable {
#if DEBUG
  private const bool DEBUG_MODE = true;
#else
  private const bool DEBUG_MODE = false;
#endif

  private readonly SdlWindow _window;
  private SDL_GPUDevice* _handle;
  private bool _hasRenderer;
  private bool _hasWindow;
  private bool _isDisposed;

  /// <summary>Creates the device of a window, with VSync on.</summary>
  /// <exception cref="SdlException">The computer has no suitable graphics card.</exception>
  public GpuDevice(SdlWindow window) {
    ArgumentNullException.ThrowIfNull(window);
    _window = window;
    _window.AttachDevice();
    try {
      _handle = SDL3.SDL_CreateGPUDevice(SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_DXIL, DEBUG_MODE, "direct3d12");
      if (_handle is null) { throw SdlException.FromLastError("SDL_CreateGPUDevice"); }

      if (!SDL3.SDL_ClaimWindowForGPUDevice(_handle, _window.Handle)) {
        throw SdlException.FromLastError("SDL_ClaimWindowForGPUDevice");
      }

      _hasWindow = true;
      SetVerticalSync(true);
    }
    catch {
      Dispose();
      throw;
    }
  }

  /// <summary>What was done for the current frame, which the parts of the renderer count as they draw.</summary>
  internal RenderStatistics Statistics;

  internal SDL_GPUDevice* Handle {
    get
    {
      Verify();
      return _handle;
    }
  }

  internal SDL_Window* Window => _window.Handle;
  internal Vector2 WindowSize => _window.PixelSize;
  internal bool IsMinimized => _window.IsMinimized;

  /// <inheritdoc />
  public void Dispose() {
    _window.VerifyThread();
    if (_isDisposed) { return; }

    if (_hasRenderer) { throw new InvalidOperationException("Dispose the renderer before its GPU device."); }

    if (_hasWindow) {
      SDL3.SDL_ReleaseWindowFromGPUDevice(_handle, _window.Handle);
      _hasWindow = false;
    }

    if (_handle is not null) {
      SDL3.SDL_DestroyGPUDevice(_handle);
      _handle = null;
    }

    _window.DetachDevice();
    _isDisposed = true;
  }

  /// <summary>Chooses between waiting for the screen and drawing as fast as possible.</summary>
  public void SetVerticalSync(bool isEnabled) {
    const SDL_GPUSwapchainComposition COMPOSITION = SDL_GPUSwapchainComposition.SDL_GPU_SWAPCHAINCOMPOSITION_SDR;
    var mode = isEnabled
      ? SDL_GPUPresentMode.SDL_GPU_PRESENTMODE_VSYNC
      : SDL_GPUPresentMode.SDL_GPU_PRESENTMODE_IMMEDIATE;
    if (!SDL3.SDL_SetGPUSwapchainParameters(Handle, _window.Handle, COMPOSITION, mode)) {
      throw SdlException.FromLastError("SDL_SetGPUSwapchainParameters");
    }
  }

  internal void Verify() {
    _window.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
  }

  internal void AttachRenderer() {
    Verify();
    if (_hasRenderer) { throw new InvalidOperationException("The device already has a renderer."); }

    _hasRenderer = true;
  }

  internal void DetachRenderer()
    => _hasRenderer = false;
}
