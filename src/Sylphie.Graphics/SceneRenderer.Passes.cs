// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using SDL;
using Sylphie.Platform;

namespace Sylphie.Graphics;

public sealed unsafe partial class SceneRenderer {
  private void Record(SDL_GPUCommandBuffer* command, RenderFrame frame, SDL_GPUTexture* target, uint width, uint height,
    bool isCapture) {
    _targets.Resize(width, height);
    _instances.Upload(command, frame);
    _lights.Upload(command, frame);
    _overlay.Upload(command, frame);
    var shadow = ShadowArea.Create(frame.View, frame.Projection, frame.SunDirection, _meshes.GetBounds(frame),
      SHADOW_SIZE);
    var camera = new CameraUniforms {
      ViewProjection = frame.View * frame.Projection, LightViewProjection = shadow.ViewProjection
    };
    var lighting = LightingUniforms.Create(frame, width, height, SHADOW_SIZE, shadow, _lights.Grid);
    DrawDepth(command, _shadow, shadow.ViewProjection, _pipelines!.ThinShadow);
    DrawDepth(command, _targets.SampledDepth, camera.ViewProjection, _pipelines.ThinOcclusion);
    if (!Matrix4x4.Invert(frame.Projection, out var inverse)) {
      throw new ArgumentException("The projection cannot be inverted.", nameof(frame));
    }

    var post = new PostUniforms { Projection = frame.Projection, InverseProjection = inverse, Settings = _settings };
    DrawOcclusion(command, post, width, height);
    DrawScene(command, camera, lighting);
    DrawBloom(command, post);
    var composite = isCapture ? _pipelines.CaptureComposite : _pipelines.Composite;
    DrawFullscreen(command, composite, target, post, _targets.Resolved, _linear, _targets.Bloom);
    _overlay.Draw(command, isCapture ? _pipelines.CaptureOverlay : _pipelines.Overlay, target, _linear, width, height);
  }

  /// <summary>
  ///   Writes only the depth of the scene, seen through the given matrix. The pipeline is for what is transparent, and
  ///   leaves out a part of it.
  /// </summary>
  private void DrawDepth(SDL_GPUCommandBuffer* command, SDL_GPUTexture* target, Matrix4x4 viewProjection,
    SDL_GPUGraphicsPipeline* thin) {
    var camera = new CameraUniforms { ViewProjection = viewProjection };
    var depth = ClearedDepth(target, SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE);
    SDL3.SDL_PushGPUVertexUniformData(command, 0, (nint)(&camera), (uint)sizeof(CameraUniforms));
    var pass = BeginPass(command, null, &depth);
    try {
      SDL3.SDL_BindGPUGraphicsPipeline(pass, _pipelines!.Depth);
      DrawInstances(pass, _instances.List.Opaque);
      if (_instances.List.TransparentRuns.IsEmpty) { return; }

      SDL3.SDL_BindGPUGraphicsPipeline(pass, thin);
      DrawInstances(pass, _instances.List.TransparentRuns);
    }
    finally { SDL3.SDL_EndGPURenderPass(pass); }
  }

  private void DrawScene(SDL_GPUCommandBuffer* command, CameraUniforms camera, LightingUniforms lighting) {
    var color = new SDL_GPUColorTargetInfo {
      texture = _targets.Color, resolve_texture = _targets.Resolved,
      clear_color = new SDL_FColor { r = 0.035f, g = 0.04f, b = 0.06f, a = 1 },
      load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR, store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_RESOLVE
    };
    var depth = ClearedDepth(_targets.Depth, SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE);
    SDL3.SDL_PushGPUVertexUniformData(command, 0, (nint)(&camera), (uint)sizeof(CameraUniforms));
    SDL3.SDL_PushGPUFragmentUniformData(command, 0, (nint)(&lighting), (uint)sizeof(LightingUniforms));
    var pass = BeginPass(command, &color, &depth);
    try {
      SDL3.SDL_BindGPUGraphicsPipeline(pass, _pipelines!.Scene);
      var samplers = stackalloc SDL_GPUTextureSamplerBinding[2];
      samplers[0] = new SDL_GPUTextureSamplerBinding { texture = _shadow, sampler = _shadowSampler };
      samplers[1] = new SDL_GPUTextureSamplerBinding { texture = _targets.Occlusion, sampler = _linear };
      SDL3.SDL_BindGPUFragmentSamplers(pass, 0, samplers, 2);
      _lights.Bind(pass);
      DrawInstances(pass, _instances.List.Opaque);
      DrawTransparent(pass);
    }
    finally { SDL3.SDL_EndGPURenderPass(pass); }
  }

  private void DrawOcclusion(SDL_GPUCommandBuffer* command, PostUniforms post, uint width, uint height) {
    DrawFullscreen(command, _pipelines!.Occlusion, _targets.Occlusion, post, _targets.SampledDepth, _nearest);
    Blur(command, _pipelines.OcclusionBlur, _targets.Occlusion, _targets.OcclusionScratch, post, width, height);
  }

  private void DrawBloom(SDL_GPUCommandBuffer* command, PostUniforms post) {
    DrawFullscreen(command, _pipelines!.Bright, _targets.Bloom, post, _targets.Resolved, _linear);
    for (var repeat = 0; repeat < 2; repeat++)
      Blur(command, _pipelines.BloomBlur, _targets.Bloom, _targets.BloomScratch, post, _targets.BloomWidth,
        _targets.BloomHeight);
  }

  /// <summary>Blurs a texture horizontally into the scratch texture, then vertically back into itself.</summary>
  private void Blur(SDL_GPUCommandBuffer* command, SDL_GPUGraphicsPipeline* pipeline, SDL_GPUTexture* texture,
    SDL_GPUTexture* scratch, PostUniforms post, uint width, uint height) {
    post.Texel = new Vector4(1f / width, 1f / height, 1, 0);
    DrawFullscreen(command, pipeline, scratch, post, texture, _linear);
    post.Texel = post.Texel with { Z = 0, W = 1 };
    DrawFullscreen(command, pipeline, texture, post, scratch, _linear);
  }

  /// <summary>
  ///   Draws what is transparent, from back to front. Each instance writes its depth before its color, so only its closest
  ///   surface appears.
  /// </summary>
  private void DrawTransparent(SDL_GPURenderPass* pass) {
    foreach (var range in _instances.List.Transparent) {
      var mesh = Bind(pass, range.Mesh);
      SDL3.SDL_BindGPUGraphicsPipeline(pass, _pipelines!.TransparentDepth);
      SDL3.SDL_DrawGPUIndexedPrimitives(pass, mesh.IndexCount, 1, 0, 0, range.First);
      SDL3.SDL_BindGPUGraphicsPipeline(pass, _pipelines.Transparent);
      SDL3.SDL_DrawGPUIndexedPrimitives(pass, mesh.IndexCount, 1, 0, 0, range.First);
    }
  }

  private void DrawInstances(SDL_GPURenderPass* pass, ReadOnlySpan<InstanceRange> ranges) {
    foreach (var range in ranges)
      SDL3.SDL_DrawGPUIndexedPrimitives(pass, Bind(pass, range.Mesh).IndexCount, range.Count, 0, 0, range.First);
  }

  private GpuMesh Bind(SDL_GPURenderPass* pass, MeshId id) {
    var mesh = _meshes[id];
    var vertices = stackalloc SDL_GPUBufferBinding[2];
    vertices[0] = new SDL_GPUBufferBinding { buffer = mesh.Vertices };
    vertices[1] = new SDL_GPUBufferBinding { buffer = _instances.Handle };
    SDL3.SDL_BindGPUVertexBuffers(pass, 0, vertices, 2);
    var indices = new SDL_GPUBufferBinding { buffer = mesh.Indices };
    SDL3.SDL_BindGPUIndexBuffer(pass, &indices, SDL_GPUIndexElementSize.SDL_GPU_INDEXELEMENTSIZE_32BIT);
    return mesh;
  }

  /// <summary>Runs a fragment shader over a whole target. The second texture is optional.</summary>
  private static void DrawFullscreen(SDL_GPUCommandBuffer* command, SDL_GPUGraphicsPipeline* pipeline,
    SDL_GPUTexture* target, PostUniforms uniforms, SDL_GPUTexture* source, SDL_GPUSampler* sampler,
    SDL_GPUTexture* second = null) {
    var color = new SDL_GPUColorTargetInfo {
      texture = target, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
      store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE
    };
    SDL3.SDL_PushGPUFragmentUniformData(command, 0, (nint)(&uniforms), (uint)sizeof(PostUniforms));
    var pass = BeginPass(command, &color, null);
    try {
      SDL3.SDL_BindGPUGraphicsPipeline(pass, pipeline);
      var samplers = stackalloc SDL_GPUTextureSamplerBinding[2];
      samplers[0] = new SDL_GPUTextureSamplerBinding { texture = source, sampler = sampler };
      samplers[1] = new SDL_GPUTextureSamplerBinding { texture = second, sampler = sampler };
      SDL3.SDL_BindGPUFragmentSamplers(pass, 0, samplers, second is null ? 1u : 2);
      SDL3.SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
    }
    finally { SDL3.SDL_EndGPURenderPass(pass); }
  }

  private static SDL_GPUDepthStencilTargetInfo ClearedDepth(SDL_GPUTexture* texture, SDL_GPUStoreOp store)
    => new() {
      texture = texture, clear_depth = 1, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR, store_op = store,
      stencil_load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
      stencil_store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE
    };

  private static SDL_GPURenderPass* BeginPass(SDL_GPUCommandBuffer* command, SDL_GPUColorTargetInfo* color,
    SDL_GPUDepthStencilTargetInfo* depth) {
    var pass = SDL3.SDL_BeginGPURenderPass(command, color, color is null ? 0u : 1, depth);
    return pass is not null ? pass : throw SdlException.FromLastError("SDL_BeginGPURenderPass");
  }
}
