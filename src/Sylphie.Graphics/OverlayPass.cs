// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;
using SDL;
using Sylphie.Assets;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>Draws the rectangles of a frame over the finished scene, all of them with the same image.</summary>
internal sealed unsafe class OverlayPass(GpuDevice device) : IDisposable {
  private readonly StreamBuffer _cuts = new(device, Unsafe.SizeOf<OverlayCut>(),
    SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_GRAPHICS_STORAGE_READ);

  private readonly StreamBuffer _quads = new(device, Unsafe.SizeOf<OverlayQuad>(),
    SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);

  private uint _count;
  private SDL_GPUTexture* _image;

  /// <summary>Whether the last frame needs the pipeline that reads the cuts.</summary>
  internal bool HasCuts { get; private set; }

  public void Dispose() {
    _quads.Dispose();
    _cuts.Dispose();
    ReleaseImage();
  }

  internal void SetImage(ImageData data) {
    var image = device.CreateImage((uint)data.Width, (uint)data.Height, data.Pixels, GpuPipelines.OVERLAY_FORMAT);
    ReleaseImage();
    _image = image;
  }

  /// <summary>Sends the rectangles to the GPU. Call before <see cref="Draw" />, outside a render pass.</summary>
  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame) {
    var quads = frame.Overlay;
    _count = _image is null ? 0 : (uint)quads.Length;
    HasCuts = false;
    if (_count == 0) { return; }

    quads.CopyTo(new Span<OverlayQuad>(_quads.Map(_count), quads.Length));
    _quads.Upload(command, _count);
    var cuts = frame.OverlayCuts;
    if (cuts.IsEmpty) { return; }

    HasCuts = true;
    cuts.CopyTo(new Span<OverlayCut>(_cuts.Map((uint)cuts.Length), cuts.Length));
    _cuts.Upload(command, (uint)cuts.Length);
  }

  internal void Draw(SDL_GPUCommandBuffer* command, SDL_GPUGraphicsPipeline* pipeline, SDL_GPUTexture* target,
    SDL_GPUSampler* sampler, uint width, uint height) {
    if (_count == 0) { return; }

    var size = new Vector4(width, height, 0, 0);
    SDL3.SDL_PushGPUVertexUniformData(command, 0, (nint)(&size), (uint)sizeof(Vector4));
    var color = new SDL_GPUColorTargetInfo {
      texture = target, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_LOAD, store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE
    };
    var pass = SDL3.SDL_BeginGPURenderPass(command, &color, 1, null);
    if (pass is null) { throw SdlException.FromLastError("SDL_BeginGPURenderPass"); }

    SDL3.SDL_BindGPUGraphicsPipeline(pass, pipeline);
    var quads = new SDL_GPUBufferBinding { buffer = _quads.Handle };
    SDL3.SDL_BindGPUVertexBuffers(pass, 0, &quads, 1);
    var image = new SDL_GPUTextureSamplerBinding { texture = _image, sampler = sampler };
    SDL3.SDL_BindGPUFragmentSamplers(pass, 0, &image, 1);
    if (HasCuts) {
      var cuts = _cuts.Handle;
      SDL3.SDL_BindGPUFragmentStorageBuffers(pass, 0, &cuts, 1);
    }

    SDL3.SDL_DrawGPUPrimitives(pass, 6, _count, 0, 0);
    device.Statistics.PipelineChanges++;
    device.Statistics.OverlayDraws++;
    SDL3.SDL_EndGPURenderPass(pass);
  }

  private void ReleaseImage() {
    if (_image is not null) { SDL3.SDL_ReleaseGPUTexture(device.Handle, _image); }

    _image = null;
  }
}
