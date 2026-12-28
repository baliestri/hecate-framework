// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using SDL;
using Sylphie.Assets;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>Keeps the buffers of every mesh sent to the GPU.</summary>
internal sealed unsafe class MeshStore(GpuDevice device) : IDisposable {
  private readonly List<GpuMesh> _meshes = [];

  internal GpuMesh this[MeshId mesh] => _meshes[mesh.Index];

  public void Dispose() {
    foreach (var mesh in _meshes) {
      SDL3.SDL_ReleaseGPUBuffer(device.Handle, mesh.Vertices);
      SDL3.SDL_ReleaseGPUBuffer(device.Handle, mesh.Indices);
    }

    _meshes.Clear();
  }

  /// <summary>Returns a box around every instance of a frame.</summary>
  internal Bounds GetBounds(RenderFrame frame) {
    var result = Bounds.Empty;
    foreach (var mesh in frame.Meshes) {
      var bounds = _meshes[mesh.Index].Bounds;
      foreach (ref readonly var instance in frame.GetInstances(mesh))
        result = result.Union(bounds.Transform(instance.World));
    }

    return result;
  }

  internal MeshId Add(MeshData mesh) {
    if (mesh.Vertices.Length == 0 ||
        mesh.Indices.Length == 0) {
      throw new ArgumentException($"Mesh '{mesh.Name}' is empty.", nameof(mesh));
    }

    SDL_GPUBuffer* vertices = null;
    SDL_GPUBuffer* indices = null;
    try {
      vertices = CreateFilled(MemoryMarshal.AsBytes(mesh.Vertices.AsSpan()),
        SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);
      indices = CreateFilled(MemoryMarshal.AsBytes(mesh.Indices.AsSpan()),
        SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_INDEX);
      _meshes.Add(new GpuMesh(vertices, indices, (uint)mesh.Indices.Length, Bounds.Of(mesh.Vertices)));
      return new MeshId(_meshes.Count - 1);
    }
    catch {
      Release(vertices);
      Release(indices);
      throw;
    }
  }

  private SDL_GPUBuffer* CreateFilled(ReadOnlySpan<byte> data, SDL_GPUBufferUsageFlags usage) {
    var size = (uint)data.Length;
    var buffer = device.CreateBuffer(size, usage);
    SDL_GPUTransferBuffer* transfer = null;
    try {
      transfer = device.CreateTransferBuffer(size, SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD);
      var mapped = SDL3.SDL_MapGPUTransferBuffer(device.Handle, transfer, false);
      if (mapped == 0) { throw SdlException.FromLastError("SDL_MapGPUTransferBuffer"); }

      data.CopyTo(new Span<byte>((void*)mapped, data.Length));
      SDL3.SDL_UnmapGPUTransferBuffer(device.Handle, transfer);
      var command = device.AcquireCommand();
      var pass = SDL3.SDL_BeginGPUCopyPass(command);
      var source = new SDL_GPUTransferBufferLocation { transfer_buffer = transfer };
      var destination = new SDL_GPUBufferRegion { buffer = buffer, size = size };
      SDL3.SDL_UploadToGPUBuffer(pass, &source, &destination, false);
      SDL3.SDL_EndGPUCopyPass(pass);
      GpuDevice.Submit(command);
      return buffer;
    }
    catch {
      Release(buffer);
      throw;
    }
    finally {
      if (transfer is not null) { SDL3.SDL_ReleaseGPUTransferBuffer(device.Handle, transfer); }
    }
  }

  private void Release(SDL_GPUBuffer* buffer) {
    if (buffer is not null) { SDL3.SDL_ReleaseGPUBuffer(device.Handle, buffer); }
  }
}
