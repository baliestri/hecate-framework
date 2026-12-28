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
  private readonly StreamBuffer _quads = new(device, Unsafe.SizeOf<OverlayQuad>(),
    SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);

  private uint _count;
  private SDL_GPUTexture* _image;

  public void Dispose() {
    _quads.Dispose();
    ReleaseImage();
  }

  internal void SetImage(ImageData data) {
    var (width, height, pixels) = ((uint)data.Width, (uint)data.Height, data.Pixels);
    var image = device.CreateTexture(width, height, GpuPipelines.OVERLAY_FORMAT,
      SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER);
    SDL_GPUTransferBuffer* transfer = null;
    try {
      transfer = device.CreateTransferBuffer((uint)pixels.Length,
        SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD);
      var mapped = SDL3.SDL_MapGPUTransferBuffer(device.Handle, transfer, false);
      if (mapped == 0) { throw SdlException.FromLastError("SDL_MapGPUTransferBuffer"); }

      pixels.CopyTo(new Span<byte>((void*)mapped, pixels.Length));
      SDL3.SDL_UnmapGPUTransferBuffer(device.Handle, transfer);
      var command = device.AcquireCommand();
      var pass = SDL3.SDL_BeginGPUCopyPass(command);
      var source = new SDL_GPUTextureTransferInfo { transfer_buffer = transfer };
      var destination = new SDL_GPUTextureRegion { texture = image, w = width, h = height, d = 1 };
      SDL3.SDL_UploadToGPUTexture(pass, &source, &destination, false);
      SDL3.SDL_EndGPUCopyPass(pass);
      GpuDevice.Submit(command);
    }
    catch {
      SDL3.SDL_ReleaseGPUTexture(device.Handle, image);
      throw;
    }
    finally {
      if (transfer is not null) { SDL3.SDL_ReleaseGPUTransferBuffer(device.Handle, transfer); }
    }

    ReleaseImage();
    _image = image;
  }

  /// <summary>Sends the rectangles to the GPU. Call before <see cref="Draw" />, outside a render pass.</summary>
  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame) {
    var quads = frame.Overlay;
    _count = _image is null ? 0 : (uint)quads.Length;
    if (_count == 0) { return; }

    quads.CopyTo(new Span<OverlayQuad>(_quads.Map(_count), quads.Length));
    _quads.Upload(command, _count);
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
    SDL3.SDL_DrawGPUPrimitives(pass, 6, _count, 0, 0);
    SDL3.SDL_EndGPURenderPass(pass);
  }

  private void ReleaseImage() {
    if (_image is not null) { SDL3.SDL_ReleaseGPUTexture(device.Handle, _image); }

    _image = null;
  }
}
