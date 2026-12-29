// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>Buffer that is filled again every frame and grows as needed.</summary>
internal sealed unsafe class StreamBuffer(GpuDevice device, int stride, SDL_GPUBufferUsageFlags usage) : IDisposable {
  private uint _capacity;
  private SDL_GPUTransferBuffer* _transfer;

  internal SDL_GPUBuffer* Handle { get; private set; }

  public void Dispose() {
    if (Handle is not null) { SDL3.SDL_ReleaseGPUBuffer(device.Handle, Handle); }

    if (_transfer is not null) { SDL3.SDL_ReleaseGPUTransferBuffer(device.Handle, _transfer); }

    Handle = null;
    _transfer = null;
    _capacity = 0;
  }

  /// <summary>Returns memory for the given number of elements, which <see cref="Upload" /> sends to the GPU.</summary>
  internal void* Map(uint count) {
    Reserve(count);
    // Cycling hands out unused memory when the GPU still reads the previous frame.
    var mapped = SDL3.SDL_MapGPUTransferBuffer(device.Handle, _transfer, true);
    return mapped != 0 ? (void*)mapped : throw SdlException.FromLastError("SDL_MapGPUTransferBuffer");
  }

  internal void Upload(SDL_GPUCommandBuffer* command, uint count) {
    SDL3.SDL_UnmapGPUTransferBuffer(device.Handle, _transfer);
    var pass = SDL3.SDL_BeginGPUCopyPass(command);
    var source = new SDL_GPUTransferBufferLocation { transfer_buffer = _transfer };
    var destination = new SDL_GPUBufferRegion { buffer = Handle, size = count * (uint)stride };
    SDL3.SDL_UploadToGPUBuffer(pass, &source, &destination, true);
    SDL3.SDL_EndGPUCopyPass(pass);
    device.Statistics.BytesSent += count * stride;
  }

  private void Reserve(uint count) {
    if (count <= _capacity) { return; }

    var capacity = Math.Max(64, _capacity);
    while (capacity < count) capacity *= 2;

    Dispose();
    var size = capacity * (uint)stride;
    Handle = device.CreateBuffer(size, usage);
    _transfer = device.CreateTransferBuffer(size, SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD);
    _capacity = capacity;
  }
}
