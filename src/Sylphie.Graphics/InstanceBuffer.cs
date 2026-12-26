// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using SDL;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>Holds the instances of the current frame, grouped by mesh.</summary>
internal sealed unsafe class InstanceBuffer(GpuDevice device) : IDisposable {
  private readonly List<InstanceRange> _ranges = [];
  private uint _capacity;
  private SDL_GPUTransferBuffer* _transfer;

  internal SDL_GPUBuffer* Handle { get; private set; }
  internal IReadOnlyList<InstanceRange> Ranges => _ranges;

  public void Dispose() {
    if (Handle is not null) { SDL3.SDL_ReleaseGPUBuffer(device.Handle, Handle); }

    if (_transfer is not null) { SDL3.SDL_ReleaseGPUTransferBuffer(device.Handle, _transfer); }

    Handle = null;
    _transfer = null;
    _capacity = 0;
  }

  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame) {
    _ranges.Clear();
    var count = 0u;
    foreach (var mesh in frame.Meshes) {
      var length = (uint)frame.GetInstances(mesh).Length;
      _ranges.Add(new InstanceRange(mesh, count, length));
      count += length;
    }

    if (count == 0) { return; }

    Reserve(count);
    // Cycling hands out unused memory when the GPU still reads the previous frame.
    var mapped = SDL3.SDL_MapGPUTransferBuffer(device.Handle, _transfer, true);
    if (mapped == 0) { throw SdlException.FromLastError("SDL_MapGPUTransferBuffer"); }

    var instances = new Span<MeshInstance>((void*)mapped, (int)count);
    foreach (var range in _ranges) frame.GetInstances(range.Mesh).CopyTo(instances[(int)range.First..]);

    SDL3.SDL_UnmapGPUTransferBuffer(device.Handle, _transfer);
    var pass = SDL3.SDL_BeginGPUCopyPass(command);
    var source = new SDL_GPUTransferBufferLocation { transfer_buffer = _transfer };
    var destination = new SDL_GPUBufferRegion { buffer = Handle, size = count * (uint)Unsafe.SizeOf<MeshInstance>() };
    SDL3.SDL_UploadToGPUBuffer(pass, &source, &destination, true);
    SDL3.SDL_EndGPUCopyPass(pass);
  }

  private void Reserve(uint count) {
    if (count <= _capacity) { return; }

    var capacity = Math.Max(64, _capacity);
    while (capacity < count) capacity *= 2;

    Dispose();
    var size = capacity * (uint)Unsafe.SizeOf<MeshInstance>();
    Handle = device.CreateBuffer(size, SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);
    _transfer = device.CreateTransferBuffer(size, SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD);
    _capacity = capacity;
  }
}
