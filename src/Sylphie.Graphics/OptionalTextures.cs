// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Which of the textures that only some frames need are used by one.</summary>
/// <param name="Focus">The ones of the depth of field.</param>
/// <param name="Layer">The ones that the depth of field needs for what is transparent.</param>
/// <param name="Air">The one of the light in the air.</param>
/// <param name="Finished">The one of a scene that is stretched to the window.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct OptionalTextures(bool Focus, bool Layer, bool Air, bool Finished) {
  internal static OptionalTextures Create(RenderFrame frame, in SceneArea area, bool hasTransparent)
    => new(frame.DepthOfField.IsEnabled, frame.DepthOfField.IsEnabled && hasTransparent, frame.Air.IsEnabled,
      area.IsStretched);
}
