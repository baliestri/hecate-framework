// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>
///   Textures to blur what is transparent apart from what is opaque. They only exist after a frame with depth of field has
///   something transparent, or the game prepares them, and stay while the image has the same size. The rest is in
///   <see cref="FocusTargets" />.
/// </summary>
internal sealed unsafe class LayerTargets(GpuDevice device) : IDisposable {
  private const SDL_GPUTextureUsageFlags COLOR = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET;
  private const SDL_GPUTextureUsageFlags SAMPLED = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER;
  private uint _height;
  private uint _width;

  /// <summary>
  ///   The scene with everything. The alpha is how much of what is opaque is still seen, so the color of what is transparent
  ///   is the difference to the scene without it.
  /// </summary>
  internal SDL_GPUTexture* Joined { get; private set; }

  /// <summary>How much what is transparent is blurred for each sample, resolved to <see cref="Blur" />.</summary>
  internal SDL_GPUTexture* SampledBlur { get; private set; }

  internal SDL_GPUTexture* Blur { get; private set; }

  /// <summary>Half-size layer of what is transparent and closer than the focus.</summary>
  internal SDL_GPUTexture* Closer { get; private set; }

  /// <summary>Half-size layer of what is transparent and farther than the focus.</summary>
  internal SDL_GPUTexture* Farther { get; private set; }

  public void Dispose() {
    Release(Joined);
    Release(SampledBlur);
    Release(Blur);
    Release(Closer);
    Release(Farther);
    Joined = SampledBlur = Blur = Closer = Farther = null;
    _width = _height = 0;
  }

  /// <summary>Prepares the textures for an image, or releases the ones of another size when they are not needed.</summary>
  internal void Resize(uint width, uint height, bool isNeeded) {
    if (_width == width &&
        _height == height) { return; }

    Dispose();
    if (!isNeeded) { return; }

    var (halfWidth, halfHeight) = (RenderTargets.Halve(width), RenderTargets.Halve(height));
    Joined = device.CreateTexture(width, height, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    SampledBlur = device.CreateTexture(width, height, GpuPipelines.LAYER_FORMAT, COLOR, GpuPipelines.SAMPLES);
    Blur = device.CreateTexture(width, height, GpuPipelines.LAYER_FORMAT, COLOR | SAMPLED);
    Closer = device.CreateTexture(halfWidth, halfHeight, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    Farther = device.CreateTexture(halfWidth, halfHeight, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    // Only now, so that an error on the way is tried again.
    (_width, _height) = (width, height);
  }

  private void Release(SDL_GPUTexture* texture) {
    // SDL keeps the memory until the GPU finishes the commands that use it.
    if (texture is not null) { SDL3.SDL_ReleaseGPUTexture(device.Handle, texture); }
  }
}
