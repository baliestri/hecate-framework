// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Hd2d;

/// <summary>Something that stands in the village and never vanishes.</summary>
/// <param name="Model">What it is.</param>
/// <param name="Place">Where it is, as X and Z.</param>
/// <param name="Angle">How much it is turned, in radians.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Prop(Model Model, Vector2 Place, float Angle = 0) {
  /// <summary>Radius of what stops who walks, in meters, or zero when something else does.</summary>
  public float Radius
    => Model switch {
      Model.Lamp => 0.2f,
      Model.Fire => 0.6f,
      Model.Altar => 1,
      Model.Barrel => 0.36f,
      Model.Crate => 0.42f,
      var _ => 0
    };
}
