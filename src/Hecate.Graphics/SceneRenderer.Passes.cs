// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Hecate.Assets;
using Hecate.Platform;
using SDL;

namespace Hecate.Graphics;

public sealed unsafe partial class SceneRenderer {
  private void Record(SDL_GPUCommandBuffer* command, RenderFrame frame, SDL_GPUTexture* target, uint width, uint height,
    bool isCapture) {
    var start = Stopwatch.GetTimestamp();
    var area = SceneArea.Create(frame.Resolution, width, height);
    var projection = area.Adjust(frame.Projection);
    var post = PostUniforms.Create(frame, projection);
    _device.Statistics = default;
    _instances.Upload(command, frame);
    _liquids.Upload(command, frame);
    var used = OptionalTextures.Create(frame, area, !_instances.List.Transparent.IsEmpty,
      _liquids.List.IsClear && _instances.List.HasThin);
    if (used.Air) { _airShape = AirShape.Create(frame.Projection, width, height); }

    // What was prepared exists even when the frame does not use it, and only what it uses is drawn.
    CreateTextures(area, used | _prepared, _airShape.GetSize(width, height));
    _billboards.Upload(command, frame, _instances.List);
    _lights.Upload(command, frame);
    _overlay.Upload(command, frame);
    // With the projection of the frame, so that the shadows are the same at any resolution.
    var shadow = ShadowArea.Create(frame.View, frame.Projection, frame.SunDirection,
      _meshes.GetBounds(frame).Union(_instances.List.CardBounds).Union(_liquids.List.Bounds),
      _meshes.GetCasterBounds(frame), SHADOW_SIZE);
    _cards.Upload(command, frame, _instances.List, shadow);
    var camera = new CameraUniforms {
      ViewProjection = frame.View * projection, LightViewProjection = shadow.ViewProjection,
      Right = new Vector4(frame.View.M11, frame.View.M21, frame.View.M31, 0),
      Up = new Vector4(frame.View.M12, frame.View.M22, frame.View.M32, 0), Fog = FogUniforms.Create(frame),
      Focus = FocusUniforms.Create(frame)
    };
    var lighting = LightingUniforms.Create(frame, area.Width, area.Height, SHADOW_SIZE, shadow, _lights.Grid);
    DrawDepth(command, _shadow, shadow.ViewProjection, _pipelines!.ThinShadow, _pipelines.MaskedShadow,
      _pipelines.CardShadow, _instances.List.HasCardShadows, _instances.List.Casters);
    if (frame.AmbientOcclusion.IsEnabled) { DrawOcclusion(command, camera.ViewProjection, post, area); }

    DrawSolidDepth(command, camera.ViewProjection, used.Solid, frame);

    if (frame.HasAir) { FillAir(command, frame, area, shadow); }

    DrawScene(command, frame, camera, lighting, used);
    var scene = _targets.Resolved;
    if (frame.DepthOfField.IsEnabled) {
      DrawDepthOfField(command, frame.DepthOfField.Shape, used.Layer);
      scene = _focus.Focused;
    }

    if (frame.Bloom.IsEnabled) { DrawBloom(command, post, scene, area.Scale); }

    var final = _pipelines.GetFinal(isCapture);
    // A scene to stretch has the format of a capture.
    DrawComposite(command, frame, area.IsStretched ? _targets.Finished : target, post, scene,
      area.IsStretched ? _pipelines.GetFinal(true) : final);
    if (area.IsStretched) {
      post.Texel = new Vector4(area.Shown, 0, 0);
      DrawFullscreen(command, final.Stretch, target, post,
        _targets.Finished, frame.Resolution.Filter is ImageFilter.Nearest ? _nearest : _linear);
    }

    _overlay.Draw(command, _overlay.HasCuts ? final.CutOverlay : final.Overlay, target, _linear, width, height);
    _device.Statistics.Recording = Stopwatch.GetElapsedTime(start);
    Statistics = _device.Statistics;
    _used = used;
  }

  /// <summary>Draws only the overlay, over black.</summary>
  private void RecordOverlay(SDL_GPUCommandBuffer* command, RenderFrame frame, SDL_GPUTexture* target, uint width,
    uint height) {
    _device.Statistics = default;
    _overlay.Upload(command, frame);
    var color = new SDL_GPUColorTargetInfo {
      texture = target, clear_color = new SDL_FColor { a = 1 }, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR,
      store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE
    };
    SDL3.SDL_EndGPURenderPass(BeginPass(command, &color, null, 1));
    var final = _pipelines!.GetFinal(false);
    _overlay.Draw(command, _overlay.HasCuts ? final.CutOverlay : final.Overlay, target, _linear, width, height);
  }

  /// <summary>
  ///   Writes only the depth of the scene, seen through the given matrix. The pipelines are for instances that are
  ///   transparent, of which they leave out a part, for meshes with a mask, and for cards. Without the first one, only what
  ///   is solid is there. What only casts shadows is left out, unless it is given.
  /// </summary>
  private void DrawDepth(SDL_GPUCommandBuffer* command, SDL_GPUTexture* target, Matrix4x4 viewProjection,
    SDL_GPUGraphicsPipeline* thin, SDL_GPUGraphicsPipeline* masked, SDL_GPUGraphicsPipeline* card, bool hasCards,
    ReadOnlySpan<InstanceRange> casters = default) {
    var camera = new CameraUniforms { ViewProjection = viewProjection };
    var depth = ClearedDepth(target, SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE);
    SDL3.SDL_PushGPUVertexUniformData(command, 0, (nint)(&camera), (uint)sizeof(CameraUniforms));
    var pass = BeginPass(command, null, &depth, 0);
    try {
      BindPipeline(pass, _pipelines!.Depth);
      DrawSolid(pass, _instances.List.Opaque);
      DrawSolid(pass, casters);
      if (thin is not null &&
          !_instances.List.TransparentRuns.IsEmpty) {
        BindPipeline(pass, thin);
        DrawSolid(pass, _instances.List.TransparentRuns);
      }

      var isBound = false;
      DrawTextured(command, pass, masked, 0, _instances.List.Opaque, true, ref isBound);
      DrawTextured(command, pass, masked, 0, casters, true, ref isBound);
      if (thin is not null) {
        DrawTextured(command, pass, masked, 0, _instances.List.TransparentRuns, true, ref isBound);
      }

      if (hasCards) { DrawMasks(pass, card, thin is not null); }
    }
    finally { SDL3.SDL_EndGPURenderPass(pass); }
  }

  /// <summary>Finds the light of the air, and gives the shaders of the scene the place where to read it.</summary>
  private void FillAir(SDL_GPUCommandBuffer* command, RenderFrame frame, in SceneArea area, in ShadowArea shadow) {
    var grid = AirGrid.Create(frame.View, frame.Projection);
    var uniforms = AirLightUniforms.Create(frame, area, grid, shadow, _lights.Grid);
    var hasPatches = frame.HasAirPatches;
    if (hasPatches) {
      var patches = AirPatchUniforms.Create(frame);
      SDL3.SDL_PushGPUComputeUniformData(command, 1, (nint)(&patches), (uint)sizeof(AirPatchUniforms));
    }

    _air.Fill(command, hasPatches ? _pipelines!.PatchedAirGrid : _pipelines!.AirGrid, uniforms, _shadow, _shadowSampler,
      _lights);
    SDL3.SDL_PushGPUFragmentUniformData(command, 1, (nint)(&uniforms.Place), (uint)sizeof(AirUniforms));
  }

  /// <param name="command">Where to record it.</param>
  /// <param name="frame">What to draw.</param>
  /// <param name="camera">Values for the vertex shaders.</param>
  /// <param name="lighting">Values for the fragment shaders.</param>
  /// <param name="used">Textures of the frame. What is transparent is blurred apart when it has the ones for it.</param>
  private void DrawScene(SDL_GPUCommandBuffer* command, RenderFrame frame, CameraUniforms camera,
    LightingUniforms lighting, in OptionalTextures used) {
    var hasLayer = used.Layer;
    // An effect that is off has a texture in the place of its result, which would be the one of an older frame.
    var occlusion = frame.AmbientOcclusion.IsEnabled ? _targets.Occlusion : _noOcclusion;
    var background = frame.Fog.CoverBackground(_background, frame.Projection);
    var hasBlur = frame.DepthOfField.IsEnabled;
    var blur = frame.DepthOfField.GetBlur(Fog.GetFarthestDepth(frame.Projection));
    var pipelines = _pipelines!.GetScene(hasBlur, frame.HasAir);
    var colors = stackalloc SDL_GPUColorTargetInfo[2];
    colors[0] = new SDL_GPUColorTargetInfo {
      texture = _targets.Color, resolve_texture = _targets.Resolved,
      clear_color = new SDL_FColor { r = background.X, g = background.Y, b = background.Z, a = 1 },
      load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR,
      store_op = hasLayer
        ? SDL_GPUStoreOp.SDL_GPU_STOREOP_RESOLVE_AND_STORE
        : SDL_GPUStoreOp.SDL_GPU_STOREOP_RESOLVE
    };
    colors[1] = new SDL_GPUColorTargetInfo {
      texture = _focus.SampledBlur, resolve_texture = _focus.Blur,
      clear_color = new SDL_FColor { r = blur.X, g = blur.Y },
      load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR, store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_RESOLVE
    };
    var depth = ClearedDepth(_targets.Depth, hasLayer
      ? SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE
      : SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE);
    SDL3.SDL_PushGPUVertexUniformData(command, 0, (nint)(&camera), (uint)sizeof(CameraUniforms));
    SDL3.SDL_PushGPUFragmentUniformData(command, 0, (nint)(&lighting), (uint)sizeof(LightingUniforms));
    var pass = BeginPass(command, colors, &depth, hasBlur ? 2u : 1);
    try {
      BindPipeline(pass, pipelines.Opaque);
      BindLighting(pass, occlusion);
      if (frame.HasAir) { BindAir(pass); }

      foreach (var range in _instances.List.Opaque)
        if (_meshes[range.Mesh].Surface.Image is null) { DrawInstances(pass, range); }

      var isBound = false;
      DrawTextured(command, pass, pipelines.TexturedOpaque, pipelines.ImageSlot, _instances.List.Opaque, false,
        ref isBound);
      DrawSolidCards(pass, pipelines);
      if (frame.HasAir) { DrawBackground(pass, pipelines); }

      DrawLiquids(command, pass, frame, camera.ViewProjection, used.Solid);
      if (!hasLayer) { DrawTransparent(command, pass, pipelines, occlusion, frame.Fog.IsEnabled); }
    }
    finally { SDL3.SDL_EndGPURenderPass(pass); }

    if (hasLayer) { DrawLayer(command, frame, pipelines, occlusion); }
  }

  /// <summary>
  ///   Draws what is transparent over the samples of what is opaque, as without depth of field, but to other textures. The
  ///   difference between both is what is blurred apart, and the edges keep their samples.
  /// </summary>
  private void DrawLayer(SDL_GPUCommandBuffer* command, RenderFrame frame, ScenePipelines pipelines,
    SDL_GPUTexture* occlusion) {
    var colors = stackalloc SDL_GPUColorTargetInfo[2];
    colors[0] = new SDL_GPUColorTargetInfo {
      texture = _targets.Color, resolve_texture = _layer.Joined, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_LOAD,
      store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_RESOLVE
    };
    colors[1] = new SDL_GPUColorTargetInfo {
      texture = _layer.SampledBlur, resolve_texture = _layer.Blur, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR,
      store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_RESOLVE
    };
    var depth = ClearedDepth(_targets.Depth, SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE) with {
      load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_LOAD
    };
    var pass = BeginPass(command, colors, &depth, 2);
    try {
      BindLighting(pass, occlusion);
      if (frame.HasAir) { BindAir(pass); }

      DrawTransparent(command, pass, pipelines, occlusion, frame.Fog.IsEnabled);
    }
    finally { SDL3.SDL_EndGPURenderPass(pass); }
  }

  /// <summary>Gives the meshes what they are lit with.</summary>
  private void BindLighting(SDL_GPURenderPass* pass, SDL_GPUTexture* occlusion) {
    var samplers = stackalloc SDL_GPUTextureSamplerBinding[2];
    samplers[0] = new SDL_GPUTextureSamplerBinding { texture = _shadow, sampler = _shadowSampler };
    samplers[1] = new SDL_GPUTextureSamplerBinding { texture = occlusion, sampler = _linear };
    SDL3.SDL_BindGPUFragmentSamplers(pass, 0, samplers, 2);
    _lights.Bind(pass);
  }

  /// <summary>Gives the air to every shader of the scene. Nothing else takes its place.</summary>
  private void BindAir(SDL_GPURenderPass* pass) {
    var air = new SDL_GPUTextureSamplerBinding { texture = _air.Handle, sampler = _linear };
    SDL3.SDL_BindGPUFragmentSamplers(pass, 2, &air, 1);
  }

  /// <summary>Puts the air in front of the background, which is only a color that the pass starts with.</summary>
  private void DrawBackground(SDL_GPURenderPass* pass, ScenePipelines pipelines) {
    BindPipeline(pass, pipelines.Background);
    SDL3.SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
    _device.Statistics.EffectDraws++;
  }

  private void DrawOcclusion(SDL_GPUCommandBuffer* command, Matrix4x4 viewProjection, PostUniforms post,
    in SceneArea area) {
    DrawDepth(command, _targets.SampledDepth, viewProjection, _pipelines!.ThinOcclusion,
      _pipelines.MaskedOcclusion, _pipelines.CardOcclusion, _instances.List.HasMasks);
    DrawFullscreen(command, _pipelines.Occlusion, _targets.Occlusion, post, _targets.SampledDepth, _nearest);
    Blur(command, _pipelines.OcclusionBlur, _targets.Occlusion, _targets.OcclusionScratch, post, area.Width,
      area.Height);
  }

  /// <param name="command">Where to record it.</param>
  /// <param name="post">Values of the effects.</param>
  /// <param name="scene">What glows.</param>
  /// <param name="scale">Pixels of the scene for each one of the window, so that the glow has the same width in it.</param>
  private void DrawBloom(SDL_GPUCommandBuffer* command, PostUniforms post, SDL_GPUTexture* scene, float scale) {
    DrawFullscreen(command, _pipelines!.Bright, _targets.Bloom, post, scene, _linear);
    for (var repeat = 0; repeat < 2; repeat++)
      Blur(command, _pipelines.BloomBlur, _targets.Bloom, _targets.BloomScratch, post, _targets.BloomWidth,
        _targets.BloomHeight, scale);
  }

  /// <summary>Joins the scene and its glow, and takes the colors to the ones of the screen.</summary>
  /// <param name="command">Where to record it.</param>
  /// <param name="frame">What to draw.</param>
  /// <param name="target">Where to draw it.</param>
  /// <param name="post">Values of the effects.</param>
  /// <param name="scene">What the glow is added to.</param>
  /// <param name="pipelines">The ones for the format of the target.</param>
  private void DrawComposite(SDL_GPUCommandBuffer* command, RenderFrame frame, SDL_GPUTexture* target,
    PostUniforms post, SDL_GPUTexture* scene, FinalPipelines pipelines) {
    var bloom = frame.Bloom.IsEnabled ? _targets.Bloom : _noBloom;
    if (frame.ColorLookup.IsEnabled) {
      var (first, second) = frame.ColorLookup.GetSeen();
      SDL3.SDL_PushGPUFragmentUniformData(command, 0, (nint)(&post), (uint)sizeof(PostUniforms));
      // The shader does not read the second place when it has no table of its own.
      DrawEffect(command, pipelines.TabledComposite, target,
        [Read(scene), Read(bloom), Read(_colorTables!.Get(first)), Read(_colorTables.Get(second ?? first))]);
      return;
    }

    DrawFullscreen(command, frame.ColorGrading.IsEnabled ? pipelines.GradedComposite : pipelines.Composite, target,
      post, scene, _linear, bloom);
  }

  /// <summary>Blurs what is out of focus, from the resolved scene to another texture of the same size.</summary>
  private void DrawDepthOfField(SDL_GPUCommandBuffer* command, BlurShape shape, bool hasLayer) {
    var pipelines = _pipelines!;
    if (!shape.IsDisc) {
      fixed (Vector4* points = _shapePoints.Get(shape)) {
        SDL3.SDL_PushGPUFragmentUniformData(command, 0, (nint)points, ShapePoints.SIZE);
      }
    }

    // Each layer goes to a texture of the bloom, which is only drawn later, and comes back.
    DrawEffect(command, pipelines.Reduce, _focus.Closer, [Read(_targets.Resolved), Read(_focus.Blur)],
      _focus.Farther);
    DrawEffect(command, pipelines.Parts, _focus.Parts, [Read(_focus.Closer)]);
    DrawEffect(command, pipelines.Reach, _focus.Reach, [Read(_focus.Parts)]);
    DrawEffect(command, shape.IsDisc ? pipelines.Disc : pipelines.PolygonDisc, _targets.Bloom,
      [Read(_focus.Closer), Read(_focus.Farther), Read(_focus.Reach)], _targets.BloomScratch);
    DrawEffect(command, shape.IsDisc ? pipelines.Fill : pipelines.PolygonFill, _focus.Closer,
      [Read(_targets.Bloom), Read(_targets.BloomScratch), Read(_focus.Reach)], _focus.Farther);
    if (hasLayer) { DrawLayeredFocus(command, pipelines, shape.IsDisc); }
    else {
      DrawEffect(command, pipelines.Focus, _focus.Focused,
        [Read(_targets.Resolved), Read(_focus.Blur), Read(_focus.Closer), Read(_focus.Farther)]);
    }
  }

  /// <summary>Blurs what is transparent, through the same textures, and puts it among what is opaque.</summary>
  private void DrawLayeredFocus(SDL_GPUCommandBuffer* command, GpuPipelines pipelines, bool isDisc) {
    Draw(pipelines.LayeredReduce, _targets.Bloom, _targets.BloomScratch, _layer.Closer, _layer.Farther, _focus.Reach);
    Draw(pipelines.LayeredParts, _focus.Parts, null, _targets.Bloom, _targets.BloomScratch, _focus.Reach);
    Draw(pipelines.LayeredReach, _focus.Reach, null, _targets.Bloom, _targets.BloomScratch, _focus.Parts);
    Draw(isDisc ? pipelines.LayeredDisc : pipelines.PolygonLayeredDisc, _layer.Closer, _layer.Farther, _targets.Bloom,
      _targets.BloomScratch, _focus.Reach);
    Draw(isDisc ? pipelines.LayeredFill : pipelines.PolygonLayeredFill, _targets.Bloom, _targets.BloomScratch,
      _layer.Closer, _layer.Farther, _focus.Reach);
    Draw(pipelines.LayeredFocus, _focus.Focused, null, _targets.Bloom, _targets.BloomScratch, _focus.Reach);

    // The shaders share a list of textures, although not all of them read every one.
    void Draw(SDL_GPUGraphicsPipeline* pipeline, SDL_GPUTexture* target, SDL_GPUTexture* second, SDL_GPUTexture* first,
      SDL_GPUTexture* other, SDL_GPUTexture* around) {
      DrawEffect(command, pipeline, target,
      [
        Read(_targets.Resolved), Read(_focus.Blur), Read(_focus.Closer), Read(_focus.Farther), Read(_layer.Joined),
        Read(_layer.Blur), Read(first), Read(other), Read(around)
      ], second);
    }
  }

  private SDL_GPUTextureSamplerBinding Read(SDL_GPUTexture* texture)
    => new() { texture = texture, sampler = _linear };

  /// <summary>
  ///   Blurs a texture horizontally into the scratch texture, then vertically back into itself. The step is in pixels.
  /// </summary>
  private void Blur(SDL_GPUCommandBuffer* command, SDL_GPUGraphicsPipeline* pipeline, SDL_GPUTexture* texture,
    SDL_GPUTexture* scratch, PostUniforms post, uint width, uint height, float step = 1) {
    post.Texel = new Vector4(step / width, step / height, 1, 0);
    DrawFullscreen(command, pipeline, scratch, post, texture, _linear);
    post.Texel = post.Texel with { Z = 0, W = 1 };
    DrawFullscreen(command, pipeline, texture, post, scratch, _linear);
  }

  /// <summary>
  ///   Draws what is transparent, from back to front. Each instance writes its depth before its color, so only its closest
  ///   surface appears. Billboards do not write theirs, so the ones that cross each other are all seen.
  /// </summary>
  private void DrawTransparent(SDL_GPUCommandBuffer* command, SDL_GPURenderPass* pass, ScenePipelines pipelines,
    SDL_GPUTexture* occlusion, bool hasFog) {
    var isAfterBillboards = false;
    var isAfterCards = false;
    foreach (var range in _instances.List.Transparent) {
      var isBillboard = range is { Mesh: null, IsCard: false };
      // The image of the billboards took the place of the shadow map.
      if (isAfterBillboards && !isBillboard) { BindLighting(pass, occlusion); }

      if (range.Mesh is { } id) {
        var mesh = Bind(pass, id);
        var hasImage = mesh.Surface.Image is not null;
        if (hasImage) { BindSurface(command, pass, pipelines.ImageSlot, mesh.Surface); }

        BindPipeline(pass, hasImage ? pipelines.TexturedDepth : pipelines.TransparentDepth);
        DrawMesh(pass, mesh, range.First, 1);
        BindPipeline(pass, hasImage ? pipelines.TexturedTransparent : pipelines.Transparent);
        DrawMesh(pass, mesh, range.First, 1);
      }
      else if (isBillboard) {
        if (!isAfterBillboards) { BindRectangles(pass, pipelines.GetBillboard(hasFog), _billboards.Handle); }

        DrawRectangles(pass, 0, range.Image, range.First, range.Count);
      }
      else {
        if (!isAfterCards) { BindRectangles(pass, pipelines.BlendedCard, _cards.Handle); }

        DrawRectangles(pass, pipelines.ImageSlot, range.Image, range.First, range.Count);
      }

      (isAfterBillboards, isAfterCards) = (isBillboard, range.IsCard);
    }
  }

  /// <summary>Draws the cards that hide what is behind them. The depth decides, so they come in any order.</summary>
  private void DrawSolidCards(SDL_GPURenderPass* pass, ScenePipelines pipelines) {
    if (_instances.List.SolidCards.IsEmpty) { return; }

    BindRectangles(pass, pipelines.Card, _cards.Handle);
    foreach (var range in _instances.List.SolidCards)
      DrawRectangles(pass, pipelines.ImageSlot, range.Image, range.First, range.Count);
  }

  /// <summary>Writes the depth of the masks of the cards. The shader leaves out what has no place in the pass.</summary>
  private void DrawMasks(SDL_GPURenderPass* pass, SDL_GPUGraphicsPipeline* pipeline, bool hasTransparent) {
    BindRectangles(pass, pipeline, _cards.Handle);
    foreach (var range in _instances.List.SolidCards) DrawRectangles(pass, 0, range.Image, range.First, range.Count);

    if (!hasTransparent) { return; }

    foreach (var range in _instances.List.Transparent)
      if (range.IsCard) { DrawRectangles(pass, 0, range.Image, range.First, range.Count); }
  }

  private void BindRectangles(SDL_GPURenderPass* pass, SDL_GPUGraphicsPipeline* pipeline, SDL_GPUBuffer* rectangles) {
    BindPipeline(pass, pipeline);
    var buffer = new SDL_GPUBufferBinding { buffer = rectangles };
    SDL3.SDL_BindGPUVertexBuffers(pass, 0, &buffer, 1);
  }

  /// <param name="pass">Pass to draw in.</param>
  /// <param name="slot">Where the shader reads the image.</param>
  /// <param name="id">Image that the rectangles share.</param>
  /// <param name="first">Place of the first one in the buffer.</param>
  /// <param name="count">How many there are.</param>
  private void DrawRectangles(SDL_GPURenderPass* pass, uint slot, ImageId? id, uint first, uint count) {
    var image = _images!.Get(id);
    var binding = new SDL_GPUTextureSamplerBinding {
      texture = image.Texture, sampler = image.Filter is ImageFilter.Nearest ? _nearest : _linear
    };
    SDL3.SDL_BindGPUFragmentSamplers(pass, slot, &binding, 1);
    SDL3.SDL_DrawGPUPrimitives(pass, 6, count, 0, first);
    _device.Statistics.ImageChanges++;
    _device.Statistics.BillboardDraws++;
  }

  /// <summary>Draws the meshes without a mask, for a pass with only the depth, which does not need their images.</summary>
  private void DrawSolid(SDL_GPURenderPass* pass, ReadOnlySpan<InstanceRange> ranges) {
    foreach (var range in ranges)
      if (!_meshes[range.Mesh].Surface.HasMask) { DrawInstances(pass, range); }
  }

  /// <summary>Draws the meshes with an image, or only the ones with a mask.</summary>
  /// <param name="command">Where the values of each mesh go.</param>
  /// <param name="pass">Pass to draw in.</param>
  /// <param name="pipeline">What draws them, which is only chosen when there is one.</param>
  /// <param name="slot">Where the shader reads the image.</param>
  /// <param name="ranges">Instances to draw, of any mesh.</param>
  /// <param name="onlyMasks">Whether to leave out what has no mask.</param>
  /// <param name="isBound">Whether the pipeline was already chosen.</param>
  private void DrawTextured(SDL_GPUCommandBuffer* command, SDL_GPURenderPass* pass, SDL_GPUGraphicsPipeline* pipeline,
    uint slot, ReadOnlySpan<InstanceRange> ranges, bool onlyMasks, ref bool isBound) {
    foreach (var range in ranges) {
      var surface = _meshes[range.Mesh].Surface;
      if (surface.Image is null ||
          onlyMasks && !surface.HasMask) { continue; }

      if (!isBound) { BindPipeline(pass, pipeline); }

      isBound = true;
      BindSurface(command, pass, slot, surface);
      DrawInstances(pass, range);
    }
  }

  /// <summary>Gives the shaders the image of a mesh, which repeats itself, and its mask.</summary>
  private void BindSurface(SDL_GPUCommandBuffer* command, SDL_GPURenderPass* pass, uint slot, in MeshSurface surface) {
    BindRepeated(pass, slot, surface.Image);
    var values = new Vector4(surface.Cutoff, 0, 0, 0);
    SDL3.SDL_PushGPUVertexUniformData(command, 1, (nint)(&values), (uint)sizeof(Vector4));
  }

  /// <summary>Gives the shaders an image that repeats itself, or white.</summary>
  private void BindRepeated(SDL_GPURenderPass* pass, uint slot, ImageId? id) {
    var image = _images!.Get(id);
    var binding = new SDL_GPUTextureSamplerBinding {
      texture = image.Texture, sampler = image.Filter is ImageFilter.Nearest ? _nearestRepeated : _linearRepeated
    };
    SDL3.SDL_BindGPUFragmentSamplers(pass, slot, &binding, 1);
    _device.Statistics.ImageChanges++;
  }

  private void DrawInstances(SDL_GPURenderPass* pass, in InstanceRange range)
    => DrawMesh(pass, Bind(pass, range.Mesh), range.First, range.Count);

  private void DrawMesh(SDL_GPURenderPass* pass, in GpuMesh mesh, uint first, uint count) {
    SDL3.SDL_DrawGPUIndexedPrimitives(pass, mesh.IndexCount, count, 0, 0, first);
    _device.Statistics.MeshDraws++;
  }

  private void BindPipeline(SDL_GPURenderPass* pass, SDL_GPUGraphicsPipeline* pipeline) {
    SDL3.SDL_BindGPUGraphicsPipeline(pass, pipeline);
    _device.Statistics.PipelineChanges++;
  }

  private GpuMesh Bind(SDL_GPURenderPass* pass, MeshId id)
    => Bind(pass, id, _instances.Handle);

  private GpuMesh Bind(SDL_GPURenderPass* pass, MeshId id, SDL_GPUBuffer* instances) {
    var mesh = _meshes[id];
    var vertices = stackalloc SDL_GPUBufferBinding[2];
    vertices[0] = new SDL_GPUBufferBinding { buffer = mesh.Vertices };
    vertices[1] = new SDL_GPUBufferBinding { buffer = instances };
    SDL3.SDL_BindGPUVertexBuffers(pass, 0, vertices, 2);
    var indices = new SDL_GPUBufferBinding { buffer = mesh.Indices };
    SDL3.SDL_BindGPUIndexBuffer(pass, &indices, SDL_GPUIndexElementSize.SDL_GPU_INDEXELEMENTSIZE_32BIT);
    return mesh;
  }

  /// <summary>Runs a fragment shader over a whole target. The second texture is optional.</summary>
  private void DrawFullscreen(SDL_GPUCommandBuffer* command, SDL_GPUGraphicsPipeline* pipeline,
    SDL_GPUTexture* target, PostUniforms uniforms, SDL_GPUTexture* source, SDL_GPUSampler* sampler,
    SDL_GPUTexture* second = null) {
    var first = new SDL_GPUTextureSamplerBinding { texture = source, sampler = sampler };
    SDL3.SDL_PushGPUFragmentUniformData(command, 0, (nint)(&uniforms), (uint)sizeof(PostUniforms));
    if (second is null) { DrawEffect(command, pipeline, target, [first]); }
    else { DrawEffect(command, pipeline, target, [first, first with { texture = second }]); }
  }

  /// <summary>Covers one target, or two of the same size, with what a fragment shader makes of its sources.</summary>
  private void DrawEffect(SDL_GPUCommandBuffer* command, SDL_GPUGraphicsPipeline* pipeline, SDL_GPUTexture* target,
    ReadOnlySpan<SDL_GPUTextureSamplerBinding> sources, SDL_GPUTexture* second = null) {
    var colors = stackalloc SDL_GPUColorTargetInfo[2];
    colors[0] = colors[1] = new SDL_GPUColorTargetInfo {
      texture = target, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
      store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE
    };
    colors[1].texture = second;
    var pass = BeginPass(command, colors, null, second is null ? 1u : 2);
    try {
      BindPipeline(pass, pipeline);
      fixed (SDL_GPUTextureSamplerBinding* first = sources) {
        SDL3.SDL_BindGPUFragmentSamplers(pass, 0, first, (uint)sources.Length);
      }

      SDL3.SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
      _device.Statistics.EffectDraws++;
    }
    finally { SDL3.SDL_EndGPURenderPass(pass); }
  }

  private static SDL_GPUDepthStencilTargetInfo ClearedDepth(SDL_GPUTexture* texture, SDL_GPUStoreOp store)
    => new() {
      texture = texture, clear_depth = 1, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR, store_op = store,
      stencil_load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE,
      stencil_store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE
    };

  private static SDL_GPURenderPass* BeginPass(SDL_GPUCommandBuffer* command, SDL_GPUColorTargetInfo* colors,
    SDL_GPUDepthStencilTargetInfo* depth, uint count) {
    var pass = SDL3.SDL_BeginGPURenderPass(command, colors, count, depth);
    return pass is not null ? pass : throw SdlException.FromLastError("SDL_BeginGPURenderPass");
  }
}
