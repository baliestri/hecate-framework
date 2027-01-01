// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>What draws liquids in the pass of the scene, for one of the ways that <see cref="ScenePipelines" /> has.</summary>
internal sealed unsafe class LiquidPipelines : IDisposable {
  private readonly GpuPipelines _factory;

  internal LiquidPipelines(GpuPipelines factory, bool hasBlur, bool hasAir) {
    _factory = factory;
    DepthSlot = hasAir ? 3u : 2;
    ImageSlot = DepthSlot + 1;
    UniformSlot = hasAir ? 2u : 1;
    var fragment = $"{(hasAir ? "Air" : "")}{(hasBlur ? "Focused" : "")}Liquid.frag";
    try {
      // Both use the same vertex shader, or the depths would not be equal.
      Depth = factory.CreateGeometry("Liquid.vert", "VSMain\0"u8, "Depth.frag", "PSDepth\0"u8, GeometryKind.LiquidDepth,
        hasBlur);
      Surface = factory.CreateGeometry("Liquid.vert", "VSMain\0"u8, fragment, hasBlur ? "PSFocused\0"u8 : "PSMain\0"u8,
        GeometryKind.Liquid, hasBlur, hasAir);
    }
    catch {
      Dispose();
      throw;
    }
  }

  /// <summary>Whether something was already drawn with them, because the first time takes longer.</summary>
  internal bool WereUsed { get; set; }

  /// <summary>Where the shader reads the depth of what is solid.</summary>
  internal uint DepthSlot { get; }

  /// <summary>Where the shader reads the image of the mesh.</summary>
  internal uint ImageSlot { get; }

  /// <summary>Where the shader reads the values of each liquid.</summary>
  internal uint UniformSlot { get; }

  /// <summary>Writes the closest surface of all the liquids, without changing the color.</summary>
  internal SDL_GPUGraphicsPipeline* Depth { get; private set; }

  /// <summary>Puts a surface over what is behind it, where nothing is closer.</summary>
  internal SDL_GPUGraphicsPipeline* Surface { get; private set; }

  public void Dispose() {
    _factory.Release(Depth);
    _factory.Release(Surface);
    Depth = Surface = null;
  }
}
