// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Platform;

namespace Sylphie.Graphics;

/// <summary>Creates every graphics pipeline once and releases them together.</summary>
internal sealed unsafe class GpuPipelines : IDisposable {
  internal const SDL_GPUTextureFormat COLOR_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R16G16B16A16_FLOAT;
  internal const SDL_GPUTextureFormat DEPTH_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_D32_FLOAT;
  internal const SDL_GPUTextureFormat OCCLUSION_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8_UNORM;
  internal const SDL_GPUTextureFormat OVERLAY_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM;
  internal const SDL_GPUSampleCount SAMPLES = SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_4;

  /// <summary>Puts a color over another one. The shaders already multiply the colors by the alpha.</summary>
  private readonly static SDL_GPUColorTargetBlendState _premultiplied = new() {
    enable_blend = true, color_blend_op = SDL_GPUBlendOp.SDL_GPU_BLENDOP_ADD,
    src_color_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE,
    dst_color_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE_MINUS_SRC_ALPHA,
    alpha_blend_op = SDL_GPUBlendOp.SDL_GPU_BLENDOP_ADD,
    src_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE,
    dst_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE_MINUS_SRC_ALPHA
  };

  private readonly GpuDevice _device;
  private readonly string _directory;

  internal GpuPipelines(GpuDevice device, string directory) {
    _device = device;
    _directory = directory;
    try {
      Depth = CreateGeometry("Depth.vert", "VSDepth\0"u8, "Depth.frag", "PSDepth\0"u8, GeometryKind.Depth);
      Scene = CreateGeometry("Scene.vert", "VSMain\0"u8, "Scene.frag", "PSMain\0"u8, GeometryKind.Opaque);
      ThinShadow = CreateGeometry("Thin.vert", "VSThin\0"u8, "ThinShadow.frag", "PSThinShadow\0"u8,
        GeometryKind.Depth);
      ThinOcclusion = CreateGeometry("Thin.vert", "VSThin\0"u8, "ThinOcclusion.frag", "PSThinOcclusion\0"u8,
        GeometryKind.Depth);
      // Both use the vertex shader of the scene, because the color only appears where the depths are equal.
      TransparentDepth = CreateGeometry("Scene.vert", "VSMain\0"u8, "Depth.frag", "PSDepth\0"u8,
        GeometryKind.TransparentDepth);
      Transparent = CreateGeometry("Scene.vert", "VSMain\0"u8, "Scene.frag", "PSMain\0"u8, GeometryKind.Transparent);
      Billboard = CreateBillboard("Billboard.vert", "VSMain\0"u8, "Billboard.frag", "PSMain\0"u8);
      FoggyBillboard = CreateBillboard("FoggyBillboard.vert", "VSFoggy\0"u8, "FoggyBillboard.frag", "PSFoggy\0"u8);
      Card = CreateCard("Card.vert", "VSMain\0"u8, "Card.frag", "PSMain\0"u8, CardKind.Solid);
      BlendedCard = CreateCard("Card.vert", "VSMain\0"u8, "Card.frag", "PSMain\0"u8, CardKind.Blended);
      CardShadow = CreateCard("CardShadow.vert", "VSShadow\0"u8, "CardShadow.frag", "PSShadow\0"u8, CardKind.Depth);
      CardOcclusion = CreateCard("CardOcclusion.vert", "VSOcclusion\0"u8, "CardOcclusion.frag", "PSOcclusion\0"u8,
        CardKind.Depth);
      Occlusion = CreateFullscreen("Occlusion.frag", "PSOcclusion\0"u8, 1, OCCLUSION_FORMAT);
      OcclusionBlur = CreateFullscreen("Blur.frag", "PSBlur\0"u8, 1, OCCLUSION_FORMAT);
      Bright = CreateFullscreen("Bright.frag", "PSBright\0"u8, 1, COLOR_FORMAT);
      BloomBlur = CreateFullscreen("Blur.frag", "PSBlur\0"u8, 1, COLOR_FORMAT);
      var windowFormat = SDL3.SDL_GetGPUSwapchainTextureFormat(device.Handle, device.Window);
      Composite = CreateFullscreen("Composite.frag", "PSComposite\0"u8, 2, windowFormat);
      CaptureComposite = CreateFullscreen("Composite.frag", "PSComposite\0"u8, 2, FrameCapture.FORMAT);
      GradedComposite = CreateFullscreen("GradedComposite.frag", "PSGradedComposite\0"u8, 2, windowFormat);
      CaptureGradedComposite =
        CreateFullscreen("GradedComposite.frag", "PSGradedComposite\0"u8, 2, FrameCapture.FORMAT);
      Overlay = CreateOverlay(windowFormat);
      CaptureOverlay = CreateOverlay(FrameCapture.FORMAT);
    }
    catch {
      Dispose();
      throw;
    }
  }

  internal SDL_GPUGraphicsPipeline* Depth { get; private set; }
  internal SDL_GPUGraphicsPipeline* Scene { get; private set; }

  /// <summary>Same as <see cref="Depth" />, leaving out a part of the texels of the shadow map.</summary>
  internal SDL_GPUGraphicsPipeline* ThinShadow { get; private set; }

  /// <summary>Same as <see cref="Depth" />, leaving out a part of the pixels that the occlusion reads.</summary>
  internal SDL_GPUGraphicsPipeline* ThinOcclusion { get; private set; }

  /// <summary>Writes the closest surface of a transparent instance, without changing the color.</summary>
  internal SDL_GPUGraphicsPipeline* TransparentDepth { get; private set; }

  /// <summary>Blends the surface that <see cref="TransparentDepth" /> found.</summary>
  internal SDL_GPUGraphicsPipeline* Transparent { get; private set; }

  /// <summary>
  ///   Blends rectangles such as particles. They are hidden by what is in front of them, but hide nothing themselves.
  /// </summary>
  internal SDL_GPUGraphicsPipeline* Billboard { get; private set; }

  /// <summary>
  ///   Same as <see cref="Billboard" />, covered by fog. The others always calculate it, but particles cover each other
  ///   many times, and without fog they must be as they were.
  /// </summary>
  internal SDL_GPUGraphicsPipeline* FoggyBillboard { get; private set; }

  /// <summary>Draws the rectangles that hide what is behind their masks.</summary>
  internal SDL_GPUGraphicsPipeline* Card { get; private set; }

  /// <summary>Same as <see cref="Card" />, for the ones that are blended and hide nothing.</summary>
  internal SDL_GPUGraphicsPipeline* BlendedCard { get; private set; }

  /// <summary>Writes the masks to the shadow map, leaving out a part of the ones that vanish.</summary>
  internal SDL_GPUGraphicsPipeline* CardShadow { get; private set; }

  /// <summary>Writes the masks to what the occlusion reads, leaving out a part of the ones that vanish.</summary>
  internal SDL_GPUGraphicsPipeline* CardOcclusion { get; private set; }

  internal SDL_GPUGraphicsPipeline* Occlusion { get; private set; }
  internal SDL_GPUGraphicsPipeline* OcclusionBlur { get; private set; }
  internal SDL_GPUGraphicsPipeline* Bright { get; private set; }
  internal SDL_GPUGraphicsPipeline* BloomBlur { get; private set; }
  internal SDL_GPUGraphicsPipeline* Composite { get; private set; }

  /// <summary>Same as <see cref="Composite" />, in the format of a captured image.</summary>
  internal SDL_GPUGraphicsPipeline* CaptureComposite { get; private set; }

  /// <summary>Same as <see cref="Composite" />, for a frame that changes the colors.</summary>
  internal SDL_GPUGraphicsPipeline* GradedComposite { get; private set; }

  /// <summary>Same as <see cref="GradedComposite" />, in the format of a captured image.</summary>
  internal SDL_GPUGraphicsPipeline* CaptureGradedComposite { get; private set; }

  internal SDL_GPUGraphicsPipeline* Overlay { get; private set; }

  /// <summary>Same as <see cref="Overlay" />, in the format of a captured image.</summary>
  internal SDL_GPUGraphicsPipeline* CaptureOverlay { get; private set; }

  public void Dispose() {
    Release(Depth);
    Release(Scene);
    Release(ThinShadow);
    Release(ThinOcclusion);
    Release(TransparentDepth);
    Release(Transparent);
    Release(Billboard);
    Release(FoggyBillboard);
    Release(Card);
    Release(BlendedCard);
    Release(CardShadow);
    Release(CardOcclusion);
    Release(Occlusion);
    Release(OcclusionBlur);
    Release(Bright);
    Release(BloomBlur);
    Release(Composite);
    Release(CaptureComposite);
    Release(GradedComposite);
    Release(CaptureGradedComposite);
    Release(Overlay);
    Release(CaptureOverlay);
    Depth = Scene = Occlusion = OcclusionBlur = Bright = BloomBlur = Composite = CaptureComposite = null;
    Overlay = CaptureOverlay = ThinShadow = ThinOcclusion = TransparentDepth = Transparent = Billboard = null;
    Card = BlendedCard = CardShadow = CardOcclusion = FoggyBillboard = GradedComposite = CaptureGradedComposite = null;
  }

  private void Release(SDL_GPUGraphicsPipeline* pipeline) {
    if (pipeline is not null) { SDL3.SDL_ReleaseGPUGraphicsPipeline(_device.Handle, pipeline); }
  }

  /// <summary>Pipeline for instanced meshes. Only <see cref="GeometryKind.Depth" /> has no multisampling.</summary>
  private SDL_GPUGraphicsPipeline* CreateGeometry(string vertex, ReadOnlySpan<byte> vertexEntry, string fragment,
    ReadOnlySpan<byte> fragmentEntry, GeometryKind kind) {
    var isLit = kind is GeometryKind.Opaque or GeometryKind.Transparent;
    var hasColor = kind is not GeometryKind.Depth;
    var buffers = stackalloc SDL_GPUVertexBufferDescription[2];
    buffers[0] = new SDL_GPUVertexBufferDescription {
      slot = 0, pitch = 40, input_rate = SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_VERTEX
    };
    buffers[1] = new SDL_GPUVertexBufferDescription {
      slot = 1, pitch = 80, input_rate = SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_INSTANCE
    };
    const SDL_GPUVertexElementFormat FLOAT3 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT3;
    const SDL_GPUVertexElementFormat FLOAT4 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT4;
    var attributes = stackalloc SDL_GPUVertexAttribute[8];
    attributes[0] = new SDL_GPUVertexAttribute { location = 0, buffer_slot = 0, format = FLOAT3, offset = 0 };
    attributes[1] = new SDL_GPUVertexAttribute { location = 1, buffer_slot = 0, format = FLOAT3, offset = 12 };
    attributes[2] = new SDL_GPUVertexAttribute { location = 2, buffer_slot = 0, format = FLOAT4, offset = 24 };
    for (var row = 0u; row < 5; row++)
      attributes[3 + row] = new SDL_GPUVertexAttribute {
        location = 3 + row, buffer_slot = 1, format = FLOAT4, offset = row * 16
      };

    var target = new SDL_GPUColorTargetDescription {
      format = COLOR_FORMAT,
      blend_state = kind switch {
        GeometryKind.Transparent => _premultiplied,
        // A mask of zero, so that the color stays as it is.
        GeometryKind.TransparentDepth => new SDL_GPUColorTargetBlendState { enable_color_write_mask = true },
        var _ => default
      }
    };
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      vertex_input_state = new SDL_GPUVertexInputState {
        vertex_buffer_descriptions = buffers, num_vertex_buffers = 2, vertex_attributes = attributes,
        num_vertex_attributes = 8
      },
      rasterizer_state = new SDL_GPURasterizerState {
        cull_mode = SDL_GPUCullMode.SDL_GPU_CULLMODE_BACK,
        front_face = SDL_GPUFrontFace.SDL_GPU_FRONTFACE_COUNTER_CLOCKWISE, enable_depth_clip = true
      },
      multisample_state = new SDL_GPUMultisampleState {
        sample_count = hasColor ? SAMPLES : SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_1
      },
      depth_stencil_state = new SDL_GPUDepthStencilState {
        enable_depth_test = true, enable_depth_write = kind is not GeometryKind.Transparent,
        compare_op = kind is GeometryKind.Transparent
          ? SDL_GPUCompareOp.SDL_GPU_COMPAREOP_EQUAL
          : SDL_GPUCompareOp.SDL_GPU_COMPAREOP_LESS
      },
      target_info = new SDL_GPUGraphicsPipelineTargetInfo {
        color_target_descriptions = &target, num_color_targets = hasColor ? 1u : 0, has_depth_stencil_target = true,
        depth_stencil_format = DEPTH_FORMAT
      }
    };
    return Create(info, vertex, vertexEntry, 1, fragment, fragmentEntry, isLit ? 1u : 0, isLit ? 2u : 0,
      isLit ? 2u : 0);
  }

  /// <summary>Pipeline for instanced rectangles in the scene. All of them share it, whatever they blend.</summary>
  private SDL_GPUGraphicsPipeline* CreateBillboard(string vertex, ReadOnlySpan<byte> vertexEntry, string fragment,
    ReadOnlySpan<byte> fragmentEntry) {
    var buffer = new SDL_GPUVertexBufferDescription {
      slot = 0, pitch = (uint)sizeof(BillboardData),
      input_rate = SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_INSTANCE
    };
    var attributes = stackalloc SDL_GPUVertexAttribute[4];
    for (var index = 0u; index < 4; index++)
      attributes[index] = new SDL_GPUVertexAttribute {
        location = index, buffer_slot = 0, offset = index * 16,
        format = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT4
      };

    var target = new SDL_GPUColorTargetDescription { format = COLOR_FORMAT, blend_state = _premultiplied };
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      vertex_input_state = new SDL_GPUVertexInputState {
        vertex_buffer_descriptions = &buffer, num_vertex_buffers = 1, vertex_attributes = attributes,
        num_vertex_attributes = 4
      },
      rasterizer_state = new SDL_GPURasterizerState { enable_depth_clip = true },
      multisample_state = new SDL_GPUMultisampleState { sample_count = SAMPLES },
      depth_stencil_state = new SDL_GPUDepthStencilState {
        enable_depth_test = true, compare_op = SDL_GPUCompareOp.SDL_GPU_COMPAREOP_LESS_OR_EQUAL
      },
      target_info = new SDL_GPUGraphicsPipelineTargetInfo {
        color_target_descriptions = &target, num_color_targets = 1, has_depth_stencil_target = true,
        depth_stencil_format = DEPTH_FORMAT
      }
    };
    return Create(info, vertex, vertexEntry, 1, fragment, fragmentEntry, 0, 1);
  }

  /// <summary>Pipeline for instanced <see cref="CardData" />, which are seen from both sides.</summary>
  private SDL_GPUGraphicsPipeline* CreateCard(string vertex, ReadOnlySpan<byte> vertexEntry, string fragment,
    ReadOnlySpan<byte> fragmentEntry, CardKind kind) {
    const uint VALUES = 8;
    var hasColor = kind is not CardKind.Depth;
    var buffer = new SDL_GPUVertexBufferDescription {
      slot = 0, pitch = (uint)sizeof(CardData), input_rate = SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_INSTANCE
    };
    var attributes = stackalloc SDL_GPUVertexAttribute[(int)VALUES];
    for (var index = 0u; index < VALUES; index++)
      attributes[index] = new SDL_GPUVertexAttribute {
        location = index, buffer_slot = 0, offset = index * 16,
        format = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT4
      };

    var target = new SDL_GPUColorTargetDescription {
      format = COLOR_FORMAT, blend_state = kind is CardKind.Blended ? _premultiplied : default
    };
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      vertex_input_state = new SDL_GPUVertexInputState {
        vertex_buffer_descriptions = &buffer, num_vertex_buffers = 1, vertex_attributes = attributes,
        num_vertex_attributes = VALUES
      },
      rasterizer_state = new SDL_GPURasterizerState {
        front_face = SDL_GPUFrontFace.SDL_GPU_FRONTFACE_COUNTER_CLOCKWISE, enable_depth_clip = true
      },
      multisample_state = new SDL_GPUMultisampleState {
        sample_count = hasColor ? SAMPLES : SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_1
      },
      depth_stencil_state = new SDL_GPUDepthStencilState {
        enable_depth_test = true, enable_depth_write = kind is not CardKind.Blended,
        compare_op = kind is CardKind.Blended
          ? SDL_GPUCompareOp.SDL_GPU_COMPAREOP_LESS_OR_EQUAL
          : SDL_GPUCompareOp.SDL_GPU_COMPAREOP_LESS
      },
      target_info = new SDL_GPUGraphicsPipelineTargetInfo {
        color_target_descriptions = &target, num_color_targets = hasColor ? 1u : 0, has_depth_stencil_target = true,
        depth_stencil_format = DEPTH_FORMAT
      }
    };
    return Create(info, vertex, vertexEntry, 1, fragment, fragmentEntry, hasColor ? 1u : 0, hasColor ? 3u : 1,
      hasColor ? 2u : 0);
  }

  /// <summary>Pipeline that covers the target with one triangle and reads the given number of textures.</summary>
  private SDL_GPUGraphicsPipeline* CreateFullscreen(string fragment, ReadOnlySpan<byte> entry, uint samplers,
    SDL_GPUTextureFormat format) {
    var target = new SDL_GPUColorTargetDescription { format = format };
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      rasterizer_state = new SDL_GPURasterizerState { enable_depth_clip = true },
      target_info = new SDL_GPUGraphicsPipelineTargetInfo {
        color_target_descriptions = &target, num_color_targets = 1
      }
    };
    return Create(info, "Post.vert", "VSMain\0"u8, 0, fragment, entry, 1, samplers);
  }

  /// <summary>Pipeline that blends instanced rectangles over the target.</summary>
  private SDL_GPUGraphicsPipeline* CreateOverlay(SDL_GPUTextureFormat format) {
    var buffer = new SDL_GPUVertexBufferDescription {
      slot = 0, pitch = (uint)sizeof(OverlayQuad), input_rate = SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_INSTANCE
    };
    var attributes = stackalloc SDL_GPUVertexAttribute[6];
    for (var index = 0u; index < 6; index++)
      attributes[index] = new SDL_GPUVertexAttribute {
        // Four groups of four values, and then two single ones.
        location = index, buffer_slot = 0, offset = index < 4 ? index * 16 : 64 + (index - 4) * 4,
        format = index < 4
          ? SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT4
          : SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT
      };

    var target = new SDL_GPUColorTargetDescription {
      format = format, blend_state = _premultiplied
    };
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      vertex_input_state = new SDL_GPUVertexInputState {
        vertex_buffer_descriptions = &buffer, num_vertex_buffers = 1, vertex_attributes = attributes,
        num_vertex_attributes = 6
      },
      rasterizer_state = new SDL_GPURasterizerState { enable_depth_clip = true },
      target_info = new SDL_GPUGraphicsPipelineTargetInfo {
        color_target_descriptions = &target, num_color_targets = 1
      }
    };
    return Create(info, "Overlay.vert", "VSMain\0"u8, 1, "Overlay.frag", "PSMain\0"u8, 0, 1);
  }

  private SDL_GPUGraphicsPipeline* Create(SDL_GPUGraphicsPipelineCreateInfo info, string vertex,
    ReadOnlySpan<byte> vertexEntry, uint vertexUniforms, string fragment, ReadOnlySpan<byte> fragmentEntry,
    uint fragmentUniforms, uint samplers, uint buffers = 0) {
    try {
      info.vertex_shader = ShaderLoader.Load(_device, Path.Combine(_directory, vertex + ".dxil"),
        SDL_GPUShaderStage.SDL_GPU_SHADERSTAGE_VERTEX, vertexEntry, vertexUniforms, 0, 0);
      info.fragment_shader = ShaderLoader.Load(_device, Path.Combine(_directory, fragment + ".dxil"),
        SDL_GPUShaderStage.SDL_GPU_SHADERSTAGE_FRAGMENT, fragmentEntry, fragmentUniforms, samplers, buffers);
      info.primitive_type = SDL_GPUPrimitiveType.SDL_GPU_PRIMITIVETYPE_TRIANGLELIST;
      var pipeline = SDL3.SDL_CreateGPUGraphicsPipeline(_device.Handle, &info);
      return pipeline is not null
        ? pipeline
        : throw SdlException.FromLastError($"SDL_CreateGPUGraphicsPipeline ({vertex}, {fragment})");
    }
    finally {
      // Pipelines keep their own copy of the shaders.
      if (info.vertex_shader is not null) { SDL3.SDL_ReleaseGPUShader(_device.Handle, info.vertex_shader); }

      if (info.fragment_shader is not null) { SDL3.SDL_ReleaseGPUShader(_device.Handle, info.fragment_shader); }
    }
  }
}
