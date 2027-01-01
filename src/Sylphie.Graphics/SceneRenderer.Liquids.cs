// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using SDL;

namespace Sylphie.Graphics;

public sealed unsafe partial class SceneRenderer {
  /// <summary>
  ///   Creates what draws the liquids of a frame, and draws with it once, because the first time that the GPU uses it
  ///   also takes longer. The result goes to textures that every frame clears.
  /// </summary>
  private void PrepareLiquids(RenderFrame frame) {
    var (hasBlur, hasAir) = (frame.DepthOfField.IsEnabled, frame.Air.IsEnabled);
    var pipelines = _pipelines!.GetLiquids(hasBlur, hasAir);
    if (pipelines.WereUsed) { return; }

    var command = _device.AcquireCommand();
    try {
      _lights.Upload(command, frame);
      _liquids.UploadNothing(command);
      DrawNoLiquid(command, pipelines, hasBlur, hasAir);
    }
    catch {
      _ = SDL3.SDL_CancelGPUCommandBuffer(command);
      throw;
    }

    GpuDevice.Submit(command);
    pipelines.WereUsed = true;
  }

  /// <summary>Draws a triangle without a size, with everything that the shaders need.</summary>
  private void DrawNoLiquid(SDL_GPUCommandBuffer* command, LiquidPipelines pipelines, bool hasBlur, bool hasAir) {
    var colors = stackalloc SDL_GPUColorTargetInfo[2];
    colors[0] = new SDL_GPUColorTargetInfo {
      texture = _targets.Color, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR,
      store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE
    };
    colors[1] = colors[0] with { texture = _focus.SampledBlur };
    var depth = ClearedDepth(_targets.Depth, SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE);
    var pass = BeginPass(command, colors, &depth, hasBlur ? 2u : 1);
    try {
      var buffers = stackalloc SDL_GPUBufferBinding[2];
      buffers[0] = buffers[1] = new SDL_GPUBufferBinding { buffer = _liquids.Handle };
      BindPipeline(pass, pipelines.Depth);
      SDL3.SDL_BindGPUVertexBuffers(pass, 0, buffers, 2);
      SDL3.SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
      BindPipeline(pass, pipelines.Surface);
      BindLighting(pass, _noOcclusion);
      if (hasAir) { BindAir(pass); }

      BindSolidDepth(pass, pipelines, _targets.SampledDepth);
      BindRepeated(pass, pipelines.ImageSlot, null);
      SDL3.SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
    }
    finally { SDL3.SDL_EndGPURenderPass(pass); }
  }

  /// <summary>Returns the texture with the depth of what is behind the liquids.</summary>
  private SDL_GPUTexture* GetSolidDepth(bool isApart)
    => isApart ? _targets.SolidDepth : _targets.SampledDepth;

  /// <summary>
  ///   Writes the depth of what is solid, for the liquids to read. The one that the occlusion reads is the same when
  ///   nothing transparent is in it, and then it is not drawn again.
  /// </summary>
  private void DrawSolidDepth(SDL_GPUCommandBuffer* command, Matrix4x4 viewProjection, bool isApart,
    RenderFrame frame) {
    if (!_liquids.List.IsClear ||
        frame.AmbientOcclusion.IsEnabled && !isApart) { return; }

    DrawDepth(command, GetSolidDepth(isApart), viewProjection, null, _pipelines!.MaskedOcclusion,
      _pipelines.CardOcclusion, !_instances.List.SolidCards.IsEmpty);
  }

  /// <summary>
  ///   Draws the liquids over what is solid. When something of them can be in front of the rest, the depth of all comes
  ///   first, so that each pixel only has the color of the closest one.
  /// </summary>
  private void DrawLiquids(SDL_GPUCommandBuffer* command, SDL_GPURenderPass* pass, RenderFrame frame,
    in Matrix4x4 viewProjection, bool isApart) {
    if (_liquids.List.Count == 0) { return; }

    var pipelines = _pipelines!.GetLiquids(frame.DepthOfField.IsEnabled, frame.Air.IsEnabled);
    if (_liquids.List.CanOverlap) {
      BindPipeline(pass, pipelines.Depth);
      for (var index = 0; index < frame.Liquids.Length; index++) DrawLiquid(pass, frame, index);
    }

    BindPipeline(pass, pipelines.Surface);
    BindSolidDepth(pass, pipelines, GetSolidDepth(isApart));
    var values = LiquidUniforms.Create(frame, viewProjection);
    for (var index = 0; index < frame.Liquids.Length; index++) {
      values.Describe(frame.Liquids[index].Liquid);
      SDL3.SDL_PushGPUFragmentUniformData(command, pipelines.UniformSlot, (nint)(&values),
        (uint)sizeof(LiquidUniforms));
      BindRepeated(pass, pipelines.ImageSlot, _meshes[frame.Liquids[index].Mesh].Surface.Image);
      DrawLiquid(pass, frame, index);
    }

    pipelines.WereUsed = true;
  }

  private void BindSolidDepth(SDL_GPURenderPass* pass, LiquidPipelines pipelines, SDL_GPUTexture* texture) {
    var depth = new SDL_GPUTextureSamplerBinding { texture = texture, sampler = _nearest };
    SDL3.SDL_BindGPUFragmentSamplers(pass, pipelines.DepthSlot, &depth, 1);
  }

  private void DrawLiquid(SDL_GPURenderPass* pass, RenderFrame frame, int index)
    => DrawMesh(pass, Bind(pass, frame.Liquids[index].Mesh, _liquids.Handle), (uint)index, 1);
}
