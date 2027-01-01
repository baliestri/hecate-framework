// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Assets;
using Sylphie.Platform;

namespace Sylphie.Graphics;

internal static unsafe class ShaderLoader {
  /// <summary>Loads a DXIL file. <paramref name="entrypoint" /> must end with a zero byte.</summary>
  internal static SDL_GPUShader* Load(GpuDevice device, string path, SDL_GPUShaderStage stage,
    ReadOnlySpan<byte> entrypoint, uint uniforms, uint samplers, uint buffers) {
    var code = Read(path);
    // SDL copies the code while creating the shader, so neither pointer outlives this call.
    fixed (byte* bytes = code)
    fixed (byte* entry = entrypoint) {
      var info = new SDL_GPUShaderCreateInfo {
        code = bytes, code_size = (nuint)code.Length, entrypoint = entry,
        format = SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_DXIL, stage = stage, num_uniform_buffers = uniforms,
        num_samplers = samplers, num_storage_buffers = buffers
      };
      var shader = SDL3.SDL_CreateGPUShader(device.Handle, &info);
      return shader is not null ? shader : throw SdlException.FromLastError($"SDL_CreateGPUShader ({path})");
    }
  }

  /// <summary>
  ///   Loads the DXIL file of a compute shader that fills one texture, in groups of 8 by 8.
  ///   <paramref name="entrypoint" /> must end with a zero byte.
  /// </summary>
  internal static SDL_GPUComputePipeline* LoadCompute(GpuDevice device, string path, ReadOnlySpan<byte> entrypoint,
    uint samplers, uint buffers, uint uniforms) {
    var code = Read(path);
    fixed (byte* bytes = code)
    fixed (byte* entry = entrypoint) {
      var info = new SDL_GPUComputePipelineCreateInfo {
        code = bytes, code_size = (nuint)code.Length, entrypoint = entry,
        format = SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_DXIL, num_samplers = samplers,
        num_readonly_storage_buffers = buffers, num_readwrite_storage_textures = 1, num_uniform_buffers = uniforms,
        threadcount_x = 8, threadcount_y = 8, threadcount_z = 1
      };
      var pipeline = SDL3.SDL_CreateGPUComputePipeline(device.Handle, &info);
      return pipeline is not null
        ? pipeline
        : throw SdlException.FromLastError($"SDL_CreateGPUComputePipeline ({path})");
    }
  }

  private static byte[] Read(string path) {
    byte[] code;
    try { code = File.ReadAllBytes(path); }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
      throw new AssetException($"Cannot read shader '{path}': {error.Message}", error);
    }

    return code.AsSpan().StartsWith("DXBC"u8)
      ? code
      : throw new AssetException($"Shader '{path}' is not a DXIL container.");
  }
}
