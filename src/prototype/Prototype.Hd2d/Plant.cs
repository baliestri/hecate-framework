// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Hd2d;

/// <summary>Something that grows in the village.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Place">Where it is, as X and Z.</param>
/// <param name="IsMirrored">Whether its drawing is seen in a mirror, which makes two of a kind different.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Plant(PlantKind Kind, Vector2 Place, bool IsMirrored = false) {
  /// <summary>Radius of what stops who walks, in meters, or zero when nothing does.</summary>
  public float Radius
    => Kind switch {
      PlantKind.YoungOak or PlantKind.Birch or PlantKind.YoungPine => 0.2f,
      <= PlantKind.BluePine => 0.3f,
      PlantKind.Bush or PlantKind.WideBush or PlantKind.Berries => 0.5f,
      var _ => 0
    };

  /// <summary>
  ///   Color that multiplies the drawing, a little colder or warmer than white. It comes from the place.
  /// </summary>
  public Vector4 Tone {
    get
    {
      var part = MathF.Abs(MathF.Sin(Place.X * 12.9898f + Place.Y * 78.233f));
      return Vector4.Lerp(new Vector4(0.88f, 0.95f, 0.95f, 1), new Vector4(1.04f, 1, 0.88f, 1), part);
    }
  }

  /// <summary>Height that it has in the village, in meters, or a little more.</summary>
  public float Height
    => Kind switch {
      PlantKind.FirstOak or PlantKind.Birch => 5,
      PlantKind.SecondOak or PlantKind.BluePine => 4.3f,
      PlantKind.Pine => 5.3f,
      PlantKind.YoungOak => 2.7f,
      PlantKind.YoungPine => 2.4f,
      PlantKind.Bush or PlantKind.WideBush or PlantKind.Berries or PlantKind.Reeds => 1.6f,
      var _ => 0.9f
    };
}
