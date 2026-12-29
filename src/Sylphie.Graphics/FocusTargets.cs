// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>
///   Textures for the depth of field. They only exist after a frame needs them, and stay while the image has the same
///   size, so that turning the effect on again takes no time.
/// </summary>
internal sealed unsafe class FocusTargets(GpuDevice device) : IDisposable {
  private const SDL_GPUTextureUsageFlags COLOR = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET;
  private const SDL_GPUTextureUsageFlags SAMPLED = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER;
  private uint _height;
  private uint _width;

  /// <summary>How much each sample of the scene is blurred, resolved to <see cref="Blur" />.</summary>
  internal SDL_GPUTexture* SampledBlur { get; private set; }

  internal SDL_GPUTexture* Blur { get; private set; }

  /// <summary>Half-size layer of what is closer than the focus.</summary>
  internal SDL_GPUTexture* Closer { get; private set; }

  internal SDL_GPUTexture* CloserBlur { get; private set; }

  /// <summary>Half-size layer of what is farther than the focus.</summary>
  internal SDL_GPUTexture* Farther { get; private set; }

  internal SDL_GPUTexture* FartherBlur { get; private set; }

  /// <summary>Greatest radius of what is closer in each part of the image.</summary>
  internal SDL_GPUTexture* Parts { get; private set; }

  /// <summary>The same as <see cref="Parts" />, with the parts around each one.</summary>
  internal SDL_GPUTexture* Reach { get; private set; }

  /// <summary>The scene after the effect, which takes the place of the one before it.</summary>
  internal SDL_GPUTexture* Focused { get; private set; }

  public void Dispose() {
    Release(SampledBlur);
    Release(Blur);
    Release(Closer);
    Release(CloserBlur);
    Release(Farther);
    Release(FartherBlur);
    Release(Parts);
    Release(Reach);
    Release(Focused);
    SampledBlur = Blur = Closer = CloserBlur = Farther = FartherBlur = Parts = Reach = Focused = null;
    _width = _height = 0;
  }

  /// <summary>Prepares the textures for an image, or releases the ones of another size when they are not needed.</summary>
  internal void Resize(uint width, uint height, bool isNeeded) {
    if (_width == width &&
        _height == height) { return; }

    Dispose();
    if (!isNeeded) { return; }

    var sizes = FocusSizes.Create(width, height);
    const SDL_GPUTextureFormat PARTS = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8_UNORM;
    SampledBlur = device.CreateTexture(width, height, GpuPipelines.BLUR_FORMAT, COLOR, GpuPipelines.SAMPLES);
    Blur = device.CreateTexture(width, height, GpuPipelines.BLUR_FORMAT, COLOR | SAMPLED);
    Closer = device.CreateTexture(sizes.Width, sizes.Height, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    CloserBlur = device.CreateTexture(sizes.Width, sizes.Height, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    Farther = device.CreateTexture(sizes.Width, sizes.Height, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    FartherBlur = device.CreateTexture(sizes.Width, sizes.Height, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    Parts = device.CreateTexture(sizes.Columns, sizes.Rows, PARTS, COLOR | SAMPLED);
    Reach = device.CreateTexture(sizes.Columns, sizes.Rows, PARTS, COLOR | SAMPLED);
    Focused = device.CreateTexture(width, height, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    // Only now, so that an error on the way is tried again.
    (_width, _height) = (width, height);
  }

  private void Release(SDL_GPUTexture* texture) {
    // SDL keeps the memory until the GPU finishes the commands that use it.
    if (texture is not null) { SDL3.SDL_ReleaseGPUTexture(device.Handle, texture); }
  }
}
