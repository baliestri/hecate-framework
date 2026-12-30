// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using SDL;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>Keeps every color table sent to the GPU. Without one, it takes no memory there.</summary>
internal sealed unsafe class ColorTableStore(GpuDevice device) : IDisposable {
  private const SDL_GPUTextureFormat FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R16G16B16A16_UNORM;
  private readonly ColorTableRegistry<GpuColorTable> _tables = new();

  public void Dispose() {
    foreach (var table in _tables.Values) Release(table);

    _tables.Clear();
  }

  internal ColorTableId Add(ColorTableData table) {
    var texels = ColorTableTexels.Create(table);
    return _tables.Add(new GpuColorTable(device.CreateCube((uint)texels.Size,
      MemoryMarshal.AsBytes(texels.Values), FORMAT)));
  }

  /// <summary>Releases a table. SDL waits for the frames that still use it.</summary>
  internal void Remove(ColorTableId table)
    => Release(_tables.Remove(table));

  internal void Verify(RenderFrame frame)
    => _tables.Verify(frame);

  internal SDL_GPUTexture* Get(ColorTableId table)
    => _tables[table].Texture;

  private void Release(GpuColorTable table)
    => SDL3.SDL_ReleaseGPUTexture(device.Handle, table.Texture);
}
