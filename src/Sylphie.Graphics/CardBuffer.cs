// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using SDL;

namespace Sylphie.Graphics;

/// <summary>Holds the cards of the current frame: first the solid ones, and then the others as they are drawn.</summary>
internal sealed unsafe class CardBuffer(GpuDevice device) : IDisposable {
  private readonly StreamBuffer _buffer = new(device, Unsafe.SizeOf<CardData>(),
    SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);

  internal SDL_GPUBuffer* Handle => _buffer.Handle;

  public void Dispose()
    => _buffer.Dispose();

  /// <param name="command">Command that sends them.</param>
  /// <param name="frame">Frame that has them.</param>
  /// <param name="list">What <see cref="DrawList.Build" /> found in the same frame.</param>
  /// <param name="shadow">Area with shadows of the same frame.</param>
  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame, DrawList list, in ShadowArea shadow) {
    if (list.CardCount == 0) { return; }

    var count = (uint)list.CardCount;
    list.CopyCards(frame, CardView.Create(frame, shadow.Texel),
      new Span<CardData>(_buffer.Map(count), list.CardCount));
    _buffer.Upload(command, count);
  }
}
