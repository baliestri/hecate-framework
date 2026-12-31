// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>Pixels in which a scene is drawn, and the part of them that the window shows.</summary>
/// <param name="Width">Width of the image of the scene.</param>
/// <param name="Height">Height of the image of the scene.</param>
/// <param name="Shown">
///   Part of the width and of the height that covers the window, from the top left. The rest is less than a pixel.
/// </param>
/// <param name="Scale">Pixels of the scene for each pixel of the window, on both axes.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct SceneArea(uint Width, uint Height, Vector2 Shown, float Scale) {
  /// <summary>How much of a pixel can be left out, so that a rounding error does not add one more.</summary>
  private const double TOLERANCE = 0.001;

  /// <summary>Whether the scene has another size than the window.</summary>
  internal bool IsStretched => Scale < 1;

  internal static SceneArea Create(in SceneResolution resolution, uint width, uint height) {
    // Pixels of the window for each one of the scene.
    var size = resolution switch {
      { Scale: { } scale } => 1.0 / scale,
      { Height: { } asked } => height / (double)asked,
      var _ => 1
    };
    if (resolution.Filter is ImageFilter.Nearest) { size = Math.Floor(size + TOLERANCE); }

    if (size <= 1) { return new SceneArea(width, height, Vector2.One, 1); }

    var (sceneWidth, sceneHeight) = (Count(width), Count(height));
    if (sceneWidth == width &&
        sceneHeight == height) { return new SceneArea(width, height, Vector2.One, 1); }

    var shown = new Vector2((float)Math.Min(width / size / sceneWidth, 1),
      (float)Math.Min(height / size / sceneHeight, 1));
    return new SceneArea(sceneWidth, sceneHeight, shown, (float)(1 / size));

    uint Count(uint pixels) {
      return (uint)Math.Max(Math.Ceiling(pixels / size - TOLERANCE), 1);
    }
  }

  /// <summary>
  ///   Changes a projection for the part that the window does not show, so that every point of the world is at the same
  ///   place of the window whatever the resolution.
  /// </summary>
  internal Matrix4x4 Adjust(in Matrix4x4 projection)
    => Shown == Vector2.One
      ? projection
      // The top left stays, and what comes after the right and the bottom of the window enters.
      : projection * new Matrix4x4(Shown.X, 0, 0, 0, 0, Shown.Y, 0, 0, 0, 0, 1, 0, Shown.X - 1, 1 - Shown.Y, 0, 1);
}
