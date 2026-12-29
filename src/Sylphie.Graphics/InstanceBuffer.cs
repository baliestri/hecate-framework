// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using SDL;

namespace Sylphie.Graphics;

/// <summary>Holds the instances of the current frame, in the order in which they are drawn.</summary>
internal sealed unsafe class InstanceBuffer(GpuDevice device, Func<MeshId, Bounds> getBounds) : IDisposable {
  private readonly StreamBuffer _buffer = new(device, Unsafe.SizeOf<MeshInstance>(),
    SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);

  internal SDL_GPUBuffer* Handle => _buffer.Handle;

  /// <summary>Where the instances of the last frame are.</summary>
  internal DrawList List { get; } = new(getBounds);

  public void Dispose()
    => _buffer.Dispose();

  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame) {
    var start = Stopwatch.GetTimestamp();
    List.Build(frame);
    device.Statistics.Ordering = Stopwatch.GetElapsedTime(start);
    if (List.Count == 0) { return; }

    var count = (uint)List.Count;
    List.CopyTo(frame, new Span<MeshInstance>(_buffer.Map(count), List.Count));
    _buffer.Upload(command, count);
  }
}
