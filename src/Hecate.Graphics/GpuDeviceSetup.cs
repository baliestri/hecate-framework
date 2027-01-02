// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Platform;
using SDL;

namespace Hecate.Graphics;

/// <summary>Creates a device in another thread, while the window goes on.</summary>
/// <remarks>
///   Everything here belongs to the thread of the window. Wait for <see cref="IsReady" />, and then call
///   <see cref="Complete" />. Disposing before it waits for the other thread and releases the device.
/// </remarks>
public sealed unsafe class GpuDeviceSetup : IDisposable {
  private readonly Task<nint> _creation = Task.Run(GpuDevice.CreateHandle);
  private readonly SdlWindow _window;
  private bool _isClosed;

  internal GpuDeviceSetup(SdlWindow window)
    => _window = window;

  /// <summary>Whether <see cref="Complete" /> does not have to wait, also when it will fail.</summary>
  public bool IsReady => _creation.IsCompleted;

  /// <summary>Releases the device, unless <see cref="Complete" /> was already called.</summary>
  public void Dispose() {
    _window.VerifyThread();
    if (_isClosed) { return; }

    _isClosed = true;
    ((IAsyncResult)_creation).AsyncWaitHandle.WaitOne();
    if (_creation.IsCompletedSuccessfully) { SDL3.SDL_DestroyGPUDevice((SDL_GPUDevice*)_creation.Result); }

    _window.DetachDevice();
  }

  /// <summary>Returns the device, with VSync on, which the game disposes from then on. Waits for it if it is not ready.</summary>
  /// <exception cref="SdlException">The computer has no suitable graphics card.</exception>
  public GpuDevice Complete() {
    _window.Verify();
    ObjectDisposedException.ThrowIf(_isClosed, this);
    _isClosed = true; // From here on, the device releases what there is, even when it fails.
    return new GpuDevice(_window, _creation.GetAwaiter().GetResult);
  }
}
