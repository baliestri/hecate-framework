// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;
using SDL;

namespace Sylphie.Graphics;

/// <summary>Holds the point lights of the current frame, and which of them reach each cell of the ground.</summary>
internal sealed unsafe class LightBuffer(GpuDevice device) : IDisposable {
  private const SDL_GPUBufferUsageFlags USAGE = SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_GRAPHICS_STORAGE_READ |
                                                SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_COMPUTE_STORAGE_READ;

  private readonly StreamBuffer _cells = new(device, sizeof(uint), USAGE);
  private readonly StreamBuffer _lights = new(device, Unsafe.SizeOf<LightData>(), USAGE);

  internal LightGrid Grid { get; } = new();

  public void Dispose() {
    _cells.Dispose();
    _lights.Dispose();
  }

  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame) {
    var lights = frame.LightSpan;
    Grid.Build(lights);
    var cells = Grid.Data;
    cells.CopyTo(new Span<uint>(_cells.Map((uint)cells.Length), cells.Length));
    _cells.Upload(command, (uint)cells.Length);

    // The shader needs a buffer even when it reads nothing from it.
    var count = Math.Max(lights.Length, 1);
    var data = new Span<LightData>(_lights.Map((uint)count), count);
    if (lights.IsEmpty) { data.Clear(); }

    for (var index = 0; index < lights.Length; index++) {
      ref readonly var light = ref lights[index];
      data[index] = new LightData {
        PositionAndRadius = new Vector4(light.Position, light.Radius), Color = new Vector4(light.Color, 0)
      };
    }

    _lights.Upload(command, (uint)count);
  }

  internal void Bind(SDL_GPURenderPass* pass) {
    var buffers = stackalloc SDL_GPUBuffer*[2];
    buffers[0] = _lights.Handle;
    buffers[1] = _cells.Handle;
    SDL3.SDL_BindGPUFragmentStorageBuffers(pass, 0, buffers, 2);
  }

  internal void Bind(SDL_GPUComputePass* pass) {
    var buffers = stackalloc SDL_GPUBuffer*[2];
    buffers[0] = _lights.Handle;
    buffers[1] = _cells.Handle;
    SDL3.SDL_BindGPUComputeStorageBuffers(pass, 0, buffers, 2);
  }
}
