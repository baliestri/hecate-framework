// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using SDL;

namespace Sylphie.Graphics;

/// <summary>Holds the instances of the current frame, grouped by mesh.</summary>
internal sealed unsafe class InstanceBuffer(GpuDevice device) : IDisposable {
  private readonly StreamBuffer _buffer = new(device, Unsafe.SizeOf<MeshInstance>(),
    SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);

  private readonly List<InstanceRange> _ranges = [];

  internal SDL_GPUBuffer* Handle => _buffer.Handle;
  internal IReadOnlyList<InstanceRange> Ranges => _ranges;

  public void Dispose()
    => _buffer.Dispose();

  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame) {
    _ranges.Clear();
    var count = 0u;
    foreach (var mesh in frame.Meshes) {
      var length = (uint)frame.GetInstances(mesh).Length;
      _ranges.Add(new InstanceRange(mesh, count, length));
      count += length;
    }

    if (count == 0) { return; }

    var instances = new Span<MeshInstance>(_buffer.Map(count), (int)count);
    foreach (var range in _ranges) frame.GetInstances(range.Mesh).CopyTo(instances[(int)range.First..]);

    _buffer.Upload(command, count);
  }
}
