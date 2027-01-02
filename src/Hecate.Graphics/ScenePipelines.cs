// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Hecate.Graphics;

/// <summary>
///   What draws the colors of the scene. There is one group for the color alone, and others that also write how much each
///   pixel is blurred, or put the air in front of everything, or do both.
/// </summary>
internal sealed unsafe class ScenePipelines : IDisposable {
  private readonly GpuPipelines _factory;
  private readonly bool _hasAir;
  private readonly bool _hasBlur;

  /// <summary>Creates nothing by itself, which is what <see cref="GetSteps" /> does.</summary>
  internal ScenePipelines(GpuPipelines factory, bool hasBlur, bool hasAir) {
    (_factory, _hasBlur, _hasAir) = (factory, hasBlur, hasAir);
    ImageSlot = hasAir ? 3u : 2;
  }

  private string Air => _hasAir ? "Air" : "";
  private string Prefix => Air + (_hasBlur ? "Focused" : "");
  private ReadOnlySpan<byte> Entry => _hasBlur ? "PSFocused\0"u8 : "PSMain\0"u8;

  /// <summary>What is transparent is blurred apart.</summary>
  private string Layer => Air + (_hasBlur ? "Layered" : "");

  private ReadOnlySpan<byte> LayerEntry => _hasBlur ? "PSLayered\0"u8 : "PSMain\0"u8;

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

  /// <summary>Returns what creates each pipeline. All of them are needed before the first scene.</summary>
  internal List<Action> GetSteps() {
    List<Action> steps = [
      () => Opaque = _factory.CreateGeometry("Scene.vert", "VSMain\0"u8, $"{Prefix}Scene.frag", Entry,
        GeometryKind.Opaque, _hasBlur, _hasAir),
      // Both use the vertex shader of the scene, because the color only appears where the depths are equal.
      () => TransparentDepth = _factory.CreateGeometry("Scene.vert", "VSMain\0"u8, "Depth.frag",
        "PSDepth\0"u8, GeometryKind.TransparentDepth, _hasBlur),
      () => Transparent = _factory.CreateGeometry("Scene.vert", "VSMain\0"u8, $"{Layer}Scene.frag",
        LayerEntry, GeometryKind.Transparent, _hasBlur, _hasAir),
      () => TexturedOpaque = _factory.CreateGeometry("TexturedScene.vert", "VSMain\0"u8,
        $"{Prefix}TexturedScene.frag", Entry, GeometryKind.Opaque, _hasBlur, _hasAir, true),
      () => TexturedDepth = _factory.CreateGeometry("TexturedScene.vert", "VSMain\0"u8,
        $"{Air}MaskedDepth.frag", "PSMaskedDepth\0"u8, GeometryKind.TransparentDepth, _hasBlur, _hasAir, true),
      () => TexturedTransparent = _factory.CreateGeometry("TexturedScene.vert", "VSMain\0"u8,
        $"{Layer}TexturedScene.frag", LayerEntry, GeometryKind.Transparent, _hasBlur, _hasAir, true),
      () => Card = _factory.CreateCard("Card.vert", "VSMain\0"u8, $"{Prefix}Card.frag", Entry,
        CardKind.Solid, _hasBlur, _hasAir),
      () => BlendedCard = _factory.CreateCard("Card.vert", "VSMain\0"u8, $"{Layer}Card.frag", LayerEntry,
        CardKind.Blended, _hasBlur, _hasAir)
    ];
    if (_hasAir) { steps.Add(() => Background = _factory.CreateBackground(_hasBlur)); }

    if (!_hasBlur &&
        !_hasAir) {
      steps.Add(() => Billboard = _factory.CreateBillboard("Billboard.vert", "VSMain\0"u8, "Billboard.frag",
        "PSMain\0"u8, false, false));
    }

    // What is out of focus or in the air changes anyway, so it needs no shader without fog.
    steps.Add(() => FoggyBillboard = _hasBlur
      ? _factory.CreateBillboard($"{Layer}Billboard.vert", "VSLayered\0"u8, $"{Layer}Billboard.frag", LayerEntry, true,
        _hasAir)
      : _factory.CreateBillboard($"{(_hasAir ? "Air" : "Foggy")}Billboard.vert", "VSFoggy\0"u8,
        $"{(_hasAir ? "Air" : "Foggy")}Billboard.frag", "PSFoggy\0"u8, false, _hasAir));
    return steps;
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
