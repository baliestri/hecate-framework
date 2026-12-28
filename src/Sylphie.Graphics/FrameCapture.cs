// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>Texture that receives one frame and saves it as a PNG file.</summary>
internal sealed unsafe class FrameCapture : IDisposable {
  internal const SDL_GPUTextureFormat FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM;
  private readonly GpuDevice _device;
  private readonly uint _height;
  private readonly uint _width;
  private SDL_GPUTransferBuffer* _transfer;

  internal FrameCapture(GpuDevice device, uint width, uint height) {
    _device = device;
    _width = width;
    _height = height;
    try {
      Texture = device.CreateTexture(width, height, FORMAT, SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET);
      _transfer = device.CreateTransferBuffer(checked(width * height * 4),
        SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_DOWNLOAD);
    }
    catch {
      Dispose();
      throw;
    }
  }

  internal SDL_GPUTexture* Texture { get; private set; }

  public void Dispose() {
    if (Texture is not null) { SDL3.SDL_ReleaseGPUTexture(_device.Handle, Texture); }

    if (_transfer is not null) { SDL3.SDL_ReleaseGPUTransferBuffer(_device.Handle, _transfer); }

    Texture = null;
    _transfer = null;
  }

  /// <summary>Copies the texture back. Record it after everything that draws to <see cref="Texture" />.</summary>
  internal void Download(SDL_GPUCommandBuffer* command) {
    var pass = SDL3.SDL_BeginGPUCopyPass(command);
    var source = new SDL_GPUTextureRegion { texture = Texture, w = _width, h = _height, d = 1 };
    var destination = new SDL_GPUTextureTransferInfo {
      transfer_buffer = _transfer, pixels_per_row = _width, rows_per_layer = _height
    };
    SDL3.SDL_DownloadFromGPUTexture(pass, &source, &destination);
    SDL3.SDL_EndGPUCopyPass(pass);
  }

  /// <summary>Submits the command, waits for the GPU and writes the file.</summary>
  internal void SubmitAndSave(SDL_GPUCommandBuffer* command, string path) {
    var fence = SDL3.SDL_SubmitGPUCommandBufferAndAcquireFence(command);
    if (fence is null) { throw SdlException.FromLastError("SDL_SubmitGPUCommandBufferAndAcquireFence"); }

    try {
      if (!SDL3.SDL_WaitForGPUFences(_device.Handle, true, &fence, 1)) {
        throw SdlException.FromLastError("SDL_WaitForGPUFences");
      }
    }
    finally { SDL3.SDL_ReleaseGPUFence(_device.Handle, fence); }

    var mapped = SDL3.SDL_MapGPUTransferBuffer(_device.Handle, _transfer, false);
    if (mapped == 0) { throw SdlException.FromLastError("SDL_MapGPUTransferBuffer"); }

    SDL_Surface* surface = null;
    try {
      surface = SDL3.SDL_CreateSurfaceFrom((int)_width, (int)_height, SDL3.SDL_PIXELFORMAT_RGBA32, mapped,
        (int)_width * 4);
      if (surface is null) { throw SdlException.FromLastError("SDL_CreateSurfaceFrom"); }

      if (!SDL3.SDL_SavePNG(surface, path)) { throw SdlException.FromLastError($"SDL_SavePNG ({path})"); }
    }
    finally {
      SDL3.SDL_DestroySurface(surface);
      SDL3.SDL_UnmapGPUTransferBuffer(_device.Handle, _transfer);
    }
  }
}
