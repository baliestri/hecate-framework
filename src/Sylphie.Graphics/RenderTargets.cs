// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>Textures that follow the size of the image being drawn.</summary>
internal sealed unsafe class RenderTargets(GpuDevice device) : IDisposable {
  private const SDL_GPUTextureUsageFlags COLOR = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET;
  private const SDL_GPUTextureUsageFlags DEPTH = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_DEPTH_STENCIL_TARGET;
  private const SDL_GPUTextureUsageFlags SAMPLED = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER;
  private uint _height;
  private uint _width;

  /// <summary>Multisampled scene color, resolved to <see cref="Resolved" />.</summary>
  internal SDL_GPUTexture* Color { get; private set; }

  internal SDL_GPUTexture* Depth { get; private set; }
  internal SDL_GPUTexture* Resolved { get; private set; }

  public void Dispose() {
    Release(Color);
    Release(Depth);
    Release(Resolved);
    Color = Depth = Resolved = null;
    _width = _height = 0;
  }

  internal void Resize(uint width, uint height) {
    if (_width == width &&
        _height == height) { return; }

    Dispose();
    Color = device.CreateTexture(width, height, GpuPipelines.COLOR_FORMAT, COLOR, GpuPipelines.SAMPLES);
    Depth = device.CreateTexture(width, height, GpuPipelines.DEPTH_FORMAT, DEPTH, GpuPipelines.SAMPLES);
    Resolved = device.CreateTexture(width, height, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    _width = width;
    _height = height;
  }

  private void Release(SDL_GPUTexture* texture) {
    // SDL keeps the memory until the GPU finishes the commands that use it.
    if (texture is not null) { SDL3.SDL_ReleaseGPUTexture(device.Handle, texture); }
  }
}
