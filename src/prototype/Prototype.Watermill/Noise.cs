// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Watermill;

/// <summary>Numbers that look random and are always the same.</summary>
internal static class Noise {
  /// <summary>Returns a number from 0 to 1 for a place and a seed.</summary>
  public static float Hash(int x, int y, int seed = 0) {
    unchecked {
      var hash = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
      hash = (hash ^ hash >> 13) * 1274126177;
      hash ^= hash >> 16;
      hash = (hash ^ hash >> 15) * 2246822519;
      return ((hash ^ hash >> 13) & 0xFFFFFF) / (float)0x1000000;
    }
  }

  /// <summary>Returns a number from 0 to 1 that changes slowly, with a lump in each unit.</summary>
  public static float Smooth(float x, float y, int seed = 0, int period = 0) {
    var (left, top) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
    var (across, down) = (x - left, y - top);
    across = across * across * (3 - 2 * across);
    down = down * down * (3 - 2 * down);
    return float.Lerp(float.Lerp(Get(left, top), Get(left + 1, top), across),
      float.Lerp(Get(left, top + 1), Get(left + 1, top + 1), across), down);

    float Get(int column, int row) {
      return period > 0
        ? Hash((column % period + period) % period, (row % period + period) % period, seed)
        : Hash(column, row, seed);
    }
  }
}
