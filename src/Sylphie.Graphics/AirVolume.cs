// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>
///   Finds how much light the air has in each part of what is seen. The texture only exists after a frame needs it, or
///   the game prepares it, and stays while the screen has the same shape, so that turning the air on again takes no time.
/// </summary>
internal sealed unsafe class AirVolume(GpuDevice device) : IDisposable {
  /// <summary>Columns that one group of the shader fills, on each side.</summary>
  private const uint GROUP = 8;

  private uint _columns;
  private uint _rows;

  /// <summary>Light of the air up to each part, and how much of what is behind is seen in the alpha.</summary>
  internal SDL_GPUTexture* Handle { get; private set; }

  public void Dispose() {
    // SDL keeps the memory until the GPU finishes the commands that use it.
    if (Handle is not null) { SDL3.SDL_ReleaseGPUTexture(device.Handle, Handle); }

    Handle = null;
    _columns = _rows = 0;
  }

  /// <summary>Fills the grid, which has the size of the texture. Call outside a render pass, after the shadow map.</summary>
  internal void Fill(SDL_GPUCommandBuffer* command, SDL_GPUComputePipeline* pipeline, AirLightUniforms uniforms,
    SDL_GPUTexture* shadow, SDL_GPUSampler* sampler, LightBuffer lights) {
    SDL3.SDL_PushGPUComputeUniformData(command, 0, (nint)(&uniforms), (uint)sizeof(AirLightUniforms));
    // Cycling hands out unused memory when the GPU still reads the previous frame.
    var target = new SDL_GPUStorageTextureReadWriteBinding { texture = Handle, cycle = true };
    var pass = SDL3.SDL_BeginGPUComputePass(command, &target, 1, null, 0);
    if (pass is null) { throw SdlException.FromLastError("SDL_BeginGPUComputePass"); }

    SDL3.SDL_BindGPUComputePipeline(pass, pipeline);
    var map = new SDL_GPUTextureSamplerBinding { texture = shadow, sampler = sampler };
    SDL3.SDL_BindGPUComputeSamplers(pass, 0, &map, 1);
    lights.Bind(pass);
    SDL3.SDL_DispatchGPUCompute(pass, (_columns + GROUP - 1) / GROUP, (_rows + GROUP - 1) / GROUP, 1);
    SDL3.SDL_EndGPUComputePass(pass);
    device.Statistics.PipelineChanges++;
    device.Statistics.EffectDraws++;
  }

  /// <summary>Prepares the texture for a grid, and does nothing when it has the size of the last one.</summary>
  internal void Resize(uint columns, uint rows) {
    if (_columns == columns &&
        _rows == rows) { return; }

    Dispose();
    Handle = device.CreateVolume(columns, rows, AirGrid.SLICES + 1, GpuPipelines.COLOR_FORMAT,
      SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER |
      SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COMPUTE_STORAGE_WRITE);
    // Only now, so that an error on the way is tried again.
    (_columns, _rows) = (columns, rows);
  }
}
