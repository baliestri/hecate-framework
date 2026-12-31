// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Platform;

namespace Sylphie.Graphics;

public sealed unsafe partial class GpuDevice {
  internal SDL_GPUTexture* CreateTexture(uint width, uint height, SDL_GPUTextureFormat format,
    SDL_GPUTextureUsageFlags usage, SDL_GPUSampleCount samples = SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_1) {
    var info = new SDL_GPUTextureCreateInfo {
      type = SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D, format = format, usage = usage, width = width, height = height,
      layer_count_or_depth = 1, num_levels = 1, sample_count = samples
    };
    var texture = SDL3.SDL_CreateGPUTexture(Handle, &info);
    return texture is not null ? texture : throw SdlException.FromLastError("SDL_CreateGPUTexture");
  }

  /// <summary>Creates a texture with depth.</summary>
  internal SDL_GPUTexture* CreateVolume(uint width, uint height, uint depth, SDL_GPUTextureFormat format,
    SDL_GPUTextureUsageFlags usage) {
    var info = new SDL_GPUTextureCreateInfo {
      type = SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_3D, format = format, usage = usage, width = width, height = height,
      layer_count_or_depth = depth, num_levels = 1,
      sample_count = SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_1
    };
    var texture = SDL3.SDL_CreateGPUTexture(Handle, &info);
    return texture is not null ? texture : throw SdlException.FromLastError("SDL_CreateGPUTexture");
  }

  /// <summary>Creates a texture to be read by the shaders and sends its pixels, with four bytes for each one.</summary>
  internal SDL_GPUTexture* CreateImage(uint width, uint height, ReadOnlySpan<byte> pixels,
    SDL_GPUTextureFormat format) {
    var image = CreateTexture(width, height, format, SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER);
    Fill(image, width, height, 1, pixels);
    return image;
  }

  /// <summary>Creates a texture with the same number of texels on its three sides, and sends them.</summary>
  internal SDL_GPUTexture* CreateCube(uint size, ReadOnlySpan<byte> texels, SDL_GPUTextureFormat format) {
    var cube = CreateVolume(size, size, size, format, SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER);
    Fill(cube, size, size, size, texels);
    return cube;
  }

  /// <summary>Sends the content of a whole new texture, which is released when this fails.</summary>
  private void Fill(SDL_GPUTexture* texture, uint width, uint height, uint depth, ReadOnlySpan<byte> content) {
    SDL_GPUTransferBuffer* transfer = null;
    try {
      transfer = CreateTransferBuffer((uint)content.Length,
        SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD);
      var mapped = SDL3.SDL_MapGPUTransferBuffer(Handle, transfer, false);
      if (mapped == 0) { throw SdlException.FromLastError("SDL_MapGPUTransferBuffer"); }

      content.CopyTo(new Span<byte>((void*)mapped, content.Length));
      SDL3.SDL_UnmapGPUTransferBuffer(Handle, transfer);
      var command = AcquireCommand();
      var pass = SDL3.SDL_BeginGPUCopyPass(command);
      var source = new SDL_GPUTextureTransferInfo { transfer_buffer = transfer };
      var destination = new SDL_GPUTextureRegion { texture = texture, w = width, h = height, d = depth };
      SDL3.SDL_UploadToGPUTexture(pass, &source, &destination, false);
      SDL3.SDL_EndGPUCopyPass(pass);
      Submit(command);
    }
    catch {
      SDL3.SDL_ReleaseGPUTexture(Handle, texture);
      throw;
    }
    finally {
      if (transfer is not null) { SDL3.SDL_ReleaseGPUTransferBuffer(Handle, transfer); }
    }
  }

  internal SDL_GPUBuffer* CreateBuffer(uint size, SDL_GPUBufferUsageFlags usage) {
    var info = new SDL_GPUBufferCreateInfo { size = size, usage = usage };
    var buffer = SDL3.SDL_CreateGPUBuffer(Handle, &info);
    return buffer is not null ? buffer : throw SdlException.FromLastError("SDL_CreateGPUBuffer");
  }

  internal SDL_GPUTransferBuffer* CreateTransferBuffer(uint size, SDL_GPUTransferBufferUsage usage) {
    var info = new SDL_GPUTransferBufferCreateInfo { size = size, usage = usage };
    var buffer = SDL3.SDL_CreateGPUTransferBuffer(Handle, &info);
    return buffer is not null ? buffer : throw SdlException.FromLastError("SDL_CreateGPUTransferBuffer");
  }

  /// <summary>Creates what reads a texture.</summary>
  /// <param name="filter">How the texels become pixels.</param>
  /// <param name="isComparison">Whether it compares depths for shadows.</param>
  /// <param name="isRepeated">Whether the texture starts again after its edges, instead of keeping the last texel.</param>
  internal SDL_GPUSampler* CreateSampler(SDL_GPUFilter filter, bool isComparison = false, bool isRepeated = false) {
    var edge = isRepeated
      ? SDL_GPUSamplerAddressMode.SDL_GPU_SAMPLERADDRESSMODE_REPEAT
      : SDL_GPUSamplerAddressMode.SDL_GPU_SAMPLERADDRESSMODE_CLAMP_TO_EDGE;
    var info = new SDL_GPUSamplerCreateInfo {
      min_filter = filter, mag_filter = filter,
      mipmap_mode = SDL_GPUSamplerMipmapMode.SDL_GPU_SAMPLERMIPMAPMODE_NEAREST,
      address_mode_u = edge, address_mode_v = edge, address_mode_w = edge,
      enable_compare = isComparison, compare_op = SDL_GPUCompareOp.SDL_GPU_COMPAREOP_LESS_OR_EQUAL
    };
    var sampler = SDL3.SDL_CreateGPUSampler(Handle, &info);
    return sampler is not null ? sampler : throw SdlException.FromLastError("SDL_CreateGPUSampler");
  }

  internal SDL_GPUCommandBuffer* AcquireCommand() {
    var command = SDL3.SDL_AcquireGPUCommandBuffer(Handle);
    return command is not null ? command : throw SdlException.FromLastError("SDL_AcquireGPUCommandBuffer");
  }

  /// <summary>Submits a command. SDL consumes it even when this fails.</summary>
  internal static void Submit(SDL_GPUCommandBuffer* command) {
    if (!SDL3.SDL_SubmitGPUCommandBuffer(command)) { throw SdlException.FromLastError("SDL_SubmitGPUCommandBuffer"); }
  }
}
