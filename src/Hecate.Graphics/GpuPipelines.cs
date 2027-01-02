// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Hecate.Assets;
using Hecate.Platform;
using SDL;

namespace Hecate.Graphics;

/// <summary>Creates every graphics pipeline once and releases them together.</summary>
internal sealed unsafe class GpuPipelines : IDisposable {
  internal const SDL_GPUTextureFormat COLOR_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R16G16B16A16_FLOAT;
  internal const SDL_GPUTextureFormat DEPTH_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_D32_FLOAT;
  internal const SDL_GPUTextureFormat OCCLUSION_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8_UNORM;
  internal const SDL_GPUTextureFormat OVERLAY_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM;
  internal const SDL_GPUTextureFormat BLUR_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8_UNORM;

  /// <summary>
  ///   How much what is transparent is blurred to each side of the focus, and the weight. Eight bits are not enough: what
  ///   almost vanishes would jump from one radius to another.
  /// </summary>
  internal const SDL_GPUTextureFormat LAYER_FORMAT = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R10G10B10A2_UNORM;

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

  /// <summary>
  ///   The same, but the alpha of the target says how much is still seen of what was there before. It starts at one.
  /// </summary>
  private readonly static SDL_GPUColorTargetBlendState _layered = _premultiplied with {
    src_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ZERO
  };

  private readonly ScenePipelines _airFocusedScene;
  private readonly ScenePipelines _airScene;

  private readonly GpuDevice _device;
  private readonly string _directory;
  private readonly ScenePipelines _focusedScene;

  /// <summary>By whether they have the blur, and then the air. Most games have no liquid, so they are created when needed.</summary>
  private readonly LiquidPipelines?[] _liquids = new LiquidPipelines?[4];

  private readonly ScenePipelines _scene;
  private readonly FinalPipelines? _window;
  private FinalPipelines? _image;

  /// <summary>
  ///   Creates only what ends a frame in the window, which has the overlay. The <see cref="Plan" /> creates the others.
  /// </summary>
  internal GpuPipelines(GpuDevice device, string directory) {
    _device = device;
    _directory = directory;
    _scene = new ScenePipelines(this, false, false);
    _focusedScene = new ScenePipelines(this, true, false);
    _airScene = new ScenePipelines(this, false, true);
    _airFocusedScene = new ScenePipelines(this, true, true);
    Plan = new SetupPlan([
      .. _scene.GetSteps(), .. _focusedScene.GetSteps(), .. _airScene.GetSteps(), .. _airFocusedScene.GetSteps(),
      .. GetDepthSteps(), .. GetImageSteps(), .. GetFocusSteps(),
      () => _image = new FinalPipelines(this, FrameCapture.FORMAT)
    ], () => Stopwatch.GetElapsedTime(0));
    _window = new FinalPipelines(this, SDL3.SDL_GetGPUSwapchainTextureFormat(device.Handle, device.Window));
  }

  /// <summary>Creates what does not exist yet. Nothing but the overlay of the window can be drawn before its end.</summary>
  internal SetupPlan Plan { get; }

  internal SDL_GPUGraphicsPipeline* Depth { get; private set; }

  /// <summary>Finds the light of the air.</summary>
  internal SDL_GPUComputePipeline* AirGrid { get; private set; }

  /// <summary>Same as <see cref="AirGrid" />, with the patches of air.</summary>
  internal SDL_GPUComputePipeline* PatchedAirGrid { get; private set; }

  /// <summary>Same as <see cref="Depth" />, leaving out a part of the texels of the shadow map.</summary>
  internal SDL_GPUGraphicsPipeline* ThinShadow { get; private set; }

  /// <summary>Same as <see cref="Depth" />, leaving out a part of the pixels that the occlusion reads.</summary>
  internal SDL_GPUGraphicsPipeline* ThinOcclusion { get; private set; }

  /// <summary>Same as <see cref="ThinShadow" />, for meshes with a mask, opaque ones included.</summary>
  internal SDL_GPUGraphicsPipeline* MaskedShadow { get; private set; }

  /// <summary>Same as <see cref="ThinOcclusion" />, for meshes with a mask, opaque ones included.</summary>
  internal SDL_GPUGraphicsPipeline* MaskedOcclusion { get; private set; }

  /// <summary>Writes the masks to the shadow map, leaving out a part of the ones that vanish.</summary>
  internal SDL_GPUGraphicsPipeline* CardShadow { get; private set; }

  /// <summary>Writes the masks to what the occlusion reads, leaving out a part of the ones that vanish.</summary>
  internal SDL_GPUGraphicsPipeline* CardOcclusion { get; private set; }

  internal SDL_GPUGraphicsPipeline* Occlusion { get; private set; }
  internal SDL_GPUGraphicsPipeline* OcclusionBlur { get; private set; }

  /// <summary>Divides the scene into what is closer than the focus and what is farther, with half of the size.</summary>
  internal SDL_GPUGraphicsPipeline* Reduce { get; private set; }

  /// <summary>Finds how far what is closer is blurred in each part of the image.</summary>
  internal SDL_GPUGraphicsPipeline* Parts { get; private set; }

  /// <summary>Takes what <see cref="Parts" /> found to the parts around.</summary>
  internal SDL_GPUGraphicsPipeline* Reach { get; private set; }

  /// <summary>Blurs the two layers.</summary>
  internal SDL_GPUGraphicsPipeline* Disc { get; private set; }

  /// <summary>Hides the points that <see cref="Disc" /> leaves.</summary>
  internal SDL_GPUGraphicsPipeline* Fill { get; private set; }

  /// <summary>Puts the blurred layers behind and in front of what is sharp.</summary>
  internal SDL_GPUGraphicsPipeline* Focus { get; private set; }

  /// <summary>Separates what is transparent and blurred from what is opaque, with half of the size.</summary>
  internal SDL_GPUGraphicsPipeline* LayeredReduce { get; private set; }

  /// <summary>Same as <see cref="Parts" />, for what is transparent, and for each side of the focus.</summary>
  internal SDL_GPUGraphicsPipeline* LayeredParts { get; private set; }

  /// <summary>Takes what <see cref="LayeredParts" /> found to the parts around.</summary>
  internal SDL_GPUGraphicsPipeline* LayeredReach { get; private set; }

  /// <summary>Blurs what is transparent, to each side of the focus.</summary>
  internal SDL_GPUGraphicsPipeline* LayeredDisc { get; private set; }

  /// <summary>Hides the points that <see cref="LayeredDisc" /> leaves.</summary>
  internal SDL_GPUGraphicsPipeline* LayeredFill { get; private set; }

  /// <summary>Same as <see cref="Focus" />, with what is transparent in its place among what is opaque.</summary>
  internal SDL_GPUGraphicsPipeline* LayeredFocus { get; private set; }

  /// <summary>Same as <see cref="Disc" />, with the shape of a polygon.</summary>
  internal SDL_GPUGraphicsPipeline* PolygonDisc { get; private set; }

  /// <summary>Same as <see cref="Fill" />, with the shape of a polygon.</summary>
  internal SDL_GPUGraphicsPipeline* PolygonFill { get; private set; }

  /// <summary>Same as <see cref="LayeredDisc" />, with the shape of a polygon.</summary>
  internal SDL_GPUGraphicsPipeline* PolygonLayeredDisc { get; private set; }

  /// <summary>Same as <see cref="LayeredFill" />, with the shape of a polygon.</summary>
  internal SDL_GPUGraphicsPipeline* PolygonLayeredFill { get; private set; }

  internal SDL_GPUGraphicsPipeline* Bright { get; private set; }
  internal SDL_GPUGraphicsPipeline* BloomBlur { get; private set; }

  public void Dispose() {
    Release(Depth);
    _scene.Dispose();
    _focusedScene.Dispose();
    _airScene.Dispose();
    _airFocusedScene.Dispose();
    foreach (var liquids in _liquids) liquids?.Dispose();

    Array.Clear(_liquids);
    _window?.Dispose();
    _image?.Dispose();
    if (AirGrid is not null) { SDL3.SDL_ReleaseGPUComputePipeline(_device.Handle, AirGrid); }

    if (PatchedAirGrid is not null) { SDL3.SDL_ReleaseGPUComputePipeline(_device.Handle, PatchedAirGrid); }

    AirGrid = PatchedAirGrid = null;
    ReleaseMasks();
    Release(Occlusion);
    Release(OcclusionBlur);
    Release(Bright);
    Release(BloomBlur);
    Release(Reduce);
    Release(Parts);
    Release(Reach);
    Release(Disc);
    Release(Fill);
    Release(Focus);
    Release(LayeredReduce);
    Release(LayeredParts);
    Release(LayeredReach);
    Release(LayeredDisc);
    Release(LayeredFill);
    Release(LayeredFocus);
    Release(PolygonDisc);
    Release(PolygonFill);
    Release(PolygonLayeredDisc);
    Release(PolygonLayeredFill);
    Depth = Occlusion = OcclusionBlur = Bright = BloomBlur = null;
    Reduce = Parts = Reach = Disc = Fill = Focus = null;
    LayeredReduce = LayeredParts = LayeredReach = LayeredDisc = LayeredFill = LayeredFocus = null;
    PolygonDisc = PolygonFill = PolygonLayeredDisc = PolygonLayeredFill = null;
  }

  /// <summary>What is only a depth, and what finds the light of the air.</summary>
  private Action[] GetDepthSteps()
    => [
      () => Depth = CreateGeometry("Depth.vert", "VSDepth\0"u8, "Depth.frag", "PSDepth\0"u8, GeometryKind.Depth),
      () => ThinShadow = CreateGeometry("Thin.vert", "VSThin\0"u8, "ThinShadow.frag", "PSThinShadow\0"u8,
        GeometryKind.Depth),
      () => ThinOcclusion = CreateGeometry("Thin.vert", "VSThin\0"u8, "ThinOcclusion.frag", "PSThinOcclusion\0"u8,
        GeometryKind.Depth),
      () => MaskedShadow = CreateGeometry("Masked.vert", "VSThin\0"u8, "MaskedShadow.frag", "PSThinShadow\0"u8,
        GeometryKind.Depth, hasImage: true),
      () => MaskedOcclusion = CreateGeometry("Masked.vert", "VSThin\0"u8, "MaskedOcclusion.frag", "PSThinOcclusion\0"u8,
        GeometryKind.Depth, hasImage: true),
      () => CardShadow = CreateCard("CardShadow.vert", "VSShadow\0"u8, "CardShadow.frag", "PSShadow\0"u8,
        CardKind.Depth),
      () => CardOcclusion = CreateCard("CardOcclusion.vert", "VSOcclusion\0"u8, "CardOcclusion.frag", "PSOcclusion\0"u8,
        CardKind.Depth),
      () => AirGrid = ShaderLoader.LoadCompute(_device, Path.Combine(_directory, "AirGrid.comp.dxil"), "CSMain\0"u8, 1,
        2, 1),
      () => PatchedAirGrid = ShaderLoader.LoadCompute(_device, Path.Combine(_directory, "PatchedAirGrid.comp.dxil"),
        "CSMain\0"u8, 1, 2, 2)
    ];

  /// <summary>The ambient occlusion and the glow.</summary>
  private Action[] GetImageSteps()
    => [
      () => Occlusion = CreateFullscreen("Occlusion.frag", "PSOcclusion\0"u8, 1, OCCLUSION_FORMAT),
      () => OcclusionBlur = CreateFullscreen("Blur.frag", "PSBlur\0"u8, 1, OCCLUSION_FORMAT),
      () => Bright = CreateFullscreen("Bright.frag", "PSBright\0"u8, 1, COLOR_FORMAT),
      () => BloomBlur = CreateFullscreen("Blur.frag", "PSBlur\0"u8, 1, COLOR_FORMAT)
    ];

  /// <summary>The depth of field.</summary>
  private Action[] GetFocusSteps()
    => [
      () => Reduce = CreateFullscreen("Reduce.frag", "PSReduce\0"u8, 2, COLOR_FORMAT, 2),
      () => Parts = CreateFullscreen("Reach.frag", "PSReach\0"u8, 1, BLUR_FORMAT),
      () => Reach = CreateFullscreen("Spread.frag", "PSSpread\0"u8, 1, BLUR_FORMAT),
      () => Disc = CreateFullscreen("Disc.frag", "PSDisc\0"u8, 3, COLOR_FORMAT, 2),
      () => Fill = CreateFullscreen("Fill.frag", "PSFill\0"u8, 3, COLOR_FORMAT, 2),
      () => Focus = CreateFullscreen("Focus.frag", "PSFocus\0"u8, 4, COLOR_FORMAT),
      () => LayeredReduce = CreateFullscreen("LayeredReduce.frag", "PSLayeredReduce\0"u8, 9, COLOR_FORMAT, 2),
      () => LayeredParts = CreateFullscreen("LayeredReach.frag", "PSLayeredReach\0"u8, 9, BLUR_FORMAT),
      () => LayeredReach = CreateFullscreen("LayeredSpread.frag", "PSLayeredSpread\0"u8, 9, BLUR_FORMAT),
      () => LayeredDisc = CreateFullscreen("LayeredDisc.frag", "PSLayeredDisc\0"u8, 9, COLOR_FORMAT, 2),
      () => LayeredFill = CreateFullscreen("LayeredFill.frag", "PSLayeredFill\0"u8, 9, COLOR_FORMAT, 2),
      () => PolygonDisc = CreateFullscreen("PolygonDisc.frag", "PSDisc\0"u8, 3, COLOR_FORMAT, 2),
      () => PolygonFill = CreateFullscreen("PolygonFill.frag", "PSFill\0"u8, 3, COLOR_FORMAT, 2),
      () => PolygonLayeredDisc = CreateFullscreen("PolygonLayeredDisc.frag", "PSLayeredDisc\0"u8, 9, COLOR_FORMAT, 2),
      () => PolygonLayeredFill = CreateFullscreen("PolygonLayeredFill.frag", "PSLayeredFill\0"u8, 9, COLOR_FORMAT, 2),
      () => LayeredFocus = CreateFullscreen("LayeredFocus.frag", "PSLayeredFocus\0"u8, 9, COLOR_FORMAT)
    ];

  /// <summary>Returns what draws the scene of a frame.</summary>
  /// <param name="hasBlur">Whether it also writes how much each pixel is blurred.</param>
  /// <param name="hasAir">Whether it puts the air in front of everything.</param>
  internal ScenePipelines GetScene(bool hasBlur, bool hasAir)
    => (hasBlur, hasAir) switch {
      (false, false) => _scene,
      (true, false) => _focusedScene,
      (false, true) => _airScene,
      (true, true) => _airFocusedScene
    };

  /// <summary>Returns what draws the liquids of a frame, which the first call creates.</summary>
  /// <param name="hasBlur">Whether it also writes how much each pixel is blurred.</param>
  /// <param name="hasAir">Whether it puts the air in front of everything.</param>
  internal LiquidPipelines GetLiquids(bool hasBlur, bool hasAir)
    => _liquids[(hasBlur ? 1 : 0) + (hasAir ? 2 : 0)] ??= new LiquidPipelines(this, hasBlur, hasAir);

  /// <summary>Returns what ends a frame.</summary>
  /// <param name="isImage">Whether the target has the format of a capture, which a scene to stretch also has.</param>
  internal FinalPipelines GetFinal(bool isImage)
    => isImage ? _image! : _window!;

  internal void Release(SDL_GPUGraphicsPipeline* pipeline) {
    if (pipeline is not null) { SDL3.SDL_ReleaseGPUGraphicsPipeline(_device.Handle, pipeline); }
  }

  /// <summary>
  ///   Pipeline for instanced meshes. Only <see cref="GeometryKind.Depth" /> has no multisampling. With
  ///   <paramref name="hasImage" />, it is for the ones that show an image.
  /// </summary>
  internal SDL_GPUGraphicsPipeline* CreateGeometry(string vertex, ReadOnlySpan<byte> vertexEntry, string fragment,
    ReadOnlySpan<byte> fragmentEntry, GeometryKind kind, bool hasBlur = false, bool hasAir = false,
    bool hasImage = false) {
    var isLiquid = kind is GeometryKind.Liquid;
    var isLit = isLiquid || kind is GeometryKind.Opaque or GeometryKind.Transparent;
    var hasColor = kind is not GeometryKind.Depth;
    var buffers = stackalloc SDL_GPUVertexBufferDescription[2];
    var attributes = stackalloc SDL_GPUVertexAttribute[9];
    DescribeMesh(buffers, attributes);
    var targets = stackalloc SDL_GPUColorTargetDescription[2];
    DescribeScene(targets, kind switch {
      GeometryKind.Transparent => hasBlur ? _layered : _premultiplied,
      // A mask of zero, so that the color stays as it is.
      GeometryKind.TransparentDepth or GeometryKind.LiquidDepth => new SDL_GPUColorTargetBlendState {
        enable_color_write_mask = true
      },
      // Its blur has an alpha of one, so it takes the place of the one that is behind.
      GeometryKind.Liquid => _premultiplied,
      var _ => default
    }, hasBlur && kind is GeometryKind.Transparent or GeometryKind.TransparentDepth);
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      vertex_input_state = new SDL_GPUVertexInputState {
        vertex_buffer_descriptions = buffers, num_vertex_buffers = 2, vertex_attributes = attributes,
        num_vertex_attributes = hasImage || isLiquid || kind is GeometryKind.LiquidDepth ? 9u : 8
      },
      rasterizer_state = new SDL_GPURasterizerState {
        cull_mode = SDL_GPUCullMode.SDL_GPU_CULLMODE_BACK,
        front_face = SDL_GPUFrontFace.SDL_GPU_FRONTFACE_COUNTER_CLOCKWISE, enable_depth_clip = true,
        // A little in front of its own depth, which is already there. It also writes this one, so another surface with
        // the same depth is not drawn over it.
        enable_depth_bias = isLiquid, depth_bias_constant_factor = isLiquid ? -4 : 0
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
        color_target_descriptions = targets, num_color_targets = CountTargets(hasColor, hasBlur),
        has_depth_stencil_target = true,
        depth_stencil_format = DEPTH_FORMAT
      }
    };
    // A liquid reads a depth before its image, and has values of its own.
    if (isLiquid) {
      return Create(info, vertex, vertexEntry, 1, fragment, fragmentEntry, hasAir ? 3u : 2, hasAir ? 5u : 4, 2);
    }

    // In the pass of the scene, the image comes after what lights it, even for a shader that only reads the image.
    var samplers = isLit || hasImage && hasColor ? hasAir ? 3u : 2 : 0;
    return Create(info, vertex, vertexEntry, hasImage ? 2u : 1, fragment, fragmentEntry, isLit ? hasAir ? 2u : 1 : 0,
      hasImage ? samplers + 1 : samplers, isLit ? 2u : 0);
  }

  /// <summary>Describes the vertices of a mesh, and then the ones of its instances. The last attribute is of the image.</summary>
  private static void DescribeMesh(SDL_GPUVertexBufferDescription* buffers, SDL_GPUVertexAttribute* attributes) {
    buffers[0] = new SDL_GPUVertexBufferDescription {
      slot = 0, pitch = (uint)sizeof(MeshVertex), input_rate = SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_VERTEX
    };
    buffers[1] = new SDL_GPUVertexBufferDescription {
      slot = 1, pitch = (uint)sizeof(MeshInstance), input_rate = SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_INSTANCE
    };
    const SDL_GPUVertexElementFormat FLOAT3 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT3;
    const SDL_GPUVertexElementFormat FLOAT4 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT4;
    attributes[0] = new SDL_GPUVertexAttribute { location = 0, buffer_slot = 0, format = FLOAT3, offset = 0 };
    attributes[1] = new SDL_GPUVertexAttribute { location = 1, buffer_slot = 0, format = FLOAT3, offset = 12 };
    attributes[2] = new SDL_GPUVertexAttribute { location = 2, buffer_slot = 0, format = FLOAT4, offset = 24 };
    for (var row = 0u; row < 5; row++)
      attributes[3 + row] = new SDL_GPUVertexAttribute {
        location = 3 + row, buffer_slot = 1, format = FLOAT4, offset = row * 16
      };

    attributes[8] = new SDL_GPUVertexAttribute {
      location = 8, buffer_slot = 0, format = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT2, offset = 40
    };
  }

  /// <summary>Releases the ones that leave out a part of what is only a depth.</summary>
  private void ReleaseMasks() {
    Release(ThinShadow);
    Release(ThinOcclusion);
    Release(MaskedShadow);
    Release(MaskedOcclusion);
    Release(CardShadow);
    Release(CardOcclusion);
    ThinShadow = ThinOcclusion = MaskedShadow = MaskedOcclusion = CardShadow = CardOcclusion = null;
  }

  /// <summary>Pipeline for instanced rectangles in the scene. All of them share it, whatever they blend.</summary>
  internal SDL_GPUGraphicsPipeline* CreateBillboard(string vertex, ReadOnlySpan<byte> vertexEntry, string fragment,
    ReadOnlySpan<byte> fragmentEntry, bool hasBlur, bool hasAir) {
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

    var targets = stackalloc SDL_GPUColorTargetDescription[2];
    DescribeScene(targets, hasBlur ? _layered : _premultiplied, hasBlur);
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
        color_target_descriptions = targets, num_color_targets = CountTargets(true, hasBlur),
        has_depth_stencil_target = true,
        depth_stencil_format = DEPTH_FORMAT
      }
    };
    // The air has the same place in every shader, after what only the others read.
    return Create(info, vertex, vertexEntry, 1, fragment, fragmentEntry, hasAir ? 2u : 0, hasAir ? 3u : 1);
  }

  /// <summary>Pipeline for instanced <see cref="CardData" />, which are seen from both sides.</summary>
  internal SDL_GPUGraphicsPipeline* CreateCard(string vertex, ReadOnlySpan<byte> vertexEntry, string fragment,
    ReadOnlySpan<byte> fragmentEntry, CardKind kind, bool hasBlur = false, bool hasAir = false) {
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

    var targets = stackalloc SDL_GPUColorTargetDescription[2];
    var isLayer = hasBlur && kind is CardKind.Blended;
    DescribeScene(targets, isLayer ? _layered : kind is CardKind.Blended ? _premultiplied : default, isLayer);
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
        color_target_descriptions = targets, num_color_targets = CountTargets(hasColor, hasBlur),
        has_depth_stencil_target = true,
        depth_stencil_format = DEPTH_FORMAT
      }
    };
    return Create(info, vertex, vertexEntry, 1, fragment, fragmentEntry, hasColor ? hasAir ? 2u : 1 : 0,
      hasColor ? hasAir ? 4u : 3 : 1, hasColor ? 2u : 0);
  }

  /// <summary>Pipeline that puts the air in front of what has nothing drawn. It does not change how much it is blurred.</summary>
  internal SDL_GPUGraphicsPipeline* CreateBackground(bool hasBlur) {
    var targets = stackalloc SDL_GPUColorTargetDescription[2];
    DescribeScene(targets, new SDL_GPUColorTargetBlendState { enable_color_write_mask = true }, false);
    // The shader gives the light of the air, and in the alpha how much of the color behind it stays.
    targets[0].blend_state = _premultiplied with {
      dst_color_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_SRC_ALPHA,
      src_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ZERO,
      dst_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE
    };
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      rasterizer_state = new SDL_GPURasterizerState { enable_depth_clip = true },
      multisample_state = new SDL_GPUMultisampleState { sample_count = SAMPLES },
      depth_stencil_state = new SDL_GPUDepthStencilState {
        enable_depth_test = true, compare_op = SDL_GPUCompareOp.SDL_GPU_COMPAREOP_LESS_OR_EQUAL
      },
      target_info = new SDL_GPUGraphicsPipelineTargetInfo {
        color_target_descriptions = targets, num_color_targets = CountTargets(true, hasBlur),
        has_depth_stencil_target = true, depth_stencil_format = DEPTH_FORMAT
      }
    };
    return Create(info, "AirBackground.vert", "VSMain\0"u8, 0, "AirBackground.frag", "PSMain\0"u8, 2, 3);
  }

  /// <summary>Describes the color of the scene and the blur, which are mixed with what is behind in the same way.</summary>
  private static void DescribeScene(SDL_GPUColorTargetDescription* targets, SDL_GPUColorTargetBlendState blend,
    bool isLayer) {
    targets[0] = new SDL_GPUColorTargetDescription { format = COLOR_FORMAT, blend_state = blend };
    targets[1] = new SDL_GPUColorTargetDescription {
      format = isLayer ? LAYER_FORMAT : BLUR_FORMAT, blend_state = blend
    };
  }

  private static uint CountTargets(bool hasColor, bool hasBlur)
    => !hasColor ? 0u : hasBlur ? 2u : 1;

  /// <summary>Pipeline that covers one or two targets with one triangle and reads the given number of textures.</summary>
  internal SDL_GPUGraphicsPipeline* CreateFullscreen(string fragment, ReadOnlySpan<byte> entry, uint samplers,
    SDL_GPUTextureFormat format, uint count = 1) {
    var targets = stackalloc SDL_GPUColorTargetDescription[2];
    targets[0] = targets[1] = new SDL_GPUColorTargetDescription { format = format };
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      rasterizer_state = new SDL_GPURasterizerState { enable_depth_clip = true },
      target_info = new SDL_GPUGraphicsPipelineTargetInfo {
        color_target_descriptions = targets, num_color_targets = count
      }
    };
    return Create(info, "Post.vert", "VSMain\0"u8, 0, fragment, entry, 1, samplers);
  }

  /// <summary>Pipeline that blends instanced rectangles over the target.</summary>
  internal SDL_GPUGraphicsPipeline* CreateOverlay(SDL_GPUTextureFormat format, bool hasCuts) {
    var buffer = new SDL_GPUVertexBufferDescription {
      slot = 0, pitch = (uint)sizeof(OverlayQuad), input_rate = SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_INSTANCE
    };
    const uint GROUPS = 9; // Of four values each.
    var attributes = stackalloc SDL_GPUVertexAttribute[(int)GROUPS];
    for (var index = 0u; index < GROUPS; index++)
      attributes[index] = new SDL_GPUVertexAttribute {
        location = index, buffer_slot = 0, offset = index * 16,
        format = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT4
      };

    var target = new SDL_GPUColorTargetDescription {
      format = format, blend_state = _premultiplied
    };
    var info = new SDL_GPUGraphicsPipelineCreateInfo {
      vertex_input_state = new SDL_GPUVertexInputState {
        vertex_buffer_descriptions = &buffer, num_vertex_buffers = 1, vertex_attributes = attributes,
        num_vertex_attributes = GROUPS
      },
      rasterizer_state = new SDL_GPURasterizerState { enable_depth_clip = true },
      target_info = new SDL_GPUGraphicsPipelineTargetInfo {
        color_target_descriptions = &target, num_color_targets = 1
      }
    };
    return hasCuts
      ? Create(info, "Overlay.vert", "VSMain\0"u8, 1, "CutOverlay.frag", "PSCut\0"u8, 0, 1, 1)
      : Create(info, "Overlay.vert", "VSMain\0"u8, 1, "Overlay.frag", "PSMain\0"u8, 0, 1);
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
