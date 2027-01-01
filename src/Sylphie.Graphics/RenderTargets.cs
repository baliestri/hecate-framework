// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>Textures that follow the size of the scene.</summary>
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

  /// <summary>Depth with one sample per pixel, read by the occlusion pass.</summary>
  internal SDL_GPUTexture* SampledDepth { get; private set; }

  internal SDL_GPUTexture* Occlusion { get; private set; }
  internal SDL_GPUTexture* OcclusionScratch { get; private set; }

  /// <summary>
  ///   Half-size bright areas, blurred through <see cref="BloomScratch" />. Before them, the depth of field blurs its
  ///   layers through both.
  /// </summary>
  internal SDL_GPUTexture* Bloom { get; private set; }

  internal SDL_GPUTexture* BloomScratch { get; private set; }
  internal uint BloomWidth => Halve(_width);
  internal uint BloomHeight => Halve(_height);

  /// <summary>
  ///   The finished scene, before it is stretched to the window. It only exists after a frame whose scene has another size
  ///   than the window.
  /// </summary>
  internal SDL_GPUTexture* Finished { get; private set; }

  /// <summary>
  ///   Depth of what is solid, without what is transparent. It only exists after a frame whose <see cref="SampledDepth" />
  ///   has both.
  /// </summary>
  internal SDL_GPUTexture* SolidDepth { get; private set; }

  public void Dispose() {
    Release(Color);
    Release(Depth);
    Release(Resolved);
    Release(SampledDepth);
    Release(Occlusion);
    Release(OcclusionScratch);
    Release(Bloom);
    Release(BloomScratch);
    ReleaseFinished();
    ReleaseSolidDepth();
    Color = Depth = Resolved = SampledDepth = Occlusion = OcclusionScratch = Bloom = BloomScratch = null;
    _width = _height = 0;
  }

  /// <summary>Returns the side of a texture with half of the size, which is the same for all the effects.</summary>
  internal static uint Halve(uint side)
    => Math.Max(1, side / 2);

  /// <summary>Prepares the textures for a scene, and does nothing when it has the size of the last one.</summary>
  internal void Resize(uint width, uint height, bool isStretched, bool hasSolidDepth) {
    if (_width != width ||
        _height != height) { Create(width, height); }

    if (isStretched && Finished is null) {
      Finished = device.CreateTexture(width, height, FrameCapture.FORMAT, COLOR | SAMPLED);
    }

    if (hasSolidDepth && SolidDepth is null) {
      SolidDepth = device.CreateTexture(width, height, GpuPipelines.DEPTH_FORMAT, DEPTH | SAMPLED);
    }
  }

  /// <summary>Releases <see cref="Finished" />, which the next frame that needs it creates again.</summary>
  internal void ReleaseFinished() {
    Release(Finished);
    Finished = null;
  }

  /// <summary>Releases <see cref="SolidDepth" />, which the next frame that needs it creates again.</summary>
  internal void ReleaseSolidDepth() {
    Release(SolidDepth);
    SolidDepth = null;
  }

  private void Create(uint width, uint height) {
    Dispose();
    var (halfWidth, halfHeight) = (Halve(width), Halve(height));
    Color = device.CreateTexture(width, height, GpuPipelines.COLOR_FORMAT, COLOR, GpuPipelines.SAMPLES);
    Depth = device.CreateTexture(width, height, GpuPipelines.DEPTH_FORMAT, DEPTH, GpuPipelines.SAMPLES);
    Resolved = device.CreateTexture(width, height, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    SampledDepth = device.CreateTexture(width, height, GpuPipelines.DEPTH_FORMAT, DEPTH | SAMPLED);
    Occlusion = device.CreateTexture(width, height, GpuPipelines.OCCLUSION_FORMAT, COLOR | SAMPLED);
    OcclusionScratch = device.CreateTexture(width, height, GpuPipelines.OCCLUSION_FORMAT, COLOR | SAMPLED);
    Bloom = device.CreateTexture(halfWidth, halfHeight, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    BloomScratch = device.CreateTexture(halfWidth, halfHeight, GpuPipelines.COLOR_FORMAT, COLOR | SAMPLED);
    // Only now, so that an error on the way is tried again.
    (_width, _height) = (width, height);
  }

  private void Release(SDL_GPUTexture* texture) {
    // SDL keeps the memory until the GPU finishes the commands that use it.
    if (texture is not null) { SDL3.SDL_ReleaseGPUTexture(device.Handle, texture); }
  }
}
