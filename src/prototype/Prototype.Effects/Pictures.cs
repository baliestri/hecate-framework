// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Assets;

namespace Prototype.Effects;

/// <summary>Draws the images of the scene in code: a tree with hard edges, and a cloud that fades from its center.</summary>
public static class Pictures {
  private const int SIDE = 64;

  /// <summary>Part of the image with the tree, for a mask.</summary>
  public static RectangleF Tree => new(0, 0, 0.5f, 1);

  /// <summary>Part of the image with the cloud.</summary>
  public static RectangleF Cloud => new(0.5f, 0, 0.5f, 1);

  /// <summary>Returns the image with both pictures, side by side and white.</summary>
  public static ImageData CreateScene() {
    var pixels = new byte[SIDE * 2 * SIDE * 4];
    for (var y = 0; y < SIDE; y++) {
      for (var x = 0; x < SIDE; x++) {
        Write(x, y, IsTree(x, y) ? 1 : 0);
        Write(SIDE + x, y, GetCloud(x, y));
      }
    }

    return new ImageData(SIDE * 2, SIDE, pixels);

    void Write(int x, int y, float alpha) {
      // White, already multiplied by the alpha.
      pixels.AsSpan((y * SIDE * 2 + x) * 4, 4).Fill((byte)MathF.Round(alpha * 255));
    }
  }

  /// <summary>Returns a white image for the overlay.</summary>
  public static ImageData CreateOverlay()
    => new(1, 1, [255, 255, 255, 255]);

  /// <summary>Three layers of branches that get wider, over a trunk.</summary>
  private static bool IsTree(int x, int y) {
    const int LAYER = 18;
    var side = MathF.Abs(x + 0.5f - SIDE / 2f);
    var layer = y / LAYER;
    return y >= LAYER * 3 ? side < 4 : side < 6 + layer * 5 + y % LAYER * 0.8f;
  }

  private static float GetCloud(int x, int y) {
    var (right, down) = ((x + 0.5f) / SIDE * 2 - 1, (y + 0.5f) / SIDE * 2 - 1);
    var inside = MathF.Max(0, 1 - MathF.Sqrt(right * right + down * down));
    return inside * inside * (3 - 2 * inside);
  }
}
