// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>
///   What draws the colors of the scene. There is one group for the color alone, and another that also writes how much
///   each pixel is blurred.
/// </summary>
internal sealed unsafe class ScenePipelines : IDisposable {
  private readonly GpuPipelines _factory;

  internal ScenePipelines(GpuPipelines factory, bool hasBlur) {
    _factory = factory;
    var prefix = hasBlur ? "Focused" : "";
    try {
      Opaque = factory.CreateGeometry("Scene.vert", "VSMain\0"u8, $"{prefix}Scene.frag",
        hasBlur ? "PSFocused\0"u8 : "PSMain\0"u8, GeometryKind.Opaque, hasBlur);
      // Both use the vertex shader of the scene, because the color only appears where the depths are equal.
      TransparentDepth = factory.CreateGeometry("Scene.vert", "VSMain\0"u8, "Depth.frag", "PSDepth\0"u8,
        GeometryKind.TransparentDepth, hasBlur);
      Transparent = factory.CreateGeometry("Scene.vert", "VSMain\0"u8, $"{prefix}Scene.frag",
        hasBlur ? "PSFocused\0"u8 : "PSMain\0"u8, GeometryKind.Transparent, hasBlur);
      Card = factory.CreateCard("Card.vert", "VSMain\0"u8, $"{prefix}Card.frag",
        hasBlur ? "PSFocused\0"u8 : "PSMain\0"u8, CardKind.Solid, hasBlur);
      BlendedCard = factory.CreateCard("Card.vert", "VSMain\0"u8, $"{prefix}Card.frag",
        hasBlur ? "PSFocused\0"u8 : "PSMain\0"u8, CardKind.Blended, hasBlur);
      if (hasBlur) {
        // What is out of focus changes anyway, so it needs no shader without fog.
        FoggyBillboard = factory.CreateBillboard("FocusedBillboard.vert", "VSFocused\0"u8, "FocusedBillboard.frag",
          "PSFocused\0"u8, true);
      }
      else {
        Billboard = factory.CreateBillboard("Billboard.vert", "VSMain\0"u8, "Billboard.frag", "PSMain\0"u8, false);
        FoggyBillboard = factory.CreateBillboard("FoggyBillboard.vert", "VSFoggy\0"u8, "FoggyBillboard.frag",
          "PSFoggy\0"u8, false);
      }
    }
    catch {
      Dispose();
      throw;
    }
  }

  internal SDL_GPUGraphicsPipeline* Opaque { get; private set; }

  /// <summary>Writes the closest surface of a transparent instance, without changing the color.</summary>
  internal SDL_GPUGraphicsPipeline* TransparentDepth { get; private set; }

  /// <summary>Blends the surface that <see cref="TransparentDepth" /> found.</summary>
  internal SDL_GPUGraphicsPipeline* Transparent { get; private set; }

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
    _factory.Release(Card);
    _factory.Release(BlendedCard);
    _factory.Release(Billboard);
    _factory.Release(FoggyBillboard);
    Opaque = TransparentDepth = Transparent = Card = BlendedCard = Billboard = FoggyBillboard = null;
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
