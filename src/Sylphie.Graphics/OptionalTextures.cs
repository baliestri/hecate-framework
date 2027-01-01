// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Some of the textures that only some frames need, such as the ones that a frame uses.</summary>
/// <param name="Focus">The ones of the depth of field.</param>
/// <param name="Layer">The ones that the depth of field needs for what is transparent.</param>
/// <param name="Air">The one of the light in the air.</param>
/// <param name="Finished">The one of a scene that is stretched to the window.</param>
/// <param name="Solid">The one of the depth of what is solid, when the one that the occlusion reads has more than that.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct OptionalTextures(bool Focus, bool Layer, bool Air, bool Finished, bool Solid) {
  internal static OptionalTextures Create(RenderFrame frame, in SceneArea area, bool hasTransparent,
    bool hasSolid)
    => new(frame.DepthOfField.IsEnabled, frame.DepthOfField.IsEnabled && hasTransparent, frame.Air.IsEnabled,
      area.IsStretched, hasSolid && frame.AmbientOcclusion.IsEnabled);

  /// <summary>The ones that are in any of the two.</summary>
  public static OptionalTextures operator |(in OptionalTextures left, in OptionalTextures right)
    => new(left.Focus || right.Focus, left.Layer || right.Layer, left.Air || right.Air,
      left.Finished || right.Finished, left.Solid || right.Solid);

  /// <summary>The ones that are in both.</summary>
  public static OptionalTextures operator &(in OptionalTextures left, in OptionalTextures right)
    => new(left.Focus && right.Focus, left.Layer && right.Layer, left.Air && right.Air,
      left.Finished && right.Finished, left.Solid && right.Solid);
}
