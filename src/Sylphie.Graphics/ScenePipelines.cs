// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>
///   What draws the colors of the scene. There is one group for the color alone, and others that also write how much each
///   pixel is blurred, or put the air in front of everything, or do both.
/// </summary>
internal sealed unsafe class ScenePipelines : IDisposable {
  private readonly GpuPipelines _factory;

  internal ScenePipelines(GpuPipelines factory, bool hasBlur, bool hasAir) {
    _factory = factory;
    ImageSlot = hasAir ? 3u : 2;
    var prefix = (hasAir ? "Air" : "") + (hasBlur ? "Focused" : "");
    var entry = hasBlur ? "PSFocused\0"u8 : "PSMain\0"u8;
    // What is transparent is blurred apart.
    var layer = (hasAir ? "Air" : "") + (hasBlur ? "Layered" : "");
    var layerEntry = hasBlur ? "PSLayered\0"u8 : "PSMain\0"u8;
    try {
      Opaque = factory.CreateGeometry("Scene.vert", "VSMain\0"u8, $"{prefix}Scene.frag", entry, GeometryKind.Opaque,
        hasBlur, hasAir);
      // Both use the vertex shader of the scene, because the color only appears where the depths are equal.
      TransparentDepth = factory.CreateGeometry("Scene.vert", "VSMain\0"u8, "Depth.frag", "PSDepth\0"u8,
        GeometryKind.TransparentDepth, hasBlur);
      Transparent = factory.CreateGeometry("Scene.vert", "VSMain\0"u8, $"{layer}Scene.frag", layerEntry,
        GeometryKind.Transparent, hasBlur, hasAir);
      TexturedOpaque = factory.CreateGeometry("TexturedScene.vert", "VSMain\0"u8, $"{prefix}TexturedScene.frag", entry,
        GeometryKind.Opaque, hasBlur, hasAir, true);
      TexturedDepth = factory.CreateGeometry("TexturedScene.vert", "VSMain\0"u8,
        $"{(hasAir ? "Air" : "")}MaskedDepth.frag", "PSMaskedDepth\0"u8, GeometryKind.TransparentDepth, hasBlur, hasAir,
        true);
      TexturedTransparent = factory.CreateGeometry("TexturedScene.vert", "VSMain\0"u8, $"{layer}TexturedScene.frag",
        layerEntry, GeometryKind.Transparent, hasBlur, hasAir, true);
      Card = factory.CreateCard("Card.vert", "VSMain\0"u8, $"{prefix}Card.frag", entry, CardKind.Solid, hasBlur,
        hasAir);
      BlendedCard = factory.CreateCard("Card.vert", "VSMain\0"u8, $"{layer}Card.frag", layerEntry, CardKind.Blended,
        hasBlur, hasAir);
      if (hasAir) { Background = factory.CreateBackground(hasBlur); }

      if (!hasBlur &&
          !hasAir) {
        Billboard = factory.CreateBillboard("Billboard.vert", "VSMain\0"u8, "Billboard.frag", "PSMain\0"u8, false,
          false);
      }

      // What is out of focus or in the air changes anyway, so it needs no shader without fog.
      FoggyBillboard = hasBlur
        ? factory.CreateBillboard($"{layer}Billboard.vert", "VSLayered\0"u8, $"{layer}Billboard.frag", layerEntry, true,
          hasAir)
        : factory.CreateBillboard($"{(hasAir ? "Air" : "Foggy")}Billboard.vert", "VSFoggy\0"u8,
          $"{(hasAir ? "Air" : "Foggy")}Billboard.frag", "PSFoggy\0"u8, false, hasAir);
    }
    catch {
      Dispose();
      throw;
    }
  }

  /// <summary>Where the cards and the meshes with an image read it.</summary>
  internal uint ImageSlot { get; }

  /// <summary>Puts the air in front of what has nothing drawn, or null without air.</summary>
  internal SDL_GPUGraphicsPipeline* Background { get; private set; }

  internal SDL_GPUGraphicsPipeline* Opaque { get; private set; }

  /// <summary>Writes the closest surface of a transparent instance, without changing the color.</summary>
  internal SDL_GPUGraphicsPipeline* TransparentDepth { get; private set; }

  /// <summary>Blends the surface that <see cref="TransparentDepth" /> found.</summary>
  internal SDL_GPUGraphicsPipeline* Transparent { get; private set; }

  /// <summary>Same as <see cref="Opaque" />, for meshes with an image.</summary>
  internal SDL_GPUGraphicsPipeline* TexturedOpaque { get; private set; }

  /// <summary>Same as <see cref="TransparentDepth" />, for meshes with an image, which can have holes.</summary>
  internal SDL_GPUGraphicsPipeline* TexturedDepth { get; private set; }

  /// <summary>Blends the surface that <see cref="TexturedDepth" /> found.</summary>
  internal SDL_GPUGraphicsPipeline* TexturedTransparent { get; private set; }

  /// <summary>Draws the rectangles that hide what is behind their masks.</summary>
  internal SDL_GPUGraphicsPipeline* Card { get; private set; }

  /// <summary>Same as <see cref="Card" />, for the ones that are blended and hide nothing.</summary>
  internal SDL_GPUGraphicsPipeline* BlendedCard { get; private set; }

  private SDL_GPUGraphicsPipeline* Billboard { get; set; }
  private SDL_GPUGraphicsPipeline* FoggyBillboard { get; set; }

  public void Dispose() {
    _factory.Release(Opaque);
    _factory.Release(TransparentDepth);
    _factory.Release(Transparent);
    _factory.Release(TexturedOpaque);
    _factory.Release(TexturedDepth);
    _factory.Release(TexturedTransparent);
    _factory.Release(Card);
    _factory.Release(BlendedCard);
    _factory.Release(Background);
    _factory.Release(Billboard);
    _factory.Release(FoggyBillboard);
    TexturedOpaque = TexturedDepth = TexturedTransparent = null;
    Opaque = TransparentDepth = Transparent = Card = BlendedCard = Background = Billboard = FoggyBillboard = null;
  }

  /// <summary>
  ///   Returns what blends rectangles such as particles. They are hidden by what is in front of them, but hide nothing
  ///   themselves.
  /// </summary>
  /// <param name="hasFog">
  ///   Whether they are covered by fog. The others always calculate it, but particles cover each other many times, and
  ///   without fog they must be as they were.
  /// </param>
  internal SDL_GPUGraphicsPipeline* GetBillboard(bool hasFog)
    => hasFog || Billboard is null ? FoggyBillboard : Billboard;
}
